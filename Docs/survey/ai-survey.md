# Phiếu khảo sát chơi thử: cảm nhận về AI L1 so với L2

Mục trong `ROADMAP_TFT.md`: *“Chơi thử với người thật: phiếu khảo sát (Google Form) so cảm nhận AI L1 và L2,
độ khó, độ vui; tổng hợp kết quả.”*

Đây là số liệu đưa vào báo cáo và đem ra bảo vệ, nên thiết kế phải chịu được câu hỏi của hội đồng.

---

## 0. Điều phải biết trước khi thiết kế câu hỏi

**Nguồn số liệu đúng là `Tools/Balance/reports/m10-ai/README.md` (2026-10-26, bộ đề seed 4).**
Đây là thí nghiệm mới nhất và đầy đủ nhất, chạy với **L2 = v7** (`models/combat-l2.json`), trên bộ đề chưa
từng dùng để chọn checkpoint. `combat-l2.md` là báo cáo **cũ hơn**, đo checkpoint **v2** trên seed 2 — đừng
trích số từ đó cho báo cáo, vì nó nói về một mô hình khác với mô hình đang chạy trong game.

Kết quả của L2 v7 có **hai tầng, và chúng nói hai điều khác nhau**:

| Thước đo | L1 | L2 | Khoảng tin cậy 95% | Kết luận |
|---|---|---|---|---|
| **Một trận giao tranh** (300 cặp đội 8 tướng 2★) | — | **58,9%** thắng L1 | 56,1–61,7% | **L2 mạnh hơn rõ rệt** |
| Trên đội hình thật | — | **55,3%** thắng L1 | 52,5–58,1% | L2 vẫn hơn, mức nhỏ hơn |
| **Ván đầy đủ 8 người** (tỉ lệ vào top-4) | **77,9%** | **77,6%** | hạng TB 3,13 vs 3,14 | **Ngang nhau** |
| Elo (L0 = 1000) | 1080 | 1129 | — | L2 > L1 > L0 |

> Căn cứ: `m10-ai/README.md` mục “Kết luận chính” điểm 1 và điểm 3, bảng A.

**Vì sao hai tầng lại ngược nhau** — chính `README.md` điểm 3 giải thích: ván thật trừ máu theo **số sao bên
thắng còn sống**, nên *thắng đậm* mới quan trọng chứ không phải *thắng nhiều*. L2 thắng nhiều trận hơn nhưng
không thắng đậm hơn, nên quy ra hạng cuối ván thì hoà.

### Điều này định hình phiếu khảo sát thế nào

Người thử chơi **ván đầy đủ**, không chơi từng trận giao tranh rời. Nên thứ họ trải nghiệm là **tầng thứ hai**:

1. **Dự đoán: hạng cuối ván của hai mức AI sẽ gần như nhau** (77,9% vs 77,6% vào top-4). Vì vậy **H1 (độ khó
   cảm nhận) nhiều khả năng không khác nhau** — không phải vì hai AI như nhau, mà vì cơ chế trừ máu theo sao
   còn sống làm triệt tiêu lợi thế của L2 ở tầng ván.
2. **Nhưng hành vi thì khác nhau đo được**, và đây mới là chỗ đáng hỏi. `README.md` điểm 7 (hình E):
   - L2 **cơ động nhất** (~1 bước/giây) mà **vẫn giữ nhịp đánh như L0** — L1 cơ động gấp ~4 lần L0 nhưng
     **đánh ít đòn hơn**.
   - L2 **sống lâu nhất ở mọi vai trò**: đỡ đòn sống tới cuối **33,5%** (L1 26,9%, L0 16,0%);
     sát thủ **16,4%** (L1 9,9%, L0 6,2%).
3. Vì vậy **H3a và H3b có hướng dự đoán cụ thể, kiểm được**, chứ không còn là hỏi mò:
   - **Q7 (tướng có lùi/né khi sắp chết)** — dự đoán **L2 được chấm cao hơn**, vì quân L2 thật sự sống sót
     nhiều hơn đáng kể. Đây là dự đoán mạnh nhất của cả phiếu.
   - **Q8 (chọn đúng mục tiêu)** — dự đoán L2 cao hơn, vì L2 vừa cơ động vừa không mất nhịp đánh.
