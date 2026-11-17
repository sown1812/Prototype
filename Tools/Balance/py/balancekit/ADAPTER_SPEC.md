# BalanceKit – Đặc tả adapter (bk_version 1)

Adapter là **một chương trình chạy riêng** (ngôn ngữ nào cũng được) nối một game với BalanceKit. Lõi BalanceKit không đọc
code game; mọi hiểu biết về game nằm ở adapter. Adapter đạt `python -m balancekit check-adapter` là dùng được với toàn bộ lõi.

Thiết kế tổng: `AUTO_BALANCE.md` (gốc repo) mục 3. Adapter mẫu: `balancekit/adapters/toy.py`.

---

## 1. Cách gọi

Lệnh adapter khai báo trong `Tools/Balance/projects/<game>.toml`:
```toml
name = "toy-deck"
[adapter]
command = ["python", "-m", "balancekit.adapters.toy", "--preset", "deck"]
cwd = "../py"          # tương đối với file .toml; bỏ trống = thư mục chứa file .toml
```
Lõi nối thêm lệnh con và tham số vào cuối `command`:

| Lệnh con | Tham số | Đầu ra | Bắt buộc |
|---|---|---|---|
| `describe` | `[--overrides F]` | `schema.json` in ra **stdout** (UTF-8) | ✔ |
| `simulate` | `--seed S --n N --out DIR [--overrides F] [--policy P]` | `DIR/records.jsonl`, `DIR/metrics.json` | ✔ |

- Thành công: mã thoát 0. Lỗi (override sai, tham số sai): mã thoát ≠ 0, thông báo trên stderr, **không** ghi kết quả dở.
- Adapter được thêm lệnh con riêng (vd Toy có `truth`); lõi không dùng chúng.
- Khả năng tuỳ chọn khai báo trong `schema.capabilities`:
  - `mixed_policies`: `--policy a,b,c` → ghế i (vị trí phe trong ván) dùng chính sách thứ i mod k; mỗi phe trong record ghi
    `policy` của nó. Cần cho V9 (thang chính sách). Một chính sách duy nhất phải cho kết quả **giống từng byte** như trước.
  - `pairs`, `clone`: dự kiến, chưa dùng ở bk_version 1 (V4 bỏ qua).

## 2. Seed và tất định (nền của CRN)

- `simulate --seed S --n N` chạy **N ván**; ván thứ i (0 ≤ i < N) **chỉ** được dùng seed `S + i`. Mỗi ván ghi ≥ 0 record,
  mọi record của ván đó mang `"seed": S + i`. Lõi dùng `seed` làm cụm (cluster) khi tính khoảng tin cậy.
- Hệ quả bắt buộc (lõi kiểm):
  - cùng overrides + `S`, `N` → `records.jsonl` **giống từng byte**;
  - `simulate(S, N)` = nối `simulate(S, k)` với `simulate(S + k, N − k)` (chạy song song, chia nhỏ được).
- Record ghi theo thứ tự seed tăng dần. JSON in với thứ tự khoá cố định.
- Seed có thể lớn tới ít nhất 2³¹ − 1 (lõi dùng các khối 1.000.000, 4.000.000, 100.000.000 – `balancekit/seeds.py`).

## 3. `schema.json`

```json
{
  "bk_version": 1,
  "game": "toy-deck",
  "title": "Toy – thẻ bài 1v1",
  "components": [
    {"id": "card01", "kind": "card", "tags": ["tag:fire@3"], "label": "Thẻ 01"},
    {"id": "tag:fire@3", "kind": "tag", "tags": []}
  ],
  "params": [
    {"id": "card01.atk", "component": "card01", "value": 10.0, "min": 5.0, "max": 15.0, "step": 0.5,
     "locked": false, "group": "atk"}
  ],
  "constraints": [
    {"type": "order", "params": ["tier1.hp", "tier2.hp", "tier3.hp"]},
    {"type": "tie",   "params": ["tag:fire@3.power", "tag:fire@5.power"]}
  ],
  "limits": {"max_step_pct": 10, "max_drift_pct": 25, "max_components_per_round": 4},
  "covariates": [{"id": "level", "label": "Cấp người chơi"}],
  "metrics": [{"id": "draw_rate", "label": "Tỉ lệ hoà", "target": [0.0, 0.05]}],
  "policies": ["normal", "greedy"],
  "default_policy": "normal",
  "outcomes": ["duel"],
  "kinds": [{"id": "card", "baseline": "mean"}],
  "capabilities": []
}
```

