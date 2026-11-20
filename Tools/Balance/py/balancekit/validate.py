"""G3 – Kiểm định chung V1–V10 (AUTO_BALANCE.md §5.4). Chạy được với mọi adapter; mục cần khả năng adapter không có
thì "bỏ qua", không lỗi. V7 (khôi phục) và V8 (ổn định đề xuất) cần bộ tối ưu → ở G5.

Mọi lần chạy dùng khối seed `seeds.dev`: A = dev(0), B = dev(1) (độc lập với A). Cài lệch (V6), trộn chính sách (V9)
và theo chính sách (V10) chạy trên cùng seed với A (số ngẫu nhiên chung → so sánh bớt nhiễu).
"""
from __future__ import annotations

import json
import math
import time
from dataclasses import asdict, dataclass, field
from pathlib import Path
from typing import Callable

import numpy as np

from .adapter import AdapterClient
from .measure import LABEL_OP, LABEL_WEAK, Measurement, measure
from .constraints import diff
from .overrides import snap
from .records import Record, read_records
from .schema import Schema
from .seeds import dev
from .stats import Z95, benjamini_hochberg, norm_p_two_sided, sigmoid

PASS, FAIL, SKIP, INFO = "đạt", "trượt", "bỏ qua", "thông tin"
ALL = ("V1", "V2", "V3", "V4", "V5", "V6", "V7", "V8", "V9", "V10")
LATER: dict[str, str] = {}   # mục chưa cài (hiện không còn)

# ngưỡng (ghi vào báo cáo cùng kết quả)
V2_SEAT_MAX = 1.0        # |Δ ghế| (điểm %) chấp nhận được dù CI không chứa 0
V6_PLANT = 6             # số thành phần bị cài (nửa tăng, nửa giảm)
V6_SIZE = 0.20           # mức cài lệch ±20% trên mọi tham số có `power`
V6_MIN_N = 1000          # chỉ cài vào thành phần đủ dữ liệu ở lần chạy gốc
V6_RECALL, V6_PRECISION, V6_AUC = 5 / 6, 0.8, 0.9
V7_RESTORE = 5 / 6       # tỉ lệ thành phần bị cài được khôi phục
V7_RECOVER_PTS = 2.0     # khôi phục tác dụng: Δ sau tối ưu cách Δ gốc ≤ 2 điểm (dải "Theo dõi") hoặc không phân biệt được về thống kê
V7_PARAM_PCT = 5.0       # hoặc mọi tham số bị cài về trong ±5% (hoặc 1 bước) số gốc
V7_MAX_FALSE = 1         # tối đa số thành phần ổn ở gốc bị đẩy thành OP/Yếu
V8_RUNS = 3
V8_JACCARD = 0.5         # trung bình Jaccard tập thành phần được đổi giữa các cặp lần chạy


@dataclass
class VResult:
    id: str
    name: str
    status: str
    summary: str
    details: dict = field(default_factory=dict)
    table: list[str] = field(default_factory=list)  # bảng markdown chi tiết (tuỳ mục)


def _delta(b: float) -> float:
    return 100 * (float(sigmoid(b)) - 0.5)


def _spearman(a, b) -> float:
    a, b = np.asarray(a, float), np.asarray(b, float)
    if len(a) < 3:
        return float("nan")
    ra, rb = np.argsort(np.argsort(a)), np.argsort(np.argsort(b))
    return float(np.corrcoef(ra, rb)[0, 1])


def _auc(pos, neg) -> float:
    """Mann–Whitney: xác suất một điểm dương > một điểm âm (hoà = ½)."""
    if not pos or not neg:
        return float("nan")
    pos, neg = np.asarray(pos), np.asarray(neg)
    gt = (pos[:, None] > neg[None, :]).sum() + 0.5 * (pos[:, None] == neg[None, :]).sum()
    return float(gt / (len(pos) * len(neg)))


def _order_ok(schema: Schema, theta: dict[str, float]) -> bool:
    for c in schema.constraints:
        if c.type == "order":
            vals = [theta[p] for p in c.params]
            if any(x > y for x, y in zip(vals, vals[1:])):
                return False
    return True


def _pair_scores(records: list[Record], pol_a: str, pol_b: str):
    """Mỗi record: (điểm của phe pol_b khi gặp pol_a, số cặp). duel: thắng 1 / hoà ½; ffa: so hạng từng cặp."""
    out = []
    for r in records:
        s = c = 0.0
        pols = [x.policy for x in r.sides]
        for i, pi in enumerate(pols):
            for j, pj in enumerate(pols):
                if i >= j or {pi, pj} != {pol_a, pol_b}:
                    continue
                b, a = (i, j) if pi == pol_b else (j, i)
                if r.kind == "duel":
                    sc = 0.5 if r.winner is None else float(r.winner == b)
                else:
                    sc = 1.0 if r.ranks[b] < r.ranks[a] else 0.0 if r.ranks[b] > r.ranks[a] else 0.5
                s += sc
                c += 1
        if c:
            out.append((s, c))
    return out