4. **Giả thuyết đối chứng vẫn còn giá trị:** nếu người thử *không* phân biệt được, đó là phát hiện thật — có
   nghĩa khác biệt hành vi đo được bằng máy **không đọc được bằng mắt người chơi** trong một ván bình thường.
   Kết quả đó đáng viết vào báo cáo, không phải thí nghiệm hỏng.

**Dự đoán cơ chế để kiểm:** khác biệt ở Q7 phải rõ nhất ở **đội nhiều Đỡ Đòn và Sát Thủ** — đó đúng là hai
vai trò mà chênh lệch tỉ lệ sống sót giữa L1 và L2 lớn nhất (33,5% vs 26,9% và 16,4% vs 9,9%). Mục 1.4 dựng
sẵn điều kiện để ghi lại và kiểm.

> ⚠️ Bản trước của tệp này dựng trên `combat-l2.md` (L2 = v2, seed 2) và kết luận “L1 và L2 ngang nhau”.
> **Sai**: đó là số của một checkpoint cũ. L2 đang chạy trong game là v7 và **mạnh hơn L1 rõ rệt** ở tầng
> giao tranh; chỉ ở tầng ván đầy đủ mới hoà.

## 1. Giao thức chơi thử

### 1.1 Người tham gia

- **Tối thiểu 12 người**, trùng với yêu cầu kênh thử kín của Google Play → tận dụng cùng nhóm.
- Ghi lại **kinh nghiệm chơi auto-battler** (câu Q1) để tách nhóm khi phân tích: người từng chơi TFT/DOTA
  Underlords nhận ra khác biệt hành vi tốt hơn hẳn người mới.
- Không cần người chơi giỏi. Cần **đủ người**.

### 1.2 Thiết kế: trong-người, mù đơn, đảo thứ tự

Mỗi người chơi **cả hai** AI (thiết kế trong-người/within-subject). Đây là lựa chọn bắt buộc, không phải
tuỳ chọn: với n = 12, so sánh giữa hai nhóm khác nhau sẽ không đủ lực thống kê để nói bất cứ điều gì.

| | |
|---|---|
| Mỗi người chơi | **4 ván**: 2 ván với AI **A**, 2 ván với AI **B** |
| Mù đơn | Người thử **không được biết** A/B là gì. Chỉ hiện nhãn trung tính “AI A” / “AI B” |
| Đảo thứ tự | Người có số thứ tự **lẻ** chơi A→A→B→B; người **chẵn** chơi B→B→A→A |
| Gán nhãn | **Nửa số người: A = L1, B = L2. Nửa còn lại: A = L2, B = L1** |

Hai lớp đảo này khử hai thiên lệch khác nhau, cần cả hai:
- **Đảo thứ tự** khử hiệu ứng học (ván sau bao giờ cũng chơi tốt hơn ván đầu).
- **Đảo gán nhãn** khử thiên lệch với chính chữ “A” và “B”.

> ⚠️ Người điều phối giữ bảng gán nhãn **riêng**, không để trong Google Form. Form chỉ hỏi “AI A” / “AI B”;
> việc quy A/B về L1/L2 làm **sau khi đã thu xong**, lúc phân tích.

### 1.3 Thiết lập cố định cho mọi ván

Để chỉ còn **một** biến thay đổi là mức AI:

- Độ khó bot: **Thường** cho mọi ván
- Mức AI áp cho **cả đội người chơi lẫn đội bot** (nếu không, so sánh mất ý nghĩa)
- Cho phép tua ×2; **không** cho bấm Bỏ qua — bỏ qua thì không xem được AI đánh, câu Q6–Q9 thành vô nghĩa
- Để người chơi chơi hết ván hoặc tới khi bị loại

### 1.4 Ghi lại cho mỗi ván (người điều phối ghi, không hỏi người thử)

