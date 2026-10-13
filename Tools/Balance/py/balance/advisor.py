"""
B7 – LLM Advisor: Claude đọc báo cáo B3/B6, tự kiểm chứng giả thuyết bằng sim, rồi ghi đề xuất sửa thiết kế.

    uv run python -m balance.advisor ../runs/b3-search [--max-sims 10] [--max-turns 40] [--effort high]
    uv run python -m balance.advisor ../runs/b3-search --selftest     # chạy thử mọi tool, không gọi API

Đầu vào: thư mục run đã có report.json (python -m balance <run>).
Đầu ra:  Tools/Balance/proposals/<run>.md + .json, configs/<run>-advisor.json (gộp các đề xuất số),
         runs/<run>/advisor-transcript.jsonl (toàn bộ hội thoại để kiểm tra lại).
Claude chỉ đề xuất – không sửa code hay .asset. Đề xuất đổi luật cần làn LOGIC làm; người duyệt mọi thứ.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import re
import subprocess
import sys
import time
from datetime import date
from pathlib import Path

import numpy as np

from . import metrics
from .data import DRAW, load_run

REPO = Path(__file__).resolve().parents[4]
TOOL_DIR = REPO / "Tools" / "Balance"
SIM_DIR = TOOL_DIR / "BalanceSim"
SIM_EXE = SIM_DIR / "bin" / "Release" / "net10.0" / ("BalanceSim.exe" if sys.platform == "win32" else "BalanceSim")
ABILITY_DIR = REPO / "Assets" / "_Game" / "Scripts" / "Logic" / "Abilities"

MODEL = "claude-opus-5-5"
PRICE = {"input": 4.0, "output": 20.0, "cache_read": 0.20, "cache_write": 5.0}  # USD / 1M token
SIM_SEED = 424_242          # khác seed của báo cáo → không "học thuộc" bộ ván đã phân tích
HOLDOUT_SEED = 9_191_919    # kiểm định cuối, Claude không thấy
MAX_GAMES = {"heuristic": 8000, "search": 800}
ECONOMY_FIELDS = {"unitCost", "sellValue", "rerollCost", "foodCost", "goldPerRound"}


# =====================================================================================
# Môi trường làm việc: dữ liệu báo cáo, config gốc, sim có cache
# =====================================================================================

class Workspace:
    def __init__(self, run_dir: Path, max_sims: int, log=print):
        self.run_dir = run_dir
        self.report = json.loads((run_dir / "report.json").read_text(encoding="utf-8"))
        self.config = json.loads((run_dir / "config.json").read_text(encoding="utf-8"))
        self.units = {r["id"]: r for r in self.report["metrics"]["table"]}
        self.cfg_units = {u["id"]: u for u in self.config["units"]}
        self.max_sims = max_sims
        self.sims_used = 0
        self.sim_log: list[dict] = []
        self.proposals: list[dict] = []
        self.log = log
        self._run = None
        self._p_side_a = None
        self._sim_cache: dict[str, dict] = {}

    # ---------- dữ liệu trận (nạp lười, chỉ khi cần ví dụ) ----------
    def run(self):
        if self._run is None:
            self._run = load_run(self.run_dir)
            fit = metrics.fit_bt(self._run.battles, self._run.unit_ids)
            X, _ = metrics.bt_design(self._run.battles, self._run.unit_ids)
            self._p_side_a = fit.predict(X)
        return self._run

    def name(self, uid: str) -> str:
        return self.units.get(uid, {}).get("name") or self.cfg_units.get(uid, {}).get("name") or uid

    # ---------- config + sim ----------
    def patched(self, changes: list[dict]) -> dict:
        cfg = json.loads(json.dumps(self.config))
        cfg["version"] = "advisor"
        units = {u["id"]: u for u in cfg["units"]}
        for c in changes:
            if c["kind"] == "unit":
                units[c["id"]][c["field"]] = c["value"]
            elif c["kind"] == "ability":
                cfg["abilities"][c["id"]][c["field"]] = c["value"]
            else:
                cfg["economy"][c["field"]] = c["value"]
        return cfg

    def validate_changes(self, changes: list[dict]) -> str | None:
        if not 1 <= len(changes) <= 8:
            return "Cần 1–8 thay đổi."
        for c in changes:
            kind, field, value = c.get("kind"), c.get("field"), c.get("value")
            if not isinstance(value, int):
                return f"value phải là số nguyên: {c}"
            if kind == "unit":
                u = self.cfg_units.get(c.get("id"))
                if u is None:
                    return f"Không có quân id={c.get('id')!r}. Id hợp lệ: {', '.join(self.cfg_units)}"
                if field not in ("attack", "health"):
                    return "Quân chỉ đổi được field attack | health."
                if u.get("locked"):
                    return f"{c['id']} đang bị khoá (locked) trong config."
                if not 1 <= value <= 40:
                    return "Chỉ số quân phải trong 1–40."
            elif kind == "ability":
                a = self.config["abilities"].get(c.get("id"))
                if a is None:
                    return f"Không có kỹ năng id={c.get('id')!r}."
                if field not in ("value", "count"):
                    return "Kỹ năng chỉ đổi được field value | count."
                if a.get("locked"):
                    return f"Kỹ năng {c['id']} đang bị khoá."
                if not 0 <= value <= 20:
                    return "Tham số kỹ năng phải trong 0–20."
            elif kind == "economy":
                if field not in ECONOMY_FIELDS:
                    return f"Kinh tế chỉ đổi được: {', '.join(sorted(ECONOMY_FIELDS))}."
                if not 0 <= value <= 30:
                    return "Tham số kinh tế phải trong 0–30."
            else:
                return f"kind phải là unit | ability | economy: {c}"
        return None

    def simulate(self, cfg: dict, agents: str, games: int, seed: int) -> dict:
        """Chạy BalanceSim (đúng code luật chơi) + B3 nhanh. Cache theo nội dung config."""
        key = hashlib.sha1((json.dumps(cfg, sort_keys=True) + f"|{agents}|{games}|{seed}").encode()).hexdigest()[:14]
        if key in self._sim_cache:
            return self._sim_cache[key]
        out = self.run_dir / "advisor-sims" / key
        if not (out / "games.jsonl").exists():
            out.mkdir(parents=True, exist_ok=True)
            cfg_path = out / "config-in.json"
            cfg_path.write_text(json.dumps(cfg, ensure_ascii=False, indent=1), encoding="utf-8")
            cmd = [str(SIM_EXE)] if SIM_EXE.exists() else ["dotnet", "run", "-c", "Release", "--"]
            cmd += ["run", "--config", str(cfg_path), "--games", str(games), "--seed", str(seed),
                    "--agents", agents, "--battles", "--out", str(out)]
            t = time.perf_counter()
            res = subprocess.run(cmd, cwd=SIM_DIR, capture_output=True, text=True, encoding="utf-8",
                                 errors="replace", timeout=3600)
            if res.returncode != 0:
                raise RuntimeError(f"BalanceSim lỗi ({res.returncode}): {res.stderr[-800:] or res.stdout[-800:]}")
            self.log(f"    sim {agents} {games} ván: {time.perf_counter() - t:.0f}s")
        m = metrics.analyze(load_run(out), bands=False)
        self._sim_cache[key] = m
        return m


def _num(x, nd=0):
    if x is None or (isinstance(x, float) and (math.isnan(x) or math.isinf(x))):
        return None
    return round(float(x), nd) if nd else int(round(float(x)))


def rms_elo(m: dict) -> float:
    t = m["table"]
    ok = t[t["present"] >= metrics.MIN_PRESENT]["elo_eff"].dropna()
    return float(np.sqrt((ok ** 2).mean())) if len(ok) else float("nan")


# =====================================================================================
# Tools cho Claude
# =====================================================================================

CHANGE_ITEM = {
    "type": "object",
    "properties": {
        "kind": {"type": "string", "enum": ["unit", "ability", "economy"]},
        "id": {"type": "string", "description": "id quân (vd rat) hoặc id kỹ năng (vd buy_buff_random); bỏ trống với economy"},
        "field": {"type": "string", "description": "unit: attack|health · ability: value|count · economy: unitCost|sellValue|rerollCost|foodCost|goldPerRound"},
        "value": {"type": "integer", "description": "giá trị MỚI (tuyệt đối, không phải chênh lệch)"},
    },
    "required": ["kind", "field", "value"],
    "additionalProperties": False,
}

TOOLS = [
    {
        "name": "get_unit",
        "description": "Toàn bộ số liệu của một quân: chỉ số + kỹ năng trong config, Elo hiệu dụng/Lv1/mỗi cấp/theo dải vòng, "
                       "win rate thô, tỉ lệ dùng, hạng, cờ, ghi chú, combo/khắc chế và vị trí đứng liên quan đến quân này.",
        "input_schema": {"type": "object", "properties": {"unit_id": {"type": "string"}},
                         "required": ["unit_id"], "additionalProperties": False},
    },
    {
        "name": "get_ability_source",
        "description": "Mã C# thật của một kỹ năng (lớp Ability: trigger, Value/Count mặc định, cách nhân theo cấp). "
                       "Dùng để hiểu cơ chế trước khi đề xuất đổi luật.",
        "input_schema": {"type": "object", "properties": {"ability_id": {"type": "string"}},
                         "required": ["ability_id"], "additionalProperties": False},
    },
    {
        "name": "get_battles",
        "description": "Ví dụ trận thật có quân này ở đúng một bên, kèm xác suất thắng mà mô hình cộng tính (Bradley–Terry) dự đoán. "
                       "upset_wins = bên có quân thắng dù bị đánh giá thấp nhất (quân 'gánh' thế nào); "
                       "upset_losses = thua dù được đánh giá cao nhất; typical = ngẫu nhiên.",
        "input_schema": {"type": "object", "properties": {
            "unit_id": {"type": "string"},
            "kind": {"type": "string", "enum": ["upset_wins", "upset_losses", "typical"]},
            "n": {"type": "integer", "minimum": 1, "maximum": 6}},
            "required": ["unit_id", "kind"], "additionalProperties": False},
    },
    {
        "name": "run_sim",
        "description": "Chạy mô phỏng ván đầy đủ bằng đúng code luật chơi với config gốc + các thay đổi số, so với config gốc "
                       "trên cùng bộ seed (Common Random Numbers). Trả về Elo hiệu dụng trước/sau của quân bị đổi và mọi quân đổi cờ, "
                       "tỉ lệ hoà, rms Elo toàn roster (nhỏ hơn = cân bằng hơn). "
                       "agents=heuristic: nhanh (vài giây), bot đơn giản – dùng để sàng lọc. agents=search: bot đánh thử bóng, "
                       "sát người chơi thật hơn nhưng chậm (~2–4 phút cho 600 ván) – dùng để xác nhận đề xuất cuối. "
                       "Chỉ đổi được số (chỉ số quân, Value/Count kỹ năng, kinh tế) – không mô phỏng được đổi luật. Có giới hạn số lần gọi.",
        "input_schema": {"type": "object", "properties": {
            "changes": {"type": "array", "items": CHANGE_ITEM, "minItems": 1, "maxItems": 8},
            "agents": {"type": "string", "enum": ["heuristic", "search"]},
            "games": {"type": "integer", "description": "heuristic ≤ 8000 (gợi ý 4000) · search ≤ 800 (gợi ý 600)"}},
            "required": ["changes", "agents", "games"], "additionalProperties": False},
    },
    {
        "name": "record_proposal",
        "description": "Ghi MỘT đề xuất vào báo cáo cho người duyệt. Gọi một lần cho mỗi đề xuất, theo thứ tự ưu tiên.",
        "input_schema": {"type": "object", "properties": {
            "title": {"type": "string", "description": "ngắn, vd 'Chuột: bỏ nhân cấp ở kỹ năng khi mua'"},
            "units": {"type": "array", "items": {"type": "string"}, "description": "id các quân liên quan"},
            "kind": {"type": "string", "enum": ["số", "luật", "kinh tế"],
                     "description": "số/kinh tế: đổi số trong config (đã/có thể sim) · luật: đổi cơ chế, cần làn LOGIC sửa code"},
            "priority": {"type": "integer", "minimum": 1, "maximum": 3, "description": "1 = làm ngay"},
            "problem": {"type": "string", "description": "vấn đề, dẫn số liệu cụ thể"},
            "cause": {"type": "string", "description": "nguyên nhân cơ chế (vì sao số liệu như vậy)"},
            "change": {"type": "string", "description": "thay đổi đề xuất, cụ thể (số mới hoặc luật mới)"},
            "patch": {"type": "array", "items": CHANGE_ITEM,
                      "description": "các thay đổi số tương ứng (rỗng với đề xuất luật)"},
            "evidence": {"type": "string", "description": "kết quả sim đã chạy (agents, số ván, trước → sau ± CI) hoặc vì sao chưa sim được"},
            "verified": {"type": "boolean", "description": "true nếu đã chạy run_sim agents=search và kết quả ủng hộ"},
            "risk": {"type": "string", "description": "rủi ro / tác dụng phụ / điều cần theo dõi"}},
            "required": ["title", "units", "kind", "priority", "problem", "cause", "change", "patch", "evidence",
                         "verified", "risk"],
            "additionalProperties": False},
    },
]
for _t in TOOLS:
    _t["eager_input_streaming"] = True  # input lớn stream dần; tự validate bên dưới


def check_input(schema: dict, value, path="input") -> str | None:
    """Validate tối thiểu theo JSON schema của tool (eager streaming không để API validate hộ)."""
    t = schema.get("type")
    if t == "object":
        if not isinstance(value, dict):
            return f"{path} phải là object"
        for k in schema.get("required", []):
            if k not in value:
                return f"thiếu {path}.{k}"
        props = schema.get("properties", {})
        if schema.get("additionalProperties") is False:
            extra = set(value) - set(props)
            if extra:
                return f"{path} có trường lạ: {sorted(extra)}"
        for k, v in value.items():
            if k in props:
                err = check_input(props[k], v, f"{path}.{k}")
                if err:
                    return err
    elif t == "array":
        if not isinstance(value, list):
            return f"{path} phải là mảng"
        if len(value) < schema.get("minItems", 0) or len(value) > schema.get("maxItems", 10 ** 9):
            return f"{path} sai số phần tử"
        for i, v in enumerate(value):
            err = check_input(schema.get("items", {}), v, f"{path}[{i}]")
            if err:
                return err
    elif t == "string":
        if not isinstance(value, str):
            return f"{path} phải là chuỗi"
        if "enum" in schema and value not in schema["enum"]:
            return f"{path} phải thuộc {schema['enum']}"
    elif t == "integer":
        if not isinstance(value, int) or isinstance(value, bool):
            return f"{path} phải là số nguyên"
        if value < schema.get("minimum", -10 ** 9) or value > schema.get("maximum", 10 ** 9):
            return f"{path} ngoài khoảng cho phép"
    elif t == "boolean" and not isinstance(value, bool):
        return f"{path} phải là true/false"
    return None


class ToolError(Exception):
    pass


def tool_get_unit(ws: Workspace, unit_id: str) -> dict:
    row = ws.units.get(unit_id)
    if row is None:
        raise ToolError(f"Không có quân {unit_id!r}. Id hợp lệ: {', '.join(ws.units)}")
    cfg = ws.cfg_units[unit_id]
    ability = cfg.get("ability") or ""
    sur = ws.report.get("surrogate") or {}

    def pairs(rows):
        return [{"pair": [ws.name(a) for a in r["pair"]], "shap_elo": _num(r["shap_elo"]), "n": r.get("n"),
                 "lift_pct": _num((r.get("lift") or 0) * 100, 1), "verdict": r.get("verdict")}
                for r in rows if unit_id in r["pair"]]

    pos = next((p for p in sur.get("position_prefs", []) if p.get("id") == unit_id), None)
    return {
        "id": unit_id, "name": row["name"], "tier": row["tier"],
        "config": {"attack": cfg["attack"], "health": cfg["health"], "ability": ability,
                   "ability_params": ws.config["abilities"].get(ability), "zodiac": cfg.get("zodiac", False)},
        "elo_eff": _num(row.get("elo_eff")), "elo_eff_ci": _num(row.get("elo_eff_ci")),
        "elo_lv1": _num(row.get("elo")), "elo_per_level": _num(row.get("lv_elo")), "lv_ci": _num(row.get("lv_ci")),
        "avg_extra_level": _num(row.get("avg_extra_lvl"), 2),
        "elo_by_rounds": {b: _num(row.get(f"elo_{b}")) for b in ("1-4", "5-8", "9+")},
        "raw_winrate_one_side": _num(row.get("excl_wr"), 3), "raw_n": row.get("excl_n"),
        "battles_present": row.get("present"), "pick_rate": _num(row.get("pick"), 3),
        "avg_placement_final_board": _num(row.get("final_place"), 2), "top1_rate": _num(row.get("top1"), 3),
        "flag": row.get("flag"), "notes": row.get("notes"),
        "synergy": pairs(sur.get("synergy", [])), "counters": pairs(sur.get("counter", [])),
        "position_pref_elo_by_slot": {k: _num(v) for k, v in (pos or {}).items() if k.startswith("s") and k[1:].isdigit()},
    }


def tool_get_ability_source(ws: Workspace, ability_id: str) -> str:
    files = sorted(ABILITY_DIR.glob("*.cs"))
    consts = {}
    for f in files:
        for m in re.finditer(r'public const string (\w+) = "([^"]+)"', f.read_text(encoding="utf-8")):
            consts[m.group(2)] = m.group(1)
    const = consts.get(ability_id)
    if const is None:
        raise ToolError(f"Không thấy kỹ năng {ability_id!r}. Có: {', '.join(sorted(consts))}")
    for f in files:
        lines = f.read_text(encoding="utf-8").splitlines()
        for i, line in enumerate(lines):
            if re.search(rf"Id => \w+\.{const};", line):
                start = i
                while start > 0 and "class " not in lines[start]:
                    start -= 1
                while start > 0 and lines[start - 1].strip().startswith("///"):
                    start -= 1
                end = i
                while end < len(lines) and lines[end].rstrip() != "    }":
                    end += 1
                users = [ws.name(u) for u, c in ws.cfg_units.items() if c.get("ability") == ability_id]
                return (f"// {f.name}:{start + 1}  · dùng bởi: {', '.join(users) or '–'}"
                        f" · tham số config: {ws.config['abilities'].get(ability_id)}\n" + "\n".join(lines[start:end + 1]))
    raise ToolError(f"Không tìm thấy lớp cài đặt cho {ability_id}.")


def tool_get_battles(ws: Workspace, unit_id: str, kind: str, n: int = 4) -> list[dict]:
    if unit_id not in ws.units:
        raise ToolError(f"Không có quân {unit_id!r}.")
    run = ws.run()
    cands = []
    for b, p in zip(run.battles, ws._p_side_a):
        if b.winner == DRAW:
            continue
        a_has = any(u[0] == unit_id for u in b.a)
        b_has = any(u[0] == unit_id for u in b.b)
        if a_has == b_has:
            continue
        mine, theirs, p_mine, won = (b.a, b.b, p, b.winner == 1) if a_has else (b.b, b.a, 1 - p, b.winner == 2)
        cands.append((p_mine, won, b.round, mine, theirs))
    if kind == "upset_wins":
        pick = sorted((c for c in cands if c[1]), key=lambda c: c[0])[:n]
    elif kind == "upset_losses":
        pick = sorted((c for c in cands if not c[1]), key=lambda c: -c[0])[:n]
    else:
        rng = np.random.default_rng(len(cands))
        pick = [cands[i] for i in rng.choice(len(cands), size=min(n, len(cands)), replace=False)]

    def fmt(board):
        return [f"{ws.name(uid)} Lv{lvl} {atk}/{hp}" for uid, lvl, atk, hp in board]

    return [{"round": r, "bt_predicted_win": round(float(p), 3), "won": w,
             "my_team_front_to_back": fmt(mine), "enemy_front_to_back": fmt(theirs)}
            for p, w, r, mine, theirs in pick]


def tool_run_sim(ws: Workspace, changes: list[dict], agents: str, games: int) -> dict:
    err = ws.validate_changes(changes)
    if err:
        raise ToolError(err)
    if not 200 <= games <= MAX_GAMES[agents]:
        raise ToolError(f"games với {agents} phải trong 200–{MAX_GAMES[agents]}.")
    if ws.sims_used >= ws.max_sims:
        raise ToolError(f"Hết lượt sim ({ws.max_sims}). Hãy ghi đề xuất với bằng chứng đã có.")
    ws.sims_used += 1
    ws.log(f"  ▶ run_sim #{ws.sims_used} {agents} {games}: " + ", ".join(fmt_change(ws, c) for c in changes))
    base = ws.simulate(ws.config, agents, games, SIM_SEED)
    new = ws.simulate(ws.patched(changes), agents, games, SIM_SEED)
    result = compare(ws, base, new, {c.get("id") for c in changes if c["kind"] == "unit"} |
                     {u for c in changes if c["kind"] == "ability"
                      for u, cu in ws.cfg_units.items() if cu.get("ability") == c["id"]})
    result.update({"sim": ws.sims_used, "sims_left": ws.max_sims - ws.sims_used, "agents": agents, "games": games,
                   "seed": SIM_SEED})
    ws.sim_log.append({"changes": changes, **result})
    return result


def fmt_change(ws: Workspace, c: dict) -> str:
    if c["kind"] == "unit":
        old = ws.cfg_units[c["id"]][c["field"]]
        return f"{ws.name(c['id'])}.{c['field']} {old}→{c['value']}"
    if c["kind"] == "ability":
        old = ws.config["abilities"][c["id"]][c["field"]]
        return f"{c['id']}.{c['field']} {old}→{c['value']}"
    return f"economy.{c['field']} {ws.config['economy'][c['field']]}→{c['value']}"


def compare(ws: Workspace, base: dict, new: dict, focus: set[str]) -> dict:
    tb, tn = base["table"], new["table"]
    rows = []
    for u in tn.index:
        b, n = tb.loc[u], tn.loc[u]
        changed_flag = b["flag"] != n["flag"]
        if u in focus or changed_flag or abs((n["elo_eff"] or 0) - (b["elo_eff"] or 0)) > 15:
            rows.append({"unit": ws.name(u), "tier": int(n["tier"]), "focus": u in focus,
                         "elo_eff_before": _num(b["elo_eff"]), "elo_eff_after": _num(n["elo_eff"]),
                         "ci_after": _num(n["elo_eff_ci"]), "flag_before": b["flag"], "flag_after": n["flag"],
                         "pick_before": _num(b["pick"], 3), "pick_after": _num(n["pick"], 3)})
    rows.sort(key=lambda r: (not r["focus"], -abs((r["elo_eff_after"] or 0) - (r["elo_eff_before"] or 0))))
    return {
        "units": rows[:16],
        "draw_rate": [round(base["meta"]["draw_rate"], 4), round(new["meta"]["draw_rate"], 4)],
        "rms_elo_roster": [round(rms_elo(base), 1), round(rms_elo(new), 1)],
        "flagged_after": {f: [ws.name(u) for u in tn.index[tn["flag"] == f]] for f in ("MẠNH", "YẾU")},
        "note": "Elo so với trung bình cùng tier, nên đổi một quân cũng làm các quân cùng tier dịch nhẹ.",
    }


def tool_record_proposal(ws: Workspace, **p) -> str:
    if p["patch"]:
        err = ws.validate_changes(p["patch"])
        if err:
            raise ToolError("patch không hợp lệ: " + err)
    ws.proposals.append(p)
    ws.log(f"  ✎ đề xuất #{len(ws.proposals)} [{p['kind']}, P{p['priority']}] {p['title']}")
    return f"Đã ghi đề xuất #{len(ws.proposals)}."


HANDLERS = {
    "get_unit": tool_get_unit,
    "get_ability_source": tool_get_ability_source,
    "get_battles": tool_get_battles,
    "run_sim": tool_run_sim,
    "record_proposal": tool_record_proposal,
}
SCHEMAS = {t["name"]: t["input_schema"] for t in TOOLS}


def execute(ws: Workspace, name: str, args) -> tuple[str, bool]:
    """→ (nội dung tool_result, is_error)."""
    if name not in HANDLERS:
        return f"Tool không tồn tại: {name}", True
    err = check_input(SCHEMAS[name], args)
    if err:
        return f"INVALID_INPUT: {err}", True
    try:
        out = HANDLERS[name](ws, **args)
    except ToolError as e:
        return str(e), True
    except Exception as e:  # lỗi sim/IO: báo cho Claude để nó xoay xở, không làm sập cả phiên
        return f"Lỗi khi chạy {name}: {type(e).__name__}: {e}", True
    return (out if isinstance(out, str) else json.dumps(out, ensure_ascii=False)), False


# =====================================================================================
# Prompt
# =====================================================================================

SYSTEM = """Bạn là nhà thiết kế cân bằng (game balance designer) cho một game auto-battler 2D kiểu Super Auto Pets, chủ đề động vật / Con giáp Việt Nam.