def _ratio_ci(rows) -> tuple[float, float, int]:
    """Tỉ lệ Σs/Σc và sai số chuẩn theo cụm (record)."""
    if not rows:
        return float("nan"), float("nan"), 0
    s = np.array([r[0] for r in rows])
    c = np.array([r[1] for r in rows])
    rate = s.sum() / c.sum()
    se = math.sqrt(float(((s - rate * c) ** 2).sum())) / c.sum()
    return float(rate), se, int(c.sum())


class Validator:
    def __init__(self, client: AdapterClient, n: int, kinds: list[str] | None = None, labels: dict | None = None,
                 n_det: int = 100, log: Callable[[str], None] = print, workdir: Path | None = None,
                 tune_kinds: list[str] | None = None, opt_cfg: dict | None = None, optimizer: str = "greedy"):
        self.c = client
        self.s = client.schema
        self.n = n
        self.n_det = min(n_det, n)
        self.kinds = kinds
        self.labels = labels or {}
        self.log = log
        self.workdir = workdir
        self.tune_kinds = tune_kinds
        self.opt_cfg = {"n_eval": n, "budget": 16 * n, "min_gain": 0.002, "max_iters": 20, **(opt_cfg or {})}   # mặc định: ~13 lần đánh giá cỡ một lần chạy kiểm định
        self.optimizer = optimizer
        self.seed_a, self.seed_b = dev(0), dev(1)
        self._runs: dict = {}
        self._meas: dict = {}
        self.sim_seconds = 0.0
        self.games = 0

    # ---- chạy + đo có nhớ đệm
    def run(self, seed: int, overrides: dict | None = None, policy: str | None = None, n: int | None = None):
        n = n or self.n
        key = (seed, n, json.dumps(overrides, sort_keys=True) if overrides else "", policy or "")
        if key not in self._runs:
            self.log(f"  simulate seed {seed} n {n}" + (f" policy {policy}" if policy else "")
                     + (f" overrides {len(overrides)} tham số" if overrides else ""))
            t0 = time.perf_counter()
            res = self.c.simulate(seed, n, overrides, policy)
            self.sim_seconds += time.perf_counter() - t0
            self.games += n
            recs, err = read_records(self.s, res.records_path)
            if err:
                raise ValueError("records sai luật: " + "; ".join(err[:3]))
            self._runs[key] = (recs, res.metrics, res.records_path)
        return self._runs[key]

    def meas(self, seed: int, overrides: dict | None = None, policy: str | None = None,
             exclude: frozenset = frozenset()) -> Measurement:
        key = (seed, json.dumps(overrides, sort_keys=True) if overrides else "", policy or "", exclude)
        if key not in self._meas:
            recs, metrics, _ = self.run(seed, overrides, policy)
            if self.kinds:
                recs = [r for r in recs if r.kind in self.kinds]
            self._meas[key] = measure(self.s, recs, metrics, self.labels, exclude=set(exclude) or None)
        return self._meas[key]

    # ---- V1 tất định
    def v1(self) -> VResult:
        name = "Tất định"
        a = self.c.simulate(self.seed_a, self.n_det)
        ra = a.records_path.read_bytes()
        ma = {k: v for k, v in a.metrics.items() if k != "seconds"}
        b = self.c.simulate(self.seed_a, self.n_det)
        rb = b.records_path.read_bytes()
        mb = {k: v for k, v in b.metrics.items() if k != "seconds"}
        ok = ra == rb and ma == mb
        return VResult("V1", name, PASS if ok else FAIL,
                       f"2 lần × {self.n_det} ván cùng seed: records.jsonl {'giống từng byte' if ra == rb else 'KHÁC'}"
                       f", metrics.json {'giống' if ma == mb else 'KHÁC'} (bỏ khoá thời gian chạy)",
                       {"games": self.n_det, "bytes": len(ra)})

    # ---- V2 công bằng ghế
    def v2(self) -> VResult:
        name = "Công bằng ghế"
        recs, _, _ = self.run(self.seed_a)
        parts, ok, det, table = [], True, {}, []
        duels = [r for r in recs if r.kind == "duel"]
        if duels:
            m = measure(self.s, duels, None, self.labels)
            d, lo, hi = _delta(m.seat), _delta(m.seat - Z95 * m.seat_se), _delta(m.seat + Z95 * m.seat_se)
            good = (lo <= 0 <= hi) or abs(d) <= V2_SEAT_MAX
            ok &= good
            det["duel"] = {"delta": d, "lo": lo, "hi": hi, "records": len(duels)}
            parts.append(f"duel: phe đứng trước Δ {d:+.2f} [{lo:+.2f}, {hi:+.2f}] ({len(duels)} trận)")
        ffas = [r for r in recs if r.kind == "ffa"]
        if ffas:
            m_sides = max(len(r.sides) for r in ffas)
            use = [r for r in ffas if len(r.sides) == m_sides]
            top = np.array([[rk <= m_sides / 2 for rk in r.ranks] for r in use], float)
            mean_rank = np.array([r.ranks for r in use], float).mean(axis=0)
            pbar = float(top.mean())
            rate = top.mean(axis=0)
            se = math.sqrt(max(pbar * (1 - pbar), 1e-12) / len(use))
            pv = [norm_p_two_sided((x - pbar) / se) for x in rate]
            sig = benjamini_hochberg(pv, 0.05)
            ok &= not any(sig)
            det["ffa"] = {"records": len(use), "top_rate": rate.tolist(), "mean_rank": mean_rank.tolist(),
                          "significant": sig}
            worst = int(np.argmax(np.abs(rate - pbar)))
            parts.append(f"ffa: {m_sides} ghế × {len(use)} ván, tỉ lệ nửa trên {100 * rate.min():.1f}–{100 * rate.max():.1f}% "
                         f"(TB {100 * pbar:.1f}%), lệch nhất ghế {worst + 1}, {sum(sig)} ghế lệch có ý nghĩa sau BH")
            table = ["| Ghế | Tỉ lệ nửa trên | Hạng TB | p |", "|---|---|---|---|"]
            table += [f"| {k + 1} | {100 * rate[k]:.1f}% | {mean_rank[k]:.2f} | {pv[k]:.3f}{' *' if sig[k] else ''} |"
                      for k in range(m_sides)]
        if not parts:
            return VResult("V2", name, SKIP, "không có record")
        return VResult("V2", name, PASS if ok else FAIL, "; ".join(parts), det, table)

    # ---- V3 A/A
    def v3(self) -> VResult:
        name = "A/A (hai khối seed, cùng bộ số)"
        ma, mb = self.meas(self.seed_a), self.meas(self.seed_b)
        a, b = ma.by_id(), mb.by_id()
        mn = ma.labels["min_n"]
        ids = [k for k in a if a[k].n >= mn and b[k].n >= mn]
        z = np.array([(a[k].beta - b[k].beta) / math.hypot(a[k].se, b[k].se) for k in ids])
        fp = float(np.mean(np.abs(z) > Z95)) if len(z) else float("nan")
        bh = benjamini_hochberg([norm_p_two_sided(x) for x in z], ma.labels["q"])
        bh_ids = [k for k, f in zip(ids, bh) if f]
        la = {k: a[k].label for k in ids if a[k].label in (LABEL_OP, LABEL_WEAK)}
        lb = {k: b[k].label for k in ids if b[k].label in (LABEL_OP, LABEL_WEAK)}
        same = sum(1 for k in set(la) & set(lb) if la[k] == lb[k])
        flips = sorted(set(la) ^ set(lb))
        r = float(np.corrcoef([a[k].delta for k in ids], [b[k].delta for k in ids])[0, 1]) if len(ids) > 2 else float("nan")
        rmsz = float(np.sqrt(np.mean(z ** 2))) if len(z) else float("nan")
        ok = not bh_ids
        return VResult("V3", name, PASS if ok else FAIL,
                       f"{len(ids)} thành phần đủ dữ liệu: khác nhau có ý nghĩa sau BH {len(bh_ids)} (đạt khi 0)"
                       f"{' – ' + ', '.join(bh_ids) if bh_ids else ''}; chưa hiệu chỉnh {100 * fp:.1f}% (lý thuyết 5%), "
                       f"RMS z {rmsz:.2f}, tương quan Δ {r:.3f}; nhãn OP/Yếu: {len(la)} vs {len(lb)}, "
                       f"trùng {same}, lật {len(flips)}",
                       {"components": len(ids), "bh_significant": bh_ids, "fp_rate": fp, "rms_z": rmsz, "corr": r,
                        "labels_a": len(la),
                        "labels_b": len(lb), "same": same, "flips": flips,
                        "seeds": [self.seed_a, self.seed_b], "n": self.n})

    # ---- V4 nhân bản
    def v4(self) -> VResult:
        if not self.s.has("clone"):
            return VResult("V4", "Nhân bản", SKIP, "adapter không khai báo khả năng `clone`")
        return VResult("V4", "Nhân bản", SKIP, "khả năng `clone` chưa có định dạng ở bk_version 1")

    # ---- V5 hai thước đo
    def v5(self) -> VResult:
        name = "Hai thước đo (Δ hồi quy vs tỉ lệ thắng thô)"
        m = self.meas(self.seed_a)
        mn = m.labels["min_n"]
        rows = [c for c in m.components if c.n >= mn]
        table = ["| Nhóm | Thành phần | Spearman(Δ, thô) | Ngược chiều rõ (|Δ| và |thô| ≥ 3) |", "|---|---|---|---|"]
        det = {}
        for kind in sorted({c.kind for c in rows}):
            ks = [c for c in rows if c.kind == kind]
            rho = _spearman([c.delta for c in ks], [c.raw for c in ks])
            opp = [c.id for c in ks if abs(c.delta) >= 3 and abs(c.raw - 50) >= 3 and (c.delta > 0) != (c.raw > 50)]
            det[kind] = {"n": len(ks), "spearman": rho, "opposite": opp}
            table.append(f"| `{kind}` | {len(ks)} | {rho:.2f} | {', '.join(f'`{o}`' for o in opp) or '–'} |")
        rho_all = _spearman([c.delta for c in rows], [c.raw for c in rows])
        n_opp = sum(len(v["opposite"]) for v in det.values())
        return VResult("V5", name, INFO,
                       f"Spearman toàn bộ {rho_all:.2f} trên {len(rows)} thành phần; {n_opp} thành phần ngược chiều rõ. "
                       "Chỉ để đọc: tỉ lệ thô thiên lệch khi có biến kiểm soát (RQ1), không dùng làm tiêu chí đạt.",
                       {"spearman": rho_all, "by_kind": det}, table)

    # ---- V6 cài lệch
    def v6_eligible(self, only: set[str] | None = None) -> list[str]:
        """Thành phần cài lệch được: đủ dữ liệu ở seed A, có tham số `power` chưa khoá, không buộc tie với thành phần khác."""
        st = self.meas(self.seed_a).by_id()
        tied_out = set()
        for c in self.s.constraints:  # tham số buộc cùng tỉ lệ với tham số của thành phần KHÁC → bỏ (cài sẽ kéo cả 2)
            comps = {self.s.param(p).component for p in c.params}
            if c.type == "tie" and len(comps) > 1:
                tied_out |= comps
        return [c.id for c in self.s.components
                if c.id not in tied_out and st[c.id].n >= V6_MIN_N and (only is None or c.id in only)
                and any(p.power and not p.locked for p in self.s.params_of(c.id))]

    def v6_plan(self, only: set[str] | None = None, salt: int = 0,
                require_kinds: list[str] | None = None) -> tuple[list[tuple[str, int]], dict[str, float]]:
        """Chọn thành phần + chiều cài, trả về overrides. Tất định theo seed A. `only`: giới hạn tập thành phần (V7).
        `require_kinds`: lấy trước mỗi `kind` này một thành phần (phủ mọi nhóm qua nhiều vòng), phần còn lại chọn ngẫu nhiên."""
        elig = self.v6_eligible(only)
        rng = np.random.default_rng(self.seed_a + salt)
        order = [elig[i] for i in rng.permutation(len(elig))]
        if require_kinds:
            kind = {c.id: c.kind for c in self.s.components}
            first = [next(c for c in order if kind[c] == k) for k in require_kinds if any(kind[c] == k for c in order)]
            order = first + [c for c in order if c not in first]
        theta = self.s.values()
        chosen, ov = [], {}
        for cid in order:
            if len(chosen) == V6_PLANT:
                break
            d = 1 if len(chosen) < V6_PLANT // 2 else -1
            trial = {}
            for p in self.s.params_of(cid):
                if p.power and not p.locked:
                    v = snap(self.s, p.id, p.value * (1 + d * p.power * V6_SIZE))
                    if v != p.value:
                        trial[p.id] = v
            if not trial or not _order_ok(self.s, {**theta, **ov, **trial}):
                continue
            ov.update(trial)
            chosen.append((cid, d))
        return chosen, ov

    def v6(self) -> VResult:
        """Cài lệch theo vòng: mỗi vòng {V6_PLANT} thành phần, các vòng cùng nhau phủ MỌI `kind` có thành phần đủ điều kiện
        (cổng tin cậy chỉ tin nhãn của nhóm mà V6 đã bắt đúng – vd mốc tộc/hệ không được tin nhờ V6 chỉ cài vào tướng).
        Đạt: recall/precision/AUC gộp mọi vòng đạt ngưỡng VÀ mọi nhóm được phủ."""
        name = f"Cài lệch ({V6_PLANT} thành phần mỗi vòng, phủ mọi nhóm, ±{100 * V6_SIZE:.0f}% mọi tham số có `power`)"
        if not any(p.power for p in self.s.params):
            return VResult("V6", name, SKIP, "schema không khai báo `power` cho tham số nào")
        elig = self.v6_eligible()
        kind = {c.id: c.kind for c in self.s.components}
        kinds = sorted({kind[c] for c in elig})
        if len(elig) < V6_PLANT:
            return VResult("V6", name, SKIP, f"chỉ {len(elig)} thành phần đủ điều kiện (n ≥ {V6_MIN_N}, có `power`)")
        chunks = [kinds[i:i + V6_PLANT] for i in range(0, len(kinds), V6_PLANT)] or [[]]
        rounds = [self._v6_round(*self.v6_plan(salt=r, require_kinds=ks)) for r, ks in enumerate(chunks)]
        hit = [k for rd in rounds for k in rd["hit"]]
        planted = [(k, d) for rd in rounds for k, d in rd["planted"]]
        false = sorted({k for rd in rounds for k in rd["false"]})
        recall = len(hit) / len(planted)
        precision = len(hit) / (len(hit) + len(false)) if hit or false else float("nan")
        auc = float(np.mean([rd["auc"] for rd in rounds]))
        by_kind: dict[str, list[bool]] = {}
        for k, _ in planted:
            by_kind.setdefault(kind[k], []).append(k in hit)
        kinds_ok = sorted(k for k, v in by_kind.items() if all(v))
        kinds_fail = sorted(k for k, v in by_kind.items() if not all(v))
        uncovered = sorted(set(kinds) - set(by_kind))
        # nhóm không có thành phần nào cài được (ít dữ liệu, không `power`, buộc tie với thành phần khác): nhãn của chúng
        # không được cổng tin cậy tin ("chưa kiểm") – ghi rõ thay vì im lặng
        not_plantable = sorted({c.kind for c in self.s.components} - set(kinds))
        ok = (recall >= V6_RECALL - 1e-9 and precision >= V6_PRECISION and auc >= V6_AUC and not uncovered)
        table = [f"Nhóm được phủ: {len(by_kind)}/{len(kinds)}; bắt đúng mọi thành phần cài: {', '.join(kinds_ok) or 'không'}"
                 + (f"; **trượt**: {', '.join(kinds_fail)}" if kinds_fail else "")
                 + (f"; **chưa phủ**: {', '.join(uncovered)}" if uncovered else "")
                 + (f"; không cài được (nhãn sẽ ghi \"chưa kiểm\"): {', '.join(not_plantable)}" if not_plantable else ""), ""]
        for r, rd in enumerate(rounds):
            table += [f"Vòng {r + 1}:", "", *rd["table"], ""]
        return VResult("V6", name, PASS if ok else FAIL,
                       f"{len(rounds)} vòng; bắt đúng {len(hit)}/{len(planted)} (recall {recall:.2f}, ngưỡng ≥ {V6_RECALL:.2f}), "
                       f"precision {precision:.2f} (≥ {V6_PRECISION}), AUC |z| {auc:.3f} (≥ {V6_AUC}); {len(false)} báo oan; "
                       f"nhóm bắt đúng {len(kinds_ok)}/{len(kinds)}"
                       + (f", trượt: {', '.join(kinds_fail)}" if kinds_fail else ""),
                       {"planted": planted, "hit": hit, "false": false, "recall": recall, "precision": precision, "auc": auc,
                        "kinds_ok": kinds_ok, "kinds_fail": kinds_fail, "kinds_uncovered": uncovered,
                        "kinds_not_plantable": not_plantable,
                        "rounds": [{k: v for k, v in rd.items() if k != "table"} for rd in rounds],
                        "seed": self.seed_a, "n": self.n}, table[:-1])

    def _v6_round(self, chosen: list[tuple[str, int]], ov: dict[str, float]) -> dict:
        ex = frozenset(c for c, _ in chosen)
        ma = self.meas(self.seed_a, exclude=ex)
        mp = self.meas(self.seed_a, ov, exclude=ex)
        a, b = ma.by_id(), mp.by_id()
        mn = ma.labels["min_n"]
        ids = [k for k in a if a[k].n >= mn and b[k].n >= mn]
        z = {k: (b[k].beta - a[k].beta) / math.hypot(a[k].se, b[k].se) for k in ids}
        pv = [norm_p_two_sided(z[k]) for k in ids]
        sig = dict(zip(ids, benjamini_hochberg(pv, ma.labels["q"])))
        want = dict(chosen)
        bad = {LABEL_OP, LABEL_WEAK}

        def lab(st, k):
            return st[k].label if st[k].label in bad else ""

        rank = {LABEL_OP: 1, LABEL_WEAK: -1}

        # bắt được = đổi có ý nghĩa (BH) đúng chiều VÀ nhãn đi đúng chiều: lên OP / rời Yếu khi tăng, xuống Yếu / rời OP
        # khi giảm (thành phần vốn lệch, vd OP mà bị giảm 20% có thể về "ổn" – đúng), hoặc đã ở đúng đầu thang
        def moved(k, d):
            ra, rb = rank.get(a[k].label, 0), rank.get(b[k].label, 0)
            return rb == d or (rb - ra) * d > 0

        hit = [k for k, d in chosen if k in sig and sig[k] and np.sign(z[k]) == d and moved(k, d)]
        # báo oan = thành phần không cài đổi CÓ Ý NGHĨA (BH) và vì thế đổi nhãn OP/Yếu. Chỉ đổi nhãn mà không có ý nghĩa là
        # nhiễu ở sát ngưỡng nhãn (TFT V3: 5 nhãn lật giữa hai khối seed dù không đổi gì) – không tính.
        false = [k for k in ids if k not in want and sig[k] and lab(a, k) != lab(b, k)]
        shifted = [k for k in ids if k not in want and sig[k]]                # chỉ để đọc: dịch có ý nghĩa nhưng không đổi nhãn
        recall = len(hit) / len(chosen)
        precision = len(hit) / (len(hit) + len(false)) if hit or false else float("nan")
        auc = _auc([abs(z[k]) for k in want if k in z], [abs(z[k]) for k in ids if k not in want])
        table = ["| Thành phần | Cài | Δ gốc | Δ sau cài | Đổi Δ | z | Bắt được |", "|---|---|---|---|---|---|---|"]
        for k, d in chosen:
            table.append(f"| `{k}` | {'+' if d > 0 else '−'}{100 * V6_SIZE:.0f}% | {a[k].delta:+.1f} | {b[k].delta:+.1f} | "
                         f"{b[k].delta - a[k].delta:+.1f} | {z.get(k, float('nan')):+.1f} | {'✔' if k in hit else '✘'} |")
        for k in sorted(set(false) | set(shifted), key=lambda x: -abs(z[x]))[:12]:
            what = (f"báo oan ({lab(a, k) or 'ổn'} → {lab(b, k) or 'ổn'})" if k in false
                    else "dịch có ý nghĩa, nhãn không đổi")
            table.append(f"| `{k}` (không cài) | – | {a[k].delta:+.1f} | {b[k].delta:+.1f} | {b[k].delta - a[k].delta:+.1f} | "
                         f"{z[k]:+.1f} | {what} |")
        return {"planted": chosen, "overrides": ov, "hit": hit, "false": false, "shifted": shifted, "recall": recall,
                "precision": precision, "auc": auc, "table": table}

    # ---- V7 khôi phục
    def v7(self) -> VResult:
        from .optimize import balance

        name = f"Khôi phục ({V6_PLANT} thành phần bị cài, tối ưu `{self.optimizer}`)"
        if not any(p.power for p in self.s.params):
            return VResult("V7", name, SKIP, "schema không khai báo `power` cho tham số nào")
        m0 = self.meas(self.seed_a)
        st0 = m0.by_id()
        allowed = {p.id for p in self.s.tunable(self.tune_kinds)}
        # chỉ cài vào thành phần ĐANG CÂN BẰNG ở gốc (Δ trong dải ổn, chỉnh được): đáp án đúng là chính bộ số gốc
        ok_ids = {c for c, x in st0.items() if x.label == "" and abs(x.delta) < V7_RECOVER_PTS
                  and any(p.id in allowed and p.power for p in self.s.params_of(c))}
        chosen, ov = self.v6_plan(only=ok_ids, salt=7)
        if len(chosen) < V6_PLANT:
            return VResult("V7", name, SKIP, f"chỉ {len(chosen)} thành phần đang cân bằng, đủ dữ liệu, chỉnh được để cài lệch")
        theta0 = self.s.values()
        planted = {**theta0, **ov}
        res = balance(self.c, self.optimizer, dict(self.opt_cfg), self.tune_kinds, self.kinds, self.labels, None, self.seed_a,
                      theta_start=planted, verify=False, log=self.log)
        ov_best = diff(theta0, res.theta_best)
        best = res.theta_best
        mb = self.meas(self.seed_b, ov_best)
        mg = self.meas(self.seed_b, ov)           # bản bị cài, đo trên cùng seed B
        m_ref = self.meas(self.seed_b)
        pl, rec, ref = mg.by_id(), mb.by_id(), m_ref.by_id()
        table = ["| Thành phần | Cài | Δ gốc (B) | Δ bị cài (B) | Δ sau tối ưu (B) | Tham số cuối so với gốc | Khôi phục |",
                 "|---|---|---|---|---|---|---|"]
        restored = []
        for cid, d in chosen:
            pids = [p.id for p in self.s.params_of(cid) if p.id in ov]
            devs = [100 * (best[i] / theta0[i] - 1) for i in pids]
            by_param = all(abs(best[i] - theta0[i]) <= max(V7_PARAM_PCT / 100 * theta0[i], self.s.param(i).step) for i in pids)
            z_eff = (rec[cid].beta - ref[cid].beta) / math.hypot(rec[cid].se, ref[cid].se)
            by_effect = abs(rec[cid].delta - ref[cid].delta) <= V7_RECOVER_PTS or abs(z_eff) < Z95
            ok = by_param or by_effect
            if ok:
                restored.append(cid)
            table.append(f"| `{cid}` | {'+' if d > 0 else '−'}{100 * V6_SIZE:.0f}% | {ref[cid].delta:+.1f} | {pl[cid].delta:+.1f} | "
                         f"{rec[cid].delta:+.1f} | {', '.join(f'{x:+.0f}%' for x in devs)} | "
                         f"{'✔ ' + ('số' if by_param else 'tác dụng') if ok else '✘'} |")
        planted_ids = {c for c, _ in chosen}
        bad = {LABEL_OP, LABEL_WEAK}
        new_flags = [k for k in rec if k not in planted_ids and rec[k].n >= m0.labels["min_n"]
                     and rec[k].label in bad and ref[k].label not in bad]
        changed = sorted({self.s.param(k).component for k in ov_best} - planted_ids)
        unflagged_changed = [k for k in changed if st0[k].label not in bad]
        ok = len(restored) / len(chosen) >= V7_RESTORE - 1e-9 and len(new_flags) <= V7_MAX_FALSE
        return VResult("V7", name, PASS if ok else FAIL,
                       f"khôi phục {len(restored)}/{len(chosen)} (ngưỡng ≥ {V7_RESTORE:.2f}; số ±{V7_PARAM_PCT:g}% hoặc tác dụng "
                       f"±{V7_RECOVER_PTS:g} điểm Δ); {len(new_flags)} nhãn oan mới (≤ {V7_MAX_FALSE}); thành phần ngoài bộ cài bị đổi: "
                       f"{len(changed)} (trong đó vốn ổn ở gốc: {len(unflagged_changed)}); đã tiêu {res.games_used} ván",
                       {"planted": chosen, "restored": restored, "new_flags": new_flags, "changed_other": changed,
                        "unflagged_changed": unflagged_changed, "games": res.games_used, "optimizer": self.optimizer,
                        "L": [res.L_base, res.L_best]}, table)

    # ---- V8 ổn định
    def v8(self) -> VResult:
        from .optimize import balance

        name = f"Ổn định đề xuất ({V8_RUNS} khối seed, tối ưu `{self.optimizer}`)"
        theta0 = self.s.values()
        changed = []
        for k in range(V8_RUNS):
            r = balance(self.c, self.optimizer, dict(self.opt_cfg), self.tune_kinds, self.kinds, self.labels, None, dev(k),
                        verify=False, log=self.log)
            ratio: dict[str, list[float]] = {}
            for pid, v in r.proposal.items():
                if theta0[pid] > 0:
                    ratio.setdefault(self.s.param(pid).component, []).append(v / theta0[pid] - 1)
            changed.append({c: sum(x) / len(x) for c, x in ratio.items()})
        sets = [set(c) for c in changed]
        pairs = [(i, j) for i in range(V8_RUNS) for j in range(i + 1, V8_RUNS)]
        jac = [len(sets[i] & sets[j]) / len(sets[i] | sets[j]) if sets[i] | sets[j] else 1.0 for i, j in pairs]
        common = {c for c in set().union(*sets) if sum(c in st for st in sets) >= 2}
        conflicts = [c for c in sorted(common) if len({1 if ch[c] > 0 else -1 for ch in changed if c in ch}) > 1]
        mean_j = float(np.mean(jac)) if jac else 1.0
        ok = not conflicts and mean_j >= V8_JACCARD - 1e-9
        table = ["| Thành phần | " + " | ".join(f"dev({k})" for k in range(V8_RUNS)) + " |", "|---|" + "---|" * V8_RUNS]
        for c in sorted(set().union(*sets), key=lambda c: -sum(c in st for st in sets))[:25]:
            table.append(f"| `{c}` | " + " | ".join(f"{100 * ch[c]:+.1f}%" if c in ch else "–" for ch in changed) + " |")
        return VResult("V8", name, PASS if ok else FAIL,
                       f"thành phần được đổi mỗi lần: {', '.join(str(len(x)) for x in sets)}; Jaccard TB {mean_j:.2f} (≥ {V8_JACCARD}); "
                       f"đổi ngược chiều giữa các lần: {len(conflicts)}{' – ' + ', '.join(conflicts) if conflicts else ''} (đạt khi 0)",
                       {"changed": changed, "jaccard": jac, "conflicts": conflicts, "optimizer": self.optimizer}, table)

    # ---- V9 thang chính sách
    def v9(self) -> VResult:
        name = "Thang chính sách (đấu chung)"
        pols = self.s.policies
        if len(pols) < 2:
            return VResult("V9", name, SKIP, "adapter chỉ có 1 chính sách")
        if not self.s.has("mixed_policies"):
            return VResult("V9", name, SKIP, "adapter không khai báo `mixed_policies`")
        recs, _, _ = self.run(self.seed_a, policy=",".join(pols))
        table = ["| Cặp (yếu → mạnh theo khai báo) | Tỉ lệ thắng của phe mạnh hơn | CI 95% | Số cặp |", "|---|---|---|---|"]
        ok, det = True, {}
        for weak, strong in zip(pols, pols[1:]):
            rate, se, cnt = _ratio_ci(_pair_scores(recs, weak, strong))
            lo, hi = rate - Z95 * se, rate + Z95 * se
            ok &= lo > 0.5
            det[f"{weak}<{strong}"] = {"rate": rate, "lo": lo, "hi": hi, "pairs": cnt}
            table.append(f"| {weak} < {strong} | {100 * rate:.1f}% | [{100 * lo:.1f}, {100 * hi:.1f}] | {cnt} |")
        summ = ", ".join(f"{k.replace('<', ' < ')}: {100 * v['rate']:.1f}%" for k, v in det.items())
        return VResult("V9", name, PASS if ok else FAIL,
                       f"ghế xoay vòng {', '.join(pols)}; {summ} (đạt khi cận dưới CI > 50% ở mọi bậc)", det, table)

    # ---- V10 theo chính sách
    def v10(self) -> VResult:
        name = "Δ theo chính sách"
        pols = self.s.policies
        if len(pols) < 2:
            return VResult("V10", name, SKIP, "adapter chỉ có 1 chính sách")
        ms = {p: self.meas(self.seed_a, policy=None if p == self.s.default_policy else p) for p in pols}
        st = {p: m.by_id() for p, m in ms.items()}
        mn = ms[pols[0]].labels["min_n"]
        ids = [c.id for c in self.s.components if all(st[p][c.id].n >= mn for p in pols)]
        flagged = [k for k in ids if any(st[p][k].label in (LABEL_OP, LABEL_WEAK) for p in pols)]
        flagged.sort(key=lambda k: -max(abs(st[p][k].delta) for p in pols))
        table = ["| Thành phần | " + " | ".join(pols) + " |", "|---|" + "---|" * len(pols)]
        for k in flagged[:25]:
            cells = []
            for p in pols:
                c = st[p][k]
                mark = " **OP**" if c.label == LABEL_OP else " **Yếu**" if c.label == LABEL_WEAK else ""
                cells.append(f"{c.delta:+.1f}{mark}")
            table.append(f"| `{k}` | " + " | ".join(cells) + " |")
        rho = {f"{p}~{q}": _spearman([st[p][k].delta for k in ids], [st[q][k].delta for k in ids])
               for i, p in enumerate(pols) for q in pols[i + 1:]}
        both = {p: sum(st[p][k].label in (LABEL_OP, LABEL_WEAK) for k in ids) for p in pols}
        agree = sum(1 for k in flagged if len({st[p][k].label for p in pols}) == 1)
        return VResult("V10", name, INFO,
                       f"nhãn OP/Yếu theo chính sách: {', '.join(f'{p} {v}' for p, v in both.items())}; "
                       f"{agree}/{len(flagged)} thành phần cùng nhãn ở mọi chính sách; Spearman Δ "
                       + ", ".join(f"{k.replace('~', '–')} {v:.2f}" for k, v in rho.items()),
                       {"labels": both, "agree": agree, "flagged": len(flagged), "spearman": rho}, table)

    def run_suite(self, suite: list[str]) -> list[VResult]:
        out = []
        for v in suite:
            self.log(f"{v} …")
            t0 = time.perf_counter()
            r = getattr(self, v.lower())()
            r.details["seconds"] = round(time.perf_counter() - t0, 1)
            self.log(f"{v} {r.status}: {r.summary}")
            out.append(r)
        return out


def report_md(results: list[VResult], title: str, meta: dict) -> str:
    lines = [f"# Kiểm định V1–V10 – {title}", "",
             " · ".join(f"{k}: {v}" for k, v in meta.items()), "",
             "| # | Kiểm tra | Kết quả | Tóm tắt |", "|---|---|---|---|"]
    for r in results:
        st = f"**{r.status}**" if r.status == FAIL else r.status
        lines.append(f"| {r.id} | {r.name} | {st} | {r.summary} |")
    for vid, name in LATER.items():
        lines.append(f"| {vid} | {name} | chưa cài | – |")
    for r in results:
        if r.table:
            lines += ["", f"## {r.id} – {r.name}", "", *r.table]
    return "\n".join(lines) + "\n"


def write_outputs(results: list[VResult], out: str | Path, title: str, meta: dict) -> Path:
    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    (out / "report.md").write_text(report_md(results, title, meta), encoding="utf-8")
    doc = {"meta": meta, "results": [asdict(r) for r in results]}
    (out / "validate.json").write_text(json.dumps(doc, ensure_ascii=False, indent=1, default=float) + "\n", encoding="utf-8")
    return out / "report.md"