| Trường | Vì sao cần |
|---|---|
| Mã người thử (P01…) | Ghép 4 ván của cùng một người khi phân tích theo cặp |
| Số thứ tự ván (1–4) | Kiểm hiệu ứng học |
| Nhãn hiện ra (A/B) và mức thật (L1/L2) | Giải mã khi phân tích |
| Hạng cuối (1–8) | Kiểm soát: người về hạng 1 bao giờ cũng chấm cao hơn |
| Số vòng chơi được | Thước đo thời lượng tiếp xúc với AI |
| **Số Xạ Thủ + Hỗ Trợ trong đội cuối** | Kiểm dự đoán ở mục 0.3: khác biệt phải rõ nhất khi đội nhiều vai trò biết lùi |

---

## 2. Bộ câu hỏi

Hỏi **sau mỗi ván** (Q3–Q9) và **một lần cuối buổi** (Q10–Q13).
Mỗi câu ghi rõ **phục vụ giả thuyết nào**.

### Phần A — thông tin nền (hỏi một lần, đầu buổi)

| # | Câu hỏi (VI) | Question (EN) | Dạng | Dùng để |
|---|---|---|---|---|
| Q1 | Bạn đã từng chơi game đấu trường tự động (TFT, DOTA Underlords, Hearthstone Battlegrounds…) chưa? | Have you played an auto battler before (TFT, DOTA Underlords, Hearthstone Battlegrounds…)? | Chọn một: Chưa bao giờ / Vài lần / Chơi thường xuyên | Biến tách nhóm |
| Q2 | Bạn chơi game trên điện thoại khoảng bao nhiêu giờ mỗi tuần? | Roughly how many hours a week do you play mobile games? | Chọn một: < 1 / 1–5 / 5–15 / > 15 | Mô tả mẫu |

### Phần B — hỏi sau MỖI ván (4 lần mỗi người)

| # | Câu hỏi (VI) | Question (EN) | Dạng | Giả thuyết |
|---|---|---|---|---|
| Q3 | Ván này bạn chơi với AI nào? | Which AI did you just play with? | Chọn một: AI A / AI B | Khoá dữ liệu |
| Q4 | Ván vừa rồi **khó** tới mức nào? | How **difficult** was that match? | Likert 1–5 (1 = rất dễ, 5 = rất khó) | **H1 — độ khó cảm nhận.** Dự đoán: không khác nhau |
| Q5 | Ván vừa rồi **vui** tới mức nào? | How **enjoyable** was that match? | Likert 1–5 (1 = chán, 5 = rất vui) | **H2 — độ vui.** Dự đoán: không khác nhau |
| Q6 | Tướng của bạn **đánh thông minh** tới mức nào? | How **smart** did your champions fight? | Likert 1–5 | **H3 — cảm giác thông minh tổng thể** |
| Q7 | Khi một tướng của bạn sắp chết, nó có **lùi lại hoặc né** không? | When one of your champions was about to die, did it **back away or dodge**? | Likert 1–5 (1 = không bao giờ, 5 = luôn luôn) | **H3a — nhận ra hành vi lùi.** L1 có nhánh “LùiMộtÔ” tường minh cho Xạ Thủ/Hỗ Trợ |
| Q8 | Tướng của bạn có **chọn đúng mục tiêu** không (đánh kẻ đáng đánh, không đập bừa)? | Did your champions **pick the right targets** (hitting what mattered, not whatever was nearest)? | Likert 1–5 | **H3b — nhận ra cách chọn mục tiêu** |
| Q9 | Có khoảnh khắc nào tướng của bạn làm điều gì khiến bạn thấy **ngớ ngẩn** không? Nếu có, mô tả ngắn. | Was there any moment a champion did something that struck you as **stupid**? If so, describe it briefly. | Chữ tự do, không bắt buộc | Dữ liệu định tính; bắt lỗi hành vi mà thang Likert làm trôi mất |

### Phần C — so sánh trực tiếp (hỏi một lần, cuối buổi, sau cả 4 ván)

