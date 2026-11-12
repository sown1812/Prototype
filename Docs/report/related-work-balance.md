# Nghiên cứu liên quan – cân bằng game bằng dữ liệu và AI

Tài liệu nguồn cho chương "Nghiên cứu liên quan" của báo cáo đồ án, phần công cụ tự cân bằng (`GAME_DESIGN_TFT.md` mục 11).
Tra cứu ngày 2026-11-09. Mục đánh dấu *(thứ cấp)* lấy từ bài tóm tắt của bên thứ ba, cần mở bản gốc trước khi trích dẫn chính thức.

## 1. Tổng quan

Có hai hướng tiếp cận:

1. **Studio thương mại** (Riot, Supercell): cân bằng dựa trên dữ liệu trận của người chơi thật. Họ đặt ngưỡng thống kê để phát hiện điểm lệch, còn quyết định sửa gì và sửa bao nhiêu do người thiết kế đưa ra. Không có tài liệu công khai nào cho thấy Riot dùng AI để tự chỉnh số cho TFT.
2. **Nghiên cứu học thuật và phòng lab của studio** (Hearthstone, King, EA SEED): dùng tác tử AI chơi thay người, rồi tối ưu tham số game bằng mô phỏng.

**Khoảng trống:** chưa tìm thấy công trình công bố nào dùng mô phỏng + AI để **tự cân bằng tướng, tộc/hệ, trang bị cho game auto-battler** (TFT, Dota Underlords). Công trình gần nhất về TFT [15] chỉ mô hình hoá xác suất cửa hàng. Đồ án này kết hợp hai hướng trên: dùng ngưỡng kiểu studio trên dữ liệu mô phỏng bằng bot, có tác tử giao tranh học tăng cường (L2).

## 2. Cách studio xác định "mạnh quá"

| Game | Ngưỡng / chỉ số | Nguồn |
|---|---|---|
| League of Legends | Chia theo bậc kỹ năng. Average: OP khi tỉ lệ thắng > 54%, yếu khi < 49%. Skilled: OP khi > 53,5%. Nếu tỉ lệ cấm gấp 5 lần trung bình thì ngưỡng OP hạ xuống 52,5% / 52%. Bậc Elite **không dùng tỉ lệ thắng**, chỉ xét tỉ lệ chọn và cấm. | [4], [5] *(thứ cấp cho số liệu 2023)* |
| League of Legends | Tướng mới: tỉ lệ thắng ban đầu bị sai lệch vì người chơi chưa thạo, nên Riot cân theo **đường cong thành thạo dự kiến**. Tướng khó (Aurelion Sol, Katarina) thắng nhiều hơn hẳn khi người chơi đã quen. | [6], [7] |
| Clash Royale | Tỉ lệ thắng 45–55% là chấp nhận được. Mỗi lá có tỉ lệ dùng mục tiêu riêng (Freeze khoảng 3% là "vừa"). | [8], [9] *(thứ cấp)* |
| Legends of Runeterra | Xét tỉ lệ thắng của lá bài **trong cặp vùng tốt nhất**, tỉ lệ thắng bộ bài, tỉ lệ dùng, thành tích gặp từng bộ bài, theo hạng, theo thời gian. | [10] |
| TFT | Top-4 được coi là một trận thắng. Đội cân bằng cắt dữ liệu theo nhiều chiều để xác nhận nghi vấn và tìm điểm lệch. Ở bản 14.9, Riot chỉnh **cả hệ thống** vì tỉ lệ đạt tướng 4 vàng 3★ cao hơn chuẩn họ muốn. | [1], [3], [11] |

**Rút ra:**
- Dải chấp nhận nên **không đối xứng** và **phụ thuộc mức phổ biến**.
- Ngưỡng nên **tách theo bậc kỹ năng**.
- Ngoài chỉ số từng thành phần, cần theo dõi **chỉ số hệ thống**: tỉ lệ đạt 3★, độ dài ván, độ đa dạng đội hình.

## 3. Sửa bao nhiêu – bài học về quá tay

- **TFT Reckoning** [2]: Riot nêu lỗi **"balance thrashing"**: giảm một đội hình hạng S xuống thành không chơi nổi, việc xảy ra nhiều ở nửa đầu mùa và cần tránh. Riot cũng nhận xét khung cân bằng kiểu LoL chỉ cho biết **meta hiện tại**, không cho biết **meta có thể thành gì**.
- **TFT Set 1** [1]: tốc độ thay đổi đã hơi cao, nên các bản vá nhỏ (B-patch) chỉ dùng để giảm điểm lệch mạnh.
- **TFT 11.24** [3]: chỉ một điểm lệch cũng đủ làm hỏng cả bản cập nhật.

**Rút ra:** mỗi lần chỉnh ít thành phần, bước nhỏ, có hệ số hãm. Dùng mô phỏng để thấy trước meta có thể thành gì.

## 4. Tự cân bằng bằng mô phỏng và AI