Luật chính: phòng 4 người, kho quân chung kiểu TFT; mỗi vòng có vàng để mua quân (giá như nhau), bán, reroll, đồ ăn buff; bàn 5 ô, ô 0 là đầu hàng. Combat tự động: hai con đầu hàng đánh nhau cùng lúc, con chết thì con sau tiến lên; kỹ năng kích hoạt theo trigger (đầu trận, khi bị hạ, khi mua, khi bán, đầu/cuối lượt...). Gộp quân trùng để lên cấp (Lv2, Lv3) và kỹ năng thường nhân theo cấp. Tier cao xuất hiện ở vòng sau và được phép mạnh hơn tier thấp.

Bạn nhận báo cáo phân tích (B3 + B6) từ hàng nghìn ván bot tự chơi. Cách đọc:
- "Elo hiệu dụng": sức mạnh của quân ở cấp trung bình thực tế, so với trung bình các quân CÙNG TIER, đã khử nhiễu quân đi cùng bằng hồi quy Bradley–Terry; ±CI 95%. +35 Elo ≈ 55% khi thay một quân trung bình cùng tier. Đây là chỉ số chính; win rate thô có thể sai do quân đi cùng/cấp/vòng.
- "Elo Lv1" và "Elo/cấp" tách sức mạnh gốc với sức mạnh từ lên cấp. Quân mạnh vì lên cấp thường nên sửa cách kỹ năng nhân theo cấp, không phải chỉ số gốc.
- Cặp combo/khắc chế chỉ đáng tin khi kết luận là "xác nhận" (SHAP và dữ liệu thật cùng chiều).
- "ít mẫu": quá ít trận để kết luận – đừng sửa mạnh tay dựa trên đó.