| # | Câu hỏi (VI) | Question (EN) | Dạng | Giả thuyết |
|---|---|---|---|---|
| Q10 | Bạn có **nhận ra khác biệt** nào giữa AI A và AI B không? | Did you **notice any difference** between AI A and AI B? | Chọn một: Có, rõ ràng / Có, mơ hồ / Không | **H4 — phân biệt được hay không.** Đây là câu quan trọng nhất của cả phiếu |
| Q11 | Nếu có, khác ở chỗ nào? | If so, how did they differ? | Chữ tự do, không bắt buộc | Người chơi mô tả khác biệt bằng từ của họ — chất liệu tốt nhất cho báo cáo |
| Q12 | AI nào khiến bạn **thích chơi hơn**? | Which AI did you **prefer playing with**? | Chọn một: AI A / AI B / Như nhau | **H5 — ưa thích** |
| Q13 | AI nào **đánh giỏi hơn**? | Which AI **played better**? | Chọn một: AI A / AI B / Như nhau | **H6 — sức mạnh cảm nhận.** Đối chiếu với số đo: hoà ở tầng ván (77,9% vs 77,6% top-4) nhưng L2 hơn ở tầng giao tranh (58,9%) |

**Vì sao tách Q12 và Q13:** “thích hơn” và “giỏi hơn” không phải một. Một AI đánh chắc nhưng buồn tẻ có thể
được chấm giỏi hơn mà kém thích hơn. Gộp hai câu lại là mất đúng cái phát hiện đáng giá nhất.

**Vì sao Q7 và Q8 tách khỏi Q6:** Q6 hỏi cảm giác chung, dễ bị hạng cuối ván chi phối (“thắng thì thấy AI
giỏi”). Q7 và Q8 hỏi về **hành vi quan sát được cụ thể**, khó bị kết quả làm nhiễu hơn, và Q7 nhắm thẳng vào
chỗ hai cây hành vi thực sự khác nhau.

---

## 3. Kế hoạch phân tích

Viết **trước khi thu số liệu**. Không đổi sau khi nhìn thấy dữ liệu.

### 3.1 Mỗi câu tính gì

| Câu | Thống kê | Diễn giải |
|---|---|---|
| Q4, Q5, Q6, Q7, Q8 | Trung bình ± độ lệch chuẩn cho L1 và L2. Vì mỗi người chơi cả hai → **Wilcoxon signed-rank theo cặp** (n nhỏ, dữ liệu thứ bậc, đừng dùng t-test) | Gộp 2 ván cùng mức của mỗi người thành 1 giá trị trung bình trước khi ghép cặp |
| Q10 | Tỉ lệ “Có, rõ ràng” / “Có, mơ hồ” / “Không” + khoảng tin cậy Wilson 95% | Dùng Wilson cho khớp cách `m10-ai/README.md` báo cáo |
| Q12, Q13 | Đếm số người chọn L1 / L2 / Như nhau. **Kiểm định dấu (sign test)** so với 50-50, bỏ phiếu “Như nhau” | Đây là so sánh ưa thích trực tiếp |
| Q9, Q11 | Mã hoá chủ đề: gom các câu trả lời chữ thành nhóm (“không biết lùi”, “đánh sai mục tiêu”, “đứng im”), đếm tần suất theo mức AI | Trích dẫn nguyên văn 2–3 câu tiêu biểu vào báo cáo |
| Kiểm soát | Tương quan Spearman giữa **hạng cuối** và Q4/Q5/Q6 | Nếu tương quan mạnh thì phải báo cáo rõ là điểm bị kết quả ván chi phối |
| Dự đoán 0.3 | So Q7 giữa ván có **≥ 3 Xạ Thủ/Hỗ Trợ** và ván có **≤ 1** | Kiểm giả thuyết cơ chế, không chỉ hiệu ứng tổng |

### 3.2 Nói trước về lực thống kê — mục này bắt buộc có trong báo cáo