| Trường | Luật |
|---|---|
| `components[].id` | duy nhất, chuỗi khác rỗng. `kind` tự do (lõi chỉ dùng để gom nhóm). |
| `components[].tags` | id của **thành phần khác** (thường `kind: "tag"`) mà thành phần này góp vào. Mốc tag (vd tộc/hệ đủ 4) là thành phần riêng, có tham số riêng, xuất hiện trong `x` khi mốc bật. |
| `params[].id` | duy nhất; `component` phải tồn tại; `min ≤ value ≤ max`; `step > 0`. Lõi làm tròn đề xuất về bội của `step`. |
| `params[].locked` | `true` → lõi không bao giờ đổi; adapter **phải từ chối** override tham số khoá. |
| `params[].power` | tuỳ chọn, `1` = lớn hơn → thành phần mạnh hơn (máu, sát thương), `-1` = ngược lại (mana tối đa, thời gian hồi). Không rõ chiều → bỏ trống. Kiểm định V6 chỉ cài lệch vào tham số có `power`. |
| `constraints` | `order`: giá trị phải giữ thứ tự không giảm theo danh sách. `tie`: các tham số đổi **cùng tỉ lệ**. Mọi id phải tồn tại. |
| `limits` | `max_step_pct` (mỗi vòng), `max_drift_pct` (tổng so với gốc), `max_components_per_round`. Thiếu → mặc định 10 / 25 / 4. |
| `covariates` | biến kiểm soát; **mọi phe trong mọi record phải có đủ** các biến này (số thực). |
| `metrics` | chỉ số của ván; `target` = `[min, max]` hoặc `null`. Thêm tuỳ chọn `group` (`system` mặc định, hoặc `feel` = chỉ số cảm nhận) và `better` (`higher`/`lower`, dùng khi `feel` chưa có `target`). Xem mục 8, bước 6. |
| `policies` | ≥ 1; `default_policy` thuộc danh sách. Chính sách = cách bot chơi (vd Dễ/Thường/Khó). Khi có `mixed_policies`, xếp **từ yếu đến mạnh** (V9 kiểm thứ tự này). |
| `outcomes` | tập con của `["duel", "ffa"]`: loại record adapter sẽ ghi. |
| `kinds` | tuỳ chọn. `baseline` của mỗi `kind`: `"mean"` – Δ so với thành phần trung bình cùng nhóm (tướng so với tướng, mốc 2 so với mốc 2: mục tiêu cân bằng thông thường); `"absent"` – Δ so với không có (phần thưởng mà thiết kế muốn bằng 0); `"auto"`/thiếu – `"mean"` nếu mọi phe luôn cùng tổng trọng số của nhóm, ngược lại `"absent"`. Phần sức mạnh "đúng thiết kế" khác nhau giữa các thành phần (vd tướng đắt mạnh hơn) nên đưa vào biến kiểm soát, hoặc tách thành `kind` khác nhau. |

## 4. Overrides

```json
{"bk_version": 1, "params": {"card01.atk": 11.0, "card07.hp": 18.5}}
```
- Giá trị **tuyệt đối** (không phải phần trăm). Tham số không nêu giữ θ₀.
- Adapter **phải từ chối** (mã thoát ≠ 0): id không có trong schema, tham số `locked`, giá trị ngoài `[min, max]`.
- `describe --overrides F` trả schema với `value` đã thay → lõi kiểm override đã vào đúng chỗ.

## 5. `records.jsonl` – một dòng một cuộc đấu