Nhiệm vụ: tìm các vấn đề cân bằng quan trọng nhất, hiểu NGUYÊN NHÂN cơ chế (đọc mã kỹ năng, xem trận ví dụ), rồi đề xuất cách sửa cho người thiết kế duyệt.
- Với đề xuất SỐ (chỉ số quân, Value/Count kỹ năng, kinh tế): kiểm chứng bằng run_sim trước khi ghi. Sàng lọc bằng heuristic, xác nhận lựa chọn cuối bằng search. Ưu tiên thay đổi nhỏ (mỗi chỉ số ±1..2), ít thay đổi nhất mà vẫn sửa được vấn đề. Báo cáo trung thực: nếu sim không cải thiện, nói vậy.
- Với đề xuất LUẬT (đổi cơ chế kỹ năng, vd chỉ kích hoạt khi mua mới chứ không khi gộp): không mô phỏng được – nêu rõ cơ chế mới, lý do từ số liệu và mã nguồn, và cách kiểm chứng sau khi làn LOGIC cài đặt. Nếu có thể, sim một thay đổi số xấp xỉ hiệu ứng của luật mới để ước lượng.
- Tỉ lệ hoà mục tiêu ≤ 10%; nếu cao, cân nhắc nguyên nhân hệ thống.
- Bạn không sửa code hay dữ liệu; chỉ ghi đề xuất bằng record_proposal. Số lần run_sim có hạn – dùng có chủ đích.