| Công trình | Phương pháp | Liên hệ với đồ án |
|---|---|---|
| Evolving the Hearthstone Meta [12] | Thuật toán tiến hoá tìm tổ hợp thay đổi thuộc tính lá bài, đưa tỉ lệ thắng giữa các bộ bài về 50%. Cân bằng ở **mức bộ bài**, không cân từng lá. | Cân theo đội hình / mốc tộc-hệ trước, rồi mới truy xuống tướng. Có thể dùng để so với vòng greedy. |
| The Many AI Challenges of Hearthstone [13] | Khảo sát: cân bằng thường làm thủ công bằng chơi thử. Đề xuất tìm bộ bài mạnh chứa lá mới, nếu quá mạnh thì giảm lá đó. | Dùng bot để "săn" đội hình áp đảo. |
| Meta-game balancing via simulation [14] | Người thiết kế khai báo **meta mục tiêu**, rồi tối ưu tham số bằng mô phỏng. | Khai báo mục tiêu trong tài liệu thiết kế, ví dụ tướng 5 vàng được mạnh hơn bao nhiêu khi cùng giá trị đội. |
| RuleSmith [17] | Tự chơi bằng LLM + **tối ưu Bayes** để cân bằng game bất đối xứng. | Phương án thay greedy khi mỗi lần đánh giá tốn kém. |
| Simulation-Driven Balancing with RL [16] | Xem cân bằng như bài toán sinh nội dung; tác tử RL chỉnh màn chơi, phần thưởng lấy từ mô phỏng. | Khuôn "mô phỏng → phần thưởng → chỉnh" giống vòng lặp của đồ án. |
| AlphaZero và luật cờ vua thay thế [18] | Đánh giá cân bằng của luật mới bằng tự chơi, không cần người. | Cơ sở cho việc dùng tác tử mạnh thay người chơi để đánh giá. |
| King – Human-Like Playtesting [19] | CNN học nước đi của người chơi thật để ước lượng độ khó màn chơi. Bám độ khó thật tốt hơn MCTS và nhanh hơn nhiều. King báo giảm 95% lần chỉnh tay *(do công ty tự công bố)*. | **Giới hạn chính của đồ án**: bot heuristic chơi không giống người. Cần hiệu chỉnh bằng chơi thử / telemetry. |
| EA SEED – kiểm thử tự động bằng RL [20], [21] | Tác tử RL thăm dò game, tìm lỗi, khai thác ngoài ý muốn; học bắt chước để kiểm tra thiết kế. Bài học: công cụ phải khớp quy trình có sẵn. | Dùng L2 như "người chơi khai thác". Công cụ chỉ đề xuất, người duyệt. |
| Probability modeling & ML in TFT [15] | Mô hình xác suất cửa hàng (kho vô hạn / hữu hạn) + Random Forest kiểm tra phân phối. | Công trình TFT duy nhất tìm được; không chỉnh cân bằng tướng. |

## 5. Tài liệu tham khảo

1. Riot Games. *Dev: TFT Set 1 Learnings*, 2019. https://nexus.leagueoflegends.com/en-us/2019/10/dev-tft-set-1-learnings/
2. Riot Games. *Dev: Teamfight Tactics Reckoning Learnings*. https://riotgames.com/en/news/dev-teamfight-tactics-reckoning-learnings
3. Upcomer. *The Three Innovators: how the TFT live balance team built Patch 11.24*. https://upcomer.com/the-three-innovators-how-the-tft-live-balance-team-built-patch-11-24/
4. Riot Games. *Dev: Champion Balance Framework*, 2019. https://nexus.leagueoflegends.com/en-au/2019/05/dev-champion-balance-framework/
5. Dot Esports. *Riot adjusting framework for how champions are considered overpowered*. https://dotesports.com/league-of-legends/news/riot-adjusting-framework-for-how-champions-are-considered-overpowered-in-league-of-legends
6. Riot Games. *Dev: Balancing New Champions*. https://www.leagueoflegends.com/en-us/news/dev/dev-balancing-new-champions/
7. Fragster. *Riot's champion balance framework explained*. https://www.fragster.de/en/lol-riots-champion-balance-framework-explained/
8. RoyaleAPI. *Champion card trends*. https://royaleapi.com/blog/champion-card-trends
9. DevTrackers. *Supercell dev – best place to talk about balance*. https://devtrackers.gg/clash-royale/p/a53b480b-best-place-to-talk-about-balance
10. Inven Global. *Four cards receive buffs, nerfs in Legends of Runeterra patch 2.9*. https://www.invenglobal.com/articles/14153/four-cards-receive-buffs-nerfs-in-legends-of-runeterra-patch-29
11. esports.gg. *Upcoming systems changes in TFT patch 14.9*. https://esports.gg/news/teamfight-tactics/upcoming-systems-changes-in-tft-patch-14-9/
12. *Evolving the Hearthstone Meta*. arXiv:1907.01623. https://arxiv.org/abs/1907.01623
13. *The Many AI Challenges of Hearthstone*. arXiv:1907.06562. https://arxiv.org/abs/1907.06562
14. *Meta-game balancing via simulation-based optimization*. arXiv:2006.04419. https://arxiv.org/abs/2006.04419
15. *Reinforcement Probability Modeling and Machine Learning-Based Estimation in Teamfight Tactics*. ACM. https://dl.acm.org/doi/10.1145/3783779.3783793
16. Rupp et al. *Simulation-Driven Balancing of Competitive Game Levels with Reinforcement Learning*. arXiv:2503.18748. https://arxiv.org/abs/2503.18748
17. *RuleSmith*. arXiv:2602.06232. https://www.arxiv.org/abs/2602.06232
18. Tomašev et al. *Assessing Game Balance with AlphaZero: Exploring Alternative Rule Sets in Chess*. arXiv:2009.04374. https://arxiv.org/abs/2009.04374
19. Gudmundsson et al. *Human-Like Playtesting with Deep Learning*. IEEE CIG 2018. https://www.Gwern.net/doc/reinforcement-learning/imitation-learning/2018-gudmundsson.pdf
20. EA SEED. *Automated game testing with deep reinforcement learning*. https://www.ea.com/seed/news/automated-game-testing-deep-reinforcement-learning
21. EA SEED. *Imitation learning for design validation in games*. https://ea.com/seed/news/imitation-learning-design-validation-games

Cần kiểm lại trước khi nộp: tên tác giả và hội nghị của [12]–[14], [17]; số liệu ngưỡng LoL năm 2023 ở [5]; ngưỡng Supercell ở [8] (nguồn thứ cấp).
