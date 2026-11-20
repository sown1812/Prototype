---
name: smoke-check
description: "Cổng kiểm tra nhanh trước khi commit/build: compile Logic thuần C#, chạy EditMode test Unity, test Python, quét vi phạm luật Logic. 'Smoke check', 'chạy test hết đi', 'kiểm trước khi commit'."
argument-hint: "[quick|full]"
---

# Smoke Check

`quick` (mặc định): bước 1–3. `full`: thêm bước 4–5. Báo cáo đúng kết quả; bước nào không chạy được thì ghi **SKIPPED – lý do**, không coi là pass.

## 1. Luật Logic (vài giây)
Trong `Assets/_Game/Scripts/Logic/` không được có: `using UnityEngine`, `MonoBehaviour`, `UnityEngine.Random`, `System.Random` dùng trực tiếp ngoài `SeededRandom`. Dùng Grep, liệt kê file:dòng.
Kiểm tra file `.cs`/asset mới trong `git status` đều có `.meta` đi kèm.

## 2. Compile Logic ngoài Unity
```bash
cd Tools/Balance/BalanceSim && dotnet build -c Release
```
BalanceSim link toàn bộ `Logic/**/*.cs` nên đây là cách nhanh để biết Logic compile được và không phụ thuộc Unity.

## 3. EditMode test (Unity 6000.3.11f1)
Editor: `C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe`. Assembly test Logic: `Game.Logic.Tests`.
Lưu ý (UI_ROADMAP.md mục 9):
- Editor đang mở giữ `Temp/UnityLockfile` → batchmode thoát mã 1. Khi đó robocopy project (kèm `Library`, bỏ `Temp`) sang thư mục tạm, xoá lockfile trong bản sao rồi chạy trên bản sao. Hỏi người dùng trước nếu chưa từng làm trong phiên này.
- `-testResults` / `-logFile` không nhận đường dẫn bắt đầu bằng dấu chấm; dùng thư mục không có dấu chấm (vd scratchpad).
- `-testFilter` mỗi lần một lớp.
- PowerShell: `Start-Process -Wait`, vì Unity.exe tự tách tiến trình.
```powershell
Start-Process -Wait -FilePath $unity -ArgumentList '-batchmode','-projectPath',$proj,'-runTests','-testPlatform','EditMode','-assemblyNames','Game.Logic.Tests','-testResults',$xml,'-logFile',$log
```
Đọc XML: tổng / pass / fail / skipped; với test fail in tên + thông báo + stack ngắn. Lỗi compile nằm trong log (`error CS`).

## 4. Python (full)
```bash
cd Tools/Balance/py && uv run python -m pytest -q
```

## 5. Mô phỏng tất định (full)
Chạy `dotnet run -c Release -- run --games 50 --bots normal --seed 1` hai lần, so `summary.md`: phải giống hệt. Khác nhau → có nguồn ngẫu nhiên không qua `IRandom` hoặc phụ thuộc thứ tự Dictionary/thời gian.

## 6. Báo cáo
```
## Smoke Check (<quick|full>) – <ngày>
| Bước | Kết quả | Chi tiết |
**Kết luận: PASS / FAIL / CHƯA ĐỦ** (CHƯA ĐỦ khi có bước SKIPPED)
```
FAIL → liệt kê lỗi theo thứ tự cần sửa; không tự sửa file ngoài làn của mình (xem AGENTS.md), ghi vào HANDOFF.md nếu lỗi nằm ở làn kia.