Kết thúc: ghi 3–8 đề xuất bằng record_proposal (ưu tiên giảm dần), sau đó trả lời bằng một đoạn tổng quan ngắn gồm: bức tranh meta hiện tại, thứ tự nên làm, và patch notes ngắn cho người chơi bằng tiếng Việt và tiếng Anh cho các thay đổi số. Viết mọi thứ bằng tiếng Việt."""


def initial_message(ws: Workspace, report_md: str, max_sims: int) -> str:
    lines = ["| id | Tên | Tier | Công | Máu | Kỹ năng | Value | Count |", "|---|---|---|---|---|---|---|---|"]
    for u in ws.config["units"]:
        if not u.get("enabled", True):
            continue
        a = ws.config["abilities"].get(u.get("ability") or "", {})
        lines.append(f"| {u['id']} | {u['name']} | {u['tier']} | {u['attack']} | {u['health']} | {u.get('ability') or '–'} "
                     f"| {a.get('value', '–')} | {a.get('count', '–')} |")
    eco = ws.config["economy"]
    return (f"Phiên bản config: `{ws.config.get('version')}`. Ngân sách: tối đa {max_sims} lần run_sim.\n\n"
            f"## Config hiện tại\n\n" + "\n".join(lines) +
            f"\n\nKinh tế: {json.dumps(eco, ensure_ascii=False)}\n\n## Báo cáo phân tích\n\n{report_md}")


# =====================================================================================
# Vòng lặp agent
# =====================================================================================

class Usage:
    def __init__(self):
        self.input = self.output = self.cache_read = self.cache_write = 0

    def add(self, u):
        self.input += u.input_tokens or 0
        self.output += u.output_tokens or 0
        self.cache_read += getattr(u, "cache_read_input_tokens", 0) or 0
        self.cache_write += getattr(u, "cache_creation_input_tokens", 0) or 0

    @property
    def usd(self) -> float:
        return (self.input * PRICE["input"] + self.output * PRICE["output"] + self.cache_read * PRICE["cache_read"]
                + self.cache_write * PRICE["cache_write"]) / 1e6

    def __str__(self):
        return (f"input {self.input:,} · cache đọc {self.cache_read:,} · cache ghi {self.cache_write:,} · "
                f"output {self.output:,} ≈ ${self.usd:.2f}")


def converse(ws: Workspace, report_md: str, max_turns: int, effort: str, transcript: Path, log) -> tuple[str, Usage, str]:
    import anthropic

    client = anthropic.Anthropic()  # ANTHROPIC_API_KEY / ANTHROPIC_AUTH_TOKEN / profile `ant auth login`
    messages = [{"role": "user", "content": initial_message(ws, report_md, ws.max_sims)}]
    usage = Usage()
    final_text = ""
    served_by = MODEL
    with transcript.open("w", encoding="utf-8") as tr:
        tr.write(json.dumps({"role": "system", "content": SYSTEM}, ensure_ascii=False) + "\n")
        tr.write(json.dumps(messages[0], ensure_ascii=False) + "\n")
        for turn in range(1, max_turns + 1):
            with client.beta.messages.stream(
                model=MODEL,
                max_tokens=64000,
                system=SYSTEM,
                tools=TOOLS,
                messages=messages,
                thinking={"type": "adaptive", "display": "summarized"},
                output_config={"effort": effort},
                cache_control={"type": "ephemeral"},
                betas=["server-side-fallback-2026-07-01"],
                fallbacks="default",
            ) as stream:
                msg = stream.get_final_message()
            usage.add(msg.usage)
            served_by = msg.model
            # Giữ nguyên toàn bộ content (cả thinking) – lịch sử chỉ được nối thêm, không sửa.
            messages.append({"role": "assistant", "content": msg.content})
            tr.write(json.dumps({"role": "assistant", "model": msg.model, "stop_reason": msg.stop_reason,
                                 "content": [b.model_dump() for b in msg.content]}, ensure_ascii=False, default=str) + "\n")

            for b in msg.content:
                if b.type == "thinking" and b.thinking:
                    log("  … " + b.thinking.strip().replace("\n", " ")[:220])
                elif b.type == "text" and b.text.strip():
                    final_text = b.text
                elif b.type == "fallback":
                    log(f"  ! {b.from_.model} từ chối, {b.to.model} tiếp tục")

            if msg.stop_reason == "refusal":
                d = msg.stop_details
                raise SystemExit(f"Model từ chối yêu cầu ({getattr(d, 'category', None)}): {getattr(d, 'explanation', '')}")
            if msg.stop_reason == "max_tokens":
                raise SystemExit("Hết max_tokens giữa chừng – tăng max_tokens hoặc giảm effort.")
            if msg.stop_reason != "tool_use":
                log(f"Xong sau {turn} lượt · {usage}")
                break

            results = []
            for b in msg.content:
                if b.type != "tool_use":
                    continue
                if b.name not in ("record_proposal", "run_sim"):
                    log(f"  · {b.name}({json.dumps(b.input, ensure_ascii=False)[:120]})")
                content, is_error = execute(ws, b.name, b.input)
                if is_error:
                    log(f"    ✗ {content[:200]}")
                results.append({"type": "tool_result", "tool_use_id": b.id, "content": content, "is_error": is_error})
            messages.append({"role": "user", "content": results})
            tr.write(json.dumps(messages[-1], ensure_ascii=False) + "\n")
            log(f"[lượt {turn}] {usage}")
        else:
            log(f"Dừng ở giới hạn {max_turns} lượt.")
    return final_text, usage, served_by


# =====================================================================================
# Kiểm định cuối + báo cáo
# =====================================================================================

def combined_patch(ws: Workspace) -> list[dict]:
    merged: dict[tuple, dict] = {}
    for p in sorted(ws.proposals, key=lambda p: p["priority"]):
        if p["kind"] in ("số", "kinh tế"):
            for c in p["patch"]:
                merged.setdefault((c["kind"], c.get("id"), c["field"]), c)  # ưu tiên cao thắng khi trùng
    return list(merged.values())


def holdout(ws: Workspace, patch: list[dict], agents: str, games: int, log) -> dict | None:
    if not patch:
        return None
    log(f"Kiểm định cuối ({agents}, {games} ván, seed holdout {HOLDOUT_SEED})…")
    base = ws.simulate(ws.config, agents, games, HOLDOUT_SEED)
    new = ws.simulate(ws.patched(patch), agents, games, HOLDOUT_SEED)
    return {"agents": agents, "games": games, "seed": HOLDOUT_SEED, **compare(ws, base, new, set())}


def write_outputs(ws: Workspace, final_text: str, usage: Usage, served_by: str, patch: list[dict],
                  check: dict | None, effort: str) -> Path:
    name = ws.run_dir.name
    out_dir = TOOL_DIR / "proposals"
    out_dir.mkdir(exist_ok=True)
    L = [f"# Đề xuất cân bằng – `{name}` ({date.today().isoformat()})", "",
         f"_Sinh bởi `balance.advisor` (B7) – {served_by}, effort {effort}, {ws.sims_used} lần sim, {usage}. "
         "Đây là ĐỀ XUẤT: người thiết kế duyệt trước khi áp; đề xuất luật cần làn LOGIC cài đặt._", "",
         "## Tổng quan", "", final_text.strip() or "_(không có)_", "", "## Đề xuất", ""]
    for i, p in enumerate(sorted(ws.proposals, key=lambda p: p["priority"]), 1):
        badge = "✅ đã sim (search)" if p["verified"] else "⚠ chưa xác nhận bằng search"
        L += [f"### {i}. {p['title']}", "",
              f"**Loại:** {p['kind']} · **Ưu tiên:** P{p['priority']} · **Quân:** {', '.join(ws.name(u) for u in p['units'])} · {badge}", "",
              f"- **Vấn đề:** {p['problem']}", f"- **Nguyên nhân:** {p['cause']}", f"- **Thay đổi:** {p['change']}"]
        if p["patch"]:
            L.append(f"- **Patch:** " + ", ".join(f"`{fmt_change(ws, c)}`" for c in p["patch"]))
        L += [f"- **Bằng chứng:** {p['evidence']}", f"- **Rủi ro:** {p['risk']}", ""]

    if patch:
        cfg = ws.patched(patch)
        cfg["version"] = f"{name}-advisor"
        cfg_path = TOOL_DIR / "configs" / f"{name}-advisor.json"
        cfg_path.write_text(json.dumps(cfg, ensure_ascii=False, indent=2), encoding="utf-8")
        L += ["## Config gộp các đề xuất số", "", f"`configs/{cfg_path.name}`: " + ", ".join(f"`{fmt_change(ws, c)}`" for c in patch), ""]
    if check:
        L += [f"### Kiểm định holdout ({check['agents']}, {check['games']} ván, seed chưa dùng)", "",
              f"- rms Elo roster: {check['rms_elo_roster'][0]} → {check['rms_elo_roster'][1]} (nhỏ hơn = cân bằng hơn)",
              f"- Hoà: {check['draw_rate'][0]:.1%} → {check['draw_rate'][1]:.1%}",
              f"- Còn MẠNH: {', '.join(check['flagged_after']['MẠNH']) or 'không'} · Còn YẾU: {', '.join(check['flagged_after']['YẾU']) or 'không'}", "",
              "| Quân | Tier | Elo trước | Elo sau ± CI | Cờ |", "|---|---|---|---|---|"]
        for r in check["units"]:
            L.append(f"| {r['unit']} | {r['tier']} | {r['elo_eff_before']} | {r['elo_eff_after']} ± {r['ci_after']} "
                     f"| {r['flag_before'] or '–'} → {r['flag_after'] or '–'} |")
        L.append("")
    if ws.sim_log:
        L += ["## Nhật ký sim của advisor", "", "| # | Agents | Ván | Thay đổi | rms Elo | Hoà |", "|---|---|---|---|---|---|"]
        for s in ws.sim_log:
            L.append(f"| {s['sim']} | {s['agents']} | {s['games']} | {', '.join(fmt_change(ws, c) for c in s['changes'])} "
                     f"| {s['rms_elo_roster'][0]} → {s['rms_elo_roster'][1]} | {s['draw_rate'][0]:.1%} → {s['draw_rate'][1]:.1%} |")
    md = out_dir / f"{name}.md"
    md.write_text("\n".join(L) + "\n", encoding="utf-8")
    (out_dir / f"{name}.json").write_text(json.dumps(
        {"run": name, "model": served_by, "usage_usd": round(usage.usd, 2), "summary": final_text,
         "proposals": ws.proposals, "combined_patch": patch, "holdout": check, "sims": ws.sim_log},
        ensure_ascii=False, indent=1, default=str), encoding="utf-8")
    return md


# =====================================================================================
# Self-test (không gọi API): chạy mọi tool như Claude sẽ gọi
# =====================================================================================

def selftest(ws: Workspace, log) -> None:
    top = max(ws.units.values(), key=lambda r: abs(r.get("elo_eff") or 0) if (r.get("present") or 0) >= 300 else 0)
    uid = top["id"]
    calls = [
        ("get_unit", {"unit_id": uid}),
        ("get_unit", {"unit_id": "khong_co"}),
        ("get_ability_source", {"ability_id": ws.cfg_units[uid]["ability"]}),
        ("get_battles", {"unit_id": uid, "kind": "upset_wins", "n": 2}),
        ("run_sim", {"changes": [{"kind": "unit", "id": uid, "field": "attack", "value": 0}], "agents": "heuristic", "games": 1000}),
        ("run_sim", {"changes": [{"kind": "unit", "id": uid, "field": "health",
                                  "value": max(1, ws.cfg_units[uid]["health"] - 1)}], "agents": "heuristic", "games": 2000}),
        ("run_sim", {"changes": "sai kiểu", "agents": "heuristic", "games": 2000}),
        ("record_proposal", {"title": "selftest", "units": [uid], "kind": "số", "priority": 1, "problem": "p",
                             "cause": "c", "change": "x", "patch": [{"kind": "unit", "id": uid, "field": "health",
                                                                    "value": max(1, ws.cfg_units[uid]["health"] - 1)}],
                             "evidence": "e", "verified": False, "risk": "r"}),
    ]
    for name, args in calls:
        content, is_error = execute(ws, name, args)
        log(f"{'✗' if is_error else '✓'} {name}: {content[:300]}")
    log(f"combined patch: {combined_patch(ws)}")


# =====================================================================================

def main(argv=None) -> int:
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8")
        except AttributeError:
            pass
    ap = argparse.ArgumentParser(prog="balance.advisor", description="B7 – Claude đề xuất sửa thiết kế từ report.json")
    ap.add_argument("run_dir", type=Path)
    ap.add_argument("--max-sims", type=int, default=10)
    ap.add_argument("--max-turns", type=int, default=40)
    ap.add_argument("--effort", default="high", choices=["low", "medium", "high", "xhigh", "max"])
    ap.add_argument("--holdout-agents", default="search", choices=["heuristic", "search"])
    ap.add_argument("--holdout-games", type=int, default=600)
    ap.add_argument("--selftest", action="store_true", help="chạy thử các tool, không gọi API")
    a = ap.parse_args(argv)

    def log(msg):
        print(msg, file=sys.stderr, flush=True)

    if not (a.run_dir / "report.json").exists():
        raise SystemExit(f"Chưa có {a.run_dir}/report.json – chạy `python -m balance {a.run_dir}` trước.")
    ws = Workspace(a.run_dir, a.max_sims, log)
    if a.selftest:
        selftest(ws, log)
        return 0

    import anthropic
    report_md = (a.run_dir / "report.md").read_text(encoding="utf-8")
    try:
        final_text, usage, served_by = converse(ws, report_md, a.max_turns, a.effort,
                                                a.run_dir / "advisor-transcript.jsonl", log)
    except anthropic.AuthenticationError:
        raise SystemExit("Chưa có thông tin xác thực Claude API: đặt ANTHROPIC_API_KEY (hoặc `ant auth login`).")
    except anthropic.RateLimitError as e:
        raise SystemExit(f"Bị giới hạn tốc độ, thử lại sau {e.response.headers.get('retry-after', '?')}s.")
    except anthropic.APIStatusError as e:
        raise SystemExit(f"Lỗi API {e.status_code}: {e.message} (request id {getattr(e, 'request_id', '?')})")
    except anthropic.APIConnectionError:
        raise SystemExit("Không kết nối được Claude API – kiểm tra mạng.")

    patch = combined_patch(ws)
    check = holdout(ws, patch, a.holdout_agents, a.holdout_games, log)
    md = write_outputs(ws, final_text, usage, served_by, patch, check, a.effort)
    print(md.read_text(encoding="utf-8"))
    log(f"→ {md}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