```json
{"seed": 1007, "kind": "duel",
 "sides": [{"x": {"card01": 1, "card05": 2, "tag:fire@3": 1}, "cov": {"level": 2}, "policy": "normal"},
           {"x": {"card02": 1}, "cov": {"level": 3}, "policy": "normal"}],
 "outcome": {"winner": 0}}
```
- `x`: thành phần có mặt ở phe → trọng số > 0 (vd 1/3/9 theo sao). Khoá phải là id thành phần trong schema.
- `cov`: đủ mọi biến trong `schema.covariates`. `policy`: tuỳ chọn, phải thuộc `schema.policies`.
- `kind: "duel"`: đúng 2 phe; `outcome` là `{"winner": 0|1}` hoặc `{"draw": true}`.
- `kind: "ffa"`: ≥ 2 phe; `outcome` là `{"ranks": [...]}`, cùng độ dài với `sides`, 1 = nhất, được trùng hạng.
- Một ván được ghi nhiều record (vd TFT: mỗi trận PvP một `duel` + cả ván một `ffa`).

## 6. `metrics.json`

```json
{"bk_version": 1, "seed": 1000, "n": 2000, "policy": "normal",
 "metrics": {"draw_rate": 0.021},
 "effective": {"card01.atk": 11.0, "card01.hp": 20.0}}
```
- `metrics`: giá trị tổng hợp trên N ván, khoá thuộc `schema.metrics`.
- `effective`: **mọi** tham số với giá trị thực đã dùng (θ₀ + overrides) – lõi so với điều nó yêu cầu.

## 7. `check-adapter` kiểm gì

| # | Kiểm tra | Mức |
|---|---|---|
| C1 | `describe` chạy, schema đúng luật mục 3 | lỗi |
| C2 | `describe --overrides` phản ánh đúng giá trị đã đổi | lỗi |
| C3 | Từ chối override sai: id lạ, ngoài biên, tham số khoá (nếu có) | lỗi |
| C4 | `simulate` ghi records + metrics đúng luật mục 5–6, `effective` khớp overrides | lỗi |
| C5 | Tất định: hai lần chạy giống từng byte | lỗi |
| C6 | Chia nhỏ: `(S, N)` = `(S, k)` + `(S + k, N − k)` | lỗi |
| C7 | Mỗi chính sách trong `policies` chạy được | lỗi |
| C8 | Độ phủ: thành phần chưa xuất hiện trong mẫu thử | cảnh báo |

## 8. Viết adapter cho game mới – các bước
1. Làm cho game chạy được **không cần giao diện**, ngẫu nhiên qua một bộ sinh có seed, một ván = một seed.
2. Đưa mọi số cần cân bằng ra một chỗ nhận được bộ số từ ngoài (không đọc thẳng hằng số tĩnh).
3. Quyết định thành phần (cái gì có thể "OP"), tham số của từng thành phần, biến kiểm soát (tài nguyên, cấp, thời điểm).
4. Viết `describe` (xuất bảng trên) và `simulate` (chạy N ván, ghi record). Thêm file `projects/<game>.toml`.
5. Chạy `python -m balancekit check-adapter --project projects/<game>.toml` tới khi không còn lỗi.
6. (Khuyến nghị) Khai báo **chỉ số cảm nhận** `group: "feel"` cho những gì lõi không tự thấy được vì chúng cần dòng thời gian của ván.
   Lõi đã tự tính `diversity`, `top_share`, `counter_coverage`, `healthy_share` từ records (đừng khai báo trùng id). Hỏi: "người chơi
   khó chịu khi nào?" rồi đo triệu chứng đó trong lúc chạy ván – ví dụ: thắng sớm có quyết định kết quả không (tương quan thắng sớm với
   hạng cuối); người đang thua có lật được không (người thắng cuối có nằm nửa dưới ở giữa ván không); trận quá ngắn/quá dài (phân vị 10/90
   của độ dài); có ai bị loại quá sớm không. Mỗi chỉ số: một số trên N ván trong `metrics.json`, `better`, và `target` nếu thật sự có căn cứ
   (không có thì để `null`: bản đề xuất chỉ cần không xấu đi quá dung sai so với gốc). Đây là proxy đo trên bot, không thay chơi thử.
7. Thêm `[measure] kinds` nếu chỉ một loại record dùng để đo, `[tune] kinds` để giới hạn phạm vi chỉnh, `[optimize]` (n_eval, budget, …)
   nếu mô phỏng chậm. Chạy thử toàn bộ: `measure` → `attribute` → `balance --budget …` → mở `report.html`; rồi `validate` (V6, V7 chạy được
   ngay không cần viết thêm gì: lõi tự cài lệch và tự thử khôi phục).