Với **n = 12** và thiết kế theo cặp, Wilcoxon signed-rank ở α = 0.05 chỉ đủ lực (≈ 0.8) để phát hiện
**hiệu ứng lớn (d ≈ 0.8 trở lên)**. Hiệu ứng vừa hay nhỏ sẽ **không** phát hiện được.

Hệ quả phải viết thẳng vào báo cáo:

> **Không tìm thấy khác biệt ≠ không có khác biệt.** Với cỡ mẫu này, kết quả “không khác nhau” chỉ nói được
> rằng *không có khác biệt lớn*, không loại trừ khác biệt nhỏ hoặc vừa.

Đây **không phải** điểm yếu phải giấu, nếu kết cục rơi vào ô thứ nhất của mục 3.3. Tỉ lệ vào top-4 của L1 và
L2 là 77,9% so với 77,6% — gần như trùng khít. Người chơi không thấy khác biệt về **hạng cuối ván** thì đó là
kết quả **hội tụ** với mô phỏng, không phải thí nghiệm hỏng.

Nhưng chú ý: điều đó **không** áp cho Q7 và Q8. Ở đó số liệu dự đoán một khác biệt **có hướng rõ ràng và khá
lớn** (tỉ lệ sống sót của đỡ đòn 33,5% vs 26,9%; sát thủ 16,4% vs 9,9%), nên nếu Q7/Q8 không ra khác biệt thì
đó là phát hiện thật về **tính đọc được**, chứ không phải chỉ do thiếu lực thống kê.

Muốn tăng lực: tăng số người thử lên 25–30 (tốt hơn hẳn tăng số ván mỗi người, vì các ván của cùng một người
không độc lập với nhau).

### 3.3 Ba kết cục có thể, và mỗi cái nói lên điều gì

| Kết cục | Diễn giải để viết vào báo cáo |
|---|---|
| **Q4 (độ khó) không khác, Q7/Q8 cũng không khác** | Khác biệt hành vi đo được bằng máy (L2 sống lâu hơn, cơ động hơn) **không đọc được bằng mắt** trong một ván bình thường. Kết luận có giá trị: lợi thế của L2 là lợi thế thống kê, không phải lợi thế người chơi cảm nhận được |
| **Q4 không khác, nhưng Q7/Q8 L2 cao hơn** | **Kết cục khớp dự đoán nhất.** Người chơi nhận ra quân L2 trụ lâu và xoay sở tốt hơn, dù hạng cuối ván như nhau — đúng như số liệu: hơn ở tầng giao tranh, hoà ở tầng ván. Đối chiếu Q11 với điểm 7 của `m10-ai/README.md` để chỉ ra cụ thể cái gì đọc được |
| **Q4 khác nhau rõ rệt** | Mâu thuẫn với tỉ lệ top-4 77,9% vs 77,6% → **phải giải thích**. Kiểm trước: bảng gán nhãn có lộ không, đảo thứ tự có đúng không, hạng cuối có lệch giữa hai nhóm không |

## 4. Bản để bấm vào Google Form

Tạo **ba** form riêng, đừng gộp làm một — Form không nhánh được theo số thứ tự ván.

### Form 1 — “Thông tin nền” (mỗi người điền 1 lần)

| Thứ tự | Câu | Kiểu | Lựa chọn | Bắt buộc |
|---|---|---|---|---|
| 1 | Mã người thử (người điều phối cấp) | Trả lời ngắn | — | ✔ |
| 2 | Q1 — Đã từng chơi auto-battler chưa? | Trắc nghiệm | Chưa bao giờ / Vài lần / Chơi thường xuyên | ✔ |
| 3 | Q2 — Giờ chơi game mỗi tuần | Trắc nghiệm | < 1 / 1–5 / 5–15 / > 15 | ✔ |

### Form 2 — “Sau mỗi ván” (mỗi người điền 4 lần)

Bật **“Giới hạn 1 câu trả lời”: TẮT**, và bật **“Gửi thêm câu trả lời khác”** để điền lại nhanh.

| Thứ tự | Câu | Kiểu | Lựa chọn | Bắt buộc |
|---|---|---|---|---|
| 1 | Mã người thử | Trả lời ngắn | — | ✔ |
| 2 | Ván số mấy? | Trắc nghiệm | 1 / 2 / 3 / 4 | ✔ |
| 3 | Q3 — Ván này chơi với AI nào? | Trắc nghiệm | AI A / AI B | ✔ |
| 4 | Q4 — Ván vừa rồi khó tới mức nào? | Thang tuyến tính 1–5 | 1 = Rất dễ, 5 = Rất khó | ✔ |
| 5 | Q5 — Ván vừa rồi vui tới mức nào? | Thang tuyến tính 1–5 | 1 = Chán, 5 = Rất vui | ✔ |
| 6 | Q6 — Tướng của bạn đánh thông minh tới mức nào? | Thang tuyến tính 1–5 | 1 = Rất ngớ ngẩn, 5 = Rất thông minh | ✔ |
| 7 | Q7 — Tướng sắp chết có lùi lại hoặc né không? | Thang tuyến tính 1–5 | 1 = Không bao giờ, 5 = Luôn luôn | ✔ |
| 8 | Q8 — Tướng có chọn đúng mục tiêu không? | Thang tuyến tính 1–5 | 1 = Đánh bừa, 5 = Chọn rất đúng | ✔ |
| 9 | Q9 — Có khoảnh khắc nào thấy ngớ ngẩn không? Mô tả ngắn. | Đoạn văn | — | ✘ |

### Form 3 — “Cuối buổi” (mỗi người điền 1 lần, sau cả 4 ván)

| Thứ tự | Câu | Kiểu | Lựa chọn | Bắt buộc |
|---|---|---|---|---|
| 1 | Mã người thử | Trả lời ngắn | — | ✔ |
| 2 | Q10 — Có nhận ra khác biệt giữa AI A và AI B không? | Trắc nghiệm | Có, rõ ràng / Có, mơ hồ / Không | ✔ |
| 3 | Q11 — Nếu có, khác ở chỗ nào? | Đoạn văn | — | ✘ |
| 4 | Q12 — AI nào khiến bạn thích chơi hơn? | Trắc nghiệm | AI A / AI B / Như nhau | ✔ |
| 5 | Q13 — AI nào đánh giỏi hơn? | Trắc nghiệm | AI A / AI B / Như nhau | ✔ |

### Bảng người điều phối giữ riêng (KHÔNG đưa vào Form)

| Mã người thử | Thứ tự ván | Nhãn A = | Nhãn B = |
|---|---|---|---|
| P01 | A,A,B,B | L1 | L2 |
| P02 | B,B,A,A | L1 | L2 |
| P03 | A,A,B,B | L2 | L1 |
| P04 | B,B,A,A | L2 | L1 |
| … lặp chu kỳ 4 người | | | |

Chu kỳ 4 dòng này cho **cả hai** lớp đảo cùng cân bằng. Với 12 người thì lặp đúng 3 lần.

---

## 5. Còn phải chuẩn bị

| # | Việc | Ghi chú |
|---|---|---|
| 1 | **Cách ép mức AI mà không lộ cho người thử** | Menu hiện ghi rõ “Luật / Utility / RL”. Cần chế độ điều phối đặt sẵn mức AI và hiện nhãn trung tính “AI A”/“AI B”, nếu không thì mù đơn hỏng |
| 2 | **Khoá nút Bỏ qua trong buổi thử** | Bỏ qua phần giao tranh thì Q6–Q9 vô nghĩa |
| 3 | Chuẩn bị phiếu đồng ý tham gia | Nêu rõ dữ liệu ẩn danh, dùng cho báo cáo đồ án |
| 4 | Chốt địa điểm và thiết bị | Cùng cỡ màn hình cho mọi người thì bớt một biến gây nhiễu |
| 5 | Chạy thử với **2 người** trước | Bắt câu hỏi khó hiểu và đo thời lượng thật của 4 ván. Dữ liệu chạy thử **không** gộp vào kết quả |
