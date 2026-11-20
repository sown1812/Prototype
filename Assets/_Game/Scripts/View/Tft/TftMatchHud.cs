using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Top HUD, standings, spectator strip and final standings for a local match.</summary>
    public sealed class TftMatchHud : MonoBehaviour
    {
        private static readonly string[] AvatarIds = { "knight", "elf", "necromancer", "dragon", "beast", "dwarf", "witch", "captain" };
        private static readonly string[] NamesVi = { "Hiệp Sĩ", "Tiên Tộc", "Tử Linh", "Rồng", "Thú", "Người Lùn", "Phù Thuỷ", "Thuyền Trưởng" };
        private static readonly string[] NamesEn = { "Knight", "Elf", "Necromancer", "Dragon", "Beast", "Dwarf", "Witch", "Captain" };
        private static readonly Color[] AvatarColors = { new Color(.25f,.48f,.7f), new Color(.2f,.65f,.38f), new Color(.43f,.28f,.62f), new Color(.77f,.27f,.18f), new Color(.65f,.47f,.18f), new Color(.45f,.32f,.2f), new Color(.56f,.25f,.65f), new Color(.18f,.56f,.62f) };

        private RectTransform _root, _top, _players, _watch, _result;
        private Text _round, _timer, _watchText, _resultTitle, _stageNumber;
        private Image _resultRibbon;
        private TftWidgets.ProgressBar _timerBar;
        private Button _ready, _pauseButton, _ownButton, _replayButton, _menuButton;
        private readonly List<PlayerRow> _rows = new List<PlayerRow>();
        private Action<int> _view;
        private Action _readyAction, _own, _replay, _menu, _pause;
        private TftMatch _resultMatch;
        private TftEndScreen _end;
        private TftToast _toast;
        private bool _standingsOpen;

        /// <summary>Màn tổng kết (Chiến thắng / Top 4 / Bị loại) – bước trước bảng xếp hạng.</summary>
        public TftEndScreen EndScreen => _end;

        /// <summary>Đáy thanh cửa hàng (12) + cao (196) + khoảng hở (12) – xem TftPrepController.BuildUi.</summary>
        private const float ShopBarClearance = 220f;
        private static readonly Color OpponentInk = new Color(1f, .62f, .55f);
        private static readonly Color[] PodiumColors = { new Color(1f, .80f, .30f), new Color(.80f, .86f, .95f), new Color(.86f, .55f, .30f) };
        private static readonly Color WinStreakInk = new Color(.97f, .46f, .13f);
        private static readonly Color LossStreakInk = new Color(.38f, .75f, 1f);
        // Màu riêng của màn này (đặt tên một chỗ; màu dùng chung nằm ở PixelUi).
        private static readonly Color RoundInkCombat = new Color(1f, .62f, .5f);      // "Vòng" ở pha giao tranh: ngả đỏ cam
        private static readonly Color RibbonWin = new Color(.78f, .55f, .12f), RibbonPodium = new Color(.34f, .42f, .62f), RibbonOther = new Color(.30f, .24f, .36f);
        private static readonly Color OwnRowTint = new Color(.45f, .34f, .08f, 1f);   // hàng của mình trong bảng kết quả
        private static readonly Color ViewingInk = new Color(.35f, .85f, .8f);        // vạch trạng thái: đang xem bàn người này
        private static readonly Color EliminatedPortrait = new Color(.45f, .45f, .45f), EliminatedPanel = new Color(.55f, .55f, .6f, .75f);
        private static readonly Color ResultScrim = new Color(.03f, .05f, .10f, .96f), ResultHalo = new Color(1f, .78f, .3f, .07f);

        private sealed class PlayerRow { public Button Button; public Image Panel, Accent, AvatarBg, Portrait; public TftWidgets.ProgressBar Hp; public Text Avatar, Name, HpText, Streak; }

        public void Build(Transform parent, Action ready, Action<int> view, Action own, Action replay, Action menu, Action pauseAction)
        {
            _readyAction = ready; _view = view; _own = own; _replay = replay; _menu = menu; _pause = pauseAction;
            _root = Ui.Rect("TftMatchHud", parent); _root.Stretch();
            // .32–.68 (691 px ở 1920) quá hẹp: "Vòng 2-5 · PvP · Giao tranh" xuống 2 dòng và đè
            // dòng tên đối thủ, còn nút Ready chỉ còn 159 px trong khi nhãn "SẴN SÀNG" rộng 160 px.
            // Nới ra .22–.78 (1075 px) thì cả hai vừa, và đo theo nhãn tiếng Việt chứ không phải tiếng Anh.
            _top = Ui.Rect("TopHud", _root); _top.anchorMin = new Vector2(.22f, 1); _top.anchorMax = new Vector2(.78f, 1); _top.pivot = new Vector2(.5f, 1); _top.sizeDelta = new Vector2(0, 70);
            PixelUi.Panel("TopPanel", _top).rectTransform.Stretch();
            _round = PixelUi.Label("Round", _top, "", PixelUi.TextRole.BlockTitle, Color.white, TextAnchor.MiddleLeft); _round.rectTransform.anchorMin = new Vector2(0, .25f); _round.rectTransform.anchorMax = new Vector2(.45f, 1); _round.rectTransform.offsetMin = new Vector2(122, 0); _round.rectTransform.offsetMax = Vector2.zero;
            // Biển số vòng "2-5" to, nền vàng như huy hiệu: người chơi liếc là biết đang ở đâu trong ván, không phải
            // đọc cả chuỗi "Vòng 2-5 · PvP · Chuẩn bị". Dòng chữ bên cạnh chỉ còn loại vòng + pha.
            var stagePlate = Ui.Surface("StagePlate", _top, PixelUi.Gold); stagePlate.raycastTarget = false;
            stagePlate.rectTransform.Place(0f, .5f, new Vector2(14, 0), new Vector2(98, 50));
            var stageInner = Ui.Surface("Inner", stagePlate.transform, PixelUi.Navy); stageInner.raycastTarget = false;
            stageInner.rectTransform.Stretch(); stageInner.rectTransform.offsetMin = new Vector2(3, 3); stageInner.rectTransform.offsetMax = new Vector2(-3, -3);
            _stageNumber = PixelUi.Label("Stage", stagePlate.transform, "", PixelUi.TextRole.Number, PixelUi.GoldBright);
            _stageNumber.rectTransform.Stretch(); Ui.Emphasize(_stageNumber); PixelUi.PixelShadow(_stageNumber);
            _round.horizontalOverflow = HorizontalWrapMode.Overflow; // thà tràn còn hơn xuống dòng đè dòng dưới
            _timerBar = TftWidgets.CreateBar("TimerTrack", "TimerFill", _top, PixelUi.Shade(.35f), PixelUi.Success); var track = _timerBar.Track; track.rectTransform.anchorMin = new Vector2(.28f,.12f); track.rectTransform.anchorMax = new Vector2(.72f,.27f); track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;
            _timer = PixelUi.Label("Timer", _top, "", PixelUi.TextRole.Body, Color.white); _timer.rectTransform.anchorMin = new Vector2(.45f,.28f); _timer.rectTransform.anchorMax = new Vector2(.64f,1); _timer.rectTransform.offsetMin = _timer.rectTransform.offsetMax = Vector2.zero;
            _ready = Ui.Button("Ready", _top, L("SẴN SÀNG", "READY"), Ui.Accent, () => _readyAction?.Invoke()); _ready.GetComponent<RectTransform>().anchorMin = new Vector2(.75f,.15f); _ready.GetComponent<RectTransform>().anchorMax = new Vector2(.98f,.85f); _ready.GetComponent<RectTransform>().offsetMin = _ready.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            _pauseButton = Ui.Button("Pause", _root, "Ⅱ", Ui.Secondary, () => _pause?.Invoke()); _pauseButton.GetComponent<RectTransform>().Place(0,1,new Vector2(20,-8),new Vector2(56,56));
            // Nút vuông nhỏ: lề chữ mặc định 16 px mỗi bên chỉ chừa ~24 px nên ký hiệu "Ⅱ" bị Best Fit cắt mất (thấy rõ
            // ở 2048×1536). Bỏ lề và cỡ cố định.
            var pauseLabel = _pauseButton.GetComponentInChildren<Text>(); pauseLabel.rectTransform.offsetMin = pauseLabel.rectTransform.offsetMax = Vector2.zero;
            pauseLabel.resizeTextForBestFit = false; pauseLabel.fontSize = 26; pauseLabel.verticalOverflow = VerticalWrapMode.Overflow;

            _players = Ui.Rect("PlayerList", _root); _players.anchorMin = new Vector2(.895f,.10f); _players.anchorMax = new Vector2(.995f,.90f); _players.offsetMin = _players.offsetMax = Vector2.zero;
            PixelUi.Panel("PlayersPanel", _players).rectTransform.Stretch();
            var list = Ui.Rect("Rows", _players); list.Stretch(); list.offsetMin = new Vector2(8,8); list.offsetMax = new Vector2(-8,-8);
            var vertical = list.gameObject.AddComponent<VerticalLayoutGroup>(); vertical.spacing = 5; vertical.childControlHeight = true; vertical.childForceExpandHeight = true;
            for (int i = 0; i < 8; i++) CreateRow(list, i);

            _watch = Ui.Rect("SpectatorBanner", _root); _watch.anchorMin = new Vector2(.3f,.84f); _watch.anchorMax = new Vector2(.72f,.9f); _watch.offsetMin = _watch.offsetMax = Vector2.zero;
            PixelUi.PanelLite("WatchPanel", _watch).rectTransform.Stretch();
            _watchText = PixelUi.Label("Label", _watch, "", PixelUi.TextRole.Body, Color.white); _watchText.rectTransform.anchorMin = Vector2.zero; _watchText.rectTransform.anchorMax = new Vector2(.72f,1); _watchText.rectTransform.offsetMin = _watchText.rectTransform.offsetMax = Vector2.zero;
            _ownButton = Ui.Button("OwnBoard", _watch, "", Ui.Secondary, () => _own?.Invoke()); _ownButton.GetComponent<RectTransform>().anchorMin = new Vector2(.72f,.1f); _ownButton.GetComponent<RectTransform>().anchorMax = new Vector2(.98f,.9f); _ownButton.GetComponent<RectTransform>().offsetMin = _ownButton.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            BuildResult();
            _end = gameObject.AddComponent<TftEndScreen>(); _end.Build(_root, ShowStandings, () => _replay?.Invoke(), () => _menu?.Invoke());
            _toast = gameObject.AddComponent<TftToast>(); _toast.Build(_root);
            Localization.Changed += RefreshLanguage; RefreshLanguage();
            ApplyLayout();
            SetMode(false, false, false);
        }

        private void OnDestroy() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if(_ready!=null)_ready.SetLabel(L("SẴN SÀNG","READY")); if(_ownButton!=null)_ownButton.SetLabel(L("Về bàn mình","My board"));
            if(_replayButton!=null)_replayButton.SetLabel(L("CHƠI LẠI","PLAY AGAIN")); if(_menuButton!=null)_menuButton.SetLabel(L("VỀ MENU","MENU"));
            // Đổi ngôn ngữ khi đang xem kết quả: dựng lại đúng bước đang mở (tổng kết hay bảng xếp hạng).
            if (_resultMatch != null && _result != null && (_result.gameObject.activeSelf || (_end != null && _end.IsVisible))) { bool standings = _standingsOpen; ShowResult(_resultMatch, false); if (standings) ShowStandings(); }
        }

        /// <summary>Thông báo nổi ngắn (đầu giai đoạn…). Không làm gì khi chưa dựng.</summary>
        public void Announce(string title, string body, TftToast.Tone tone = TftToast.Tone.Info, string icon = null, bool animate = true)
            => _toast?.Show(title, body, tone, icon, animate);

        private void ApplyLayout()
        {
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            _top.anchorMin = new Vector2(compact ? .08f : .22f,1); _top.anchorMax = new Vector2(compact ? .92f : .78f,1);
            // Đáy danh sách luôn ở TRÊN mép thanh cửa hàng (đáy 12 + cao 196 + 12 khoảng hở), không theo % chiều cao:
            // màn 4:3 hẹp ngang nên thanh cửa hàng 1260 lấn sang cột phải và đè lên danh sách khi nó kéo xuống 10% đáy.
            _players.anchorMin = new Vector2(compact ? .85f : .856f, 0f); // .856: chừa đủ chỗ để "Thuyền Trưởng" vừa một dòng ở sàn chữ 16 px (màn 1920) _players.anchorMax = new Vector2(.995f,.90f);
            _players.offsetMin = new Vector2(0f, ShopBarClearance); _players.offsetMax = Vector2.zero;
            _result.Find("ResultPanel").GetComponent<RectTransform>().anchorMin = compact ? new Vector2(.05f,.035f) : new Vector2(.18f,.06f);
            _result.Find("ResultPanel").GetComponent<RectTransform>().anchorMax = compact ? new Vector2(.95f,.965f) : new Vector2(.82f,.94f);
        }

        public void SetMode(bool match, bool prep, bool result)
        {
            if (_root == null) return;
            _root.gameObject.SetActive(match || result); _top.gameObject.SetActive(match); _players.gameObject.SetActive(match); _ready.gameObject.SetActive(prep); _pauseButton.gameObject.SetActive(match); _result.gameObject.SetActive(result);
            if (!prep) _watch.gameObject.SetActive(false);
            if (!result) { _end?.Hide(); _standingsOpen = false; }
            if (!match) _toast?.Hide();
        }

        public void Refresh(TftMatch match, bool prep, int viewId, int opponentId, int seconds, int totalSeconds, Func<TftPlayer,int> hp)
        {
            if (match == null) return;
            string phase = prep ? L("Chuẩn bị", "Prep") : L("Giao tranh", "Combat");
            _stageNumber.text = match.Stage + "-" + match.StageRound;
            _round.text = (match.IsPveRound ? "PvE" : "PvP") + " · " + phase;
            _round.color = prep ? Color.white : RoundInkCombat; // giao tranh ngả đỏ cam, chuẩn bị trắng
            bool timed = prep && totalSeconds > 0;
            _timer.gameObject.SetActive(timed); _timerBar.SetActive(timed);
            if (timed)
            {
                _timer.text = seconds + "s"; _timerBar.Set(seconds, totalSeconds);
                bool danger = seconds <= 5; _timerBar.SetFillColor(danger ? PixelUi.Danger : PixelUi.Success); _timer.canvasRenderer.SetAlpha(!danger || Mathf.FloorToInt(Time.unscaledTime * 4) % 2 == 0 ? 1 : .25f);
            }
            for (int i = 0; i < _rows.Count; i++) UpdateRow(_rows[i], match.PlayerById(i), i, viewId, opponentId, hp);
            _watch.gameObject.SetActive(prep && viewId != 0);
            if (viewId != 0) _watchText.text = string.Format(L("Đang xem: {0}", "Watching: {0}"), DisplayName(viewId));
        }

        /// <summary>
        /// Kết thúc ván: mở màn tổng kết (<see cref="TftEndScreen"/>) trước; nút "Bảng xếp hạng" mới chuyển sang
        /// bảng 8 người (<see cref="ShowStandings"/>). <paramref name="animate"/> = false cho ảnh chụp và lúc đổi ngôn ngữ.
        /// </summary>
        public void ShowResult(TftMatch match, bool animate = true)
        {
            _resultMatch=match;
            SetMode(false, false, true);
            BuildStandings(match);
            _standingsOpen = false;
            _result.gameObject.SetActive(false); // bảng xếp hạng nằm sau màn tổng kết
            if (_end != null) { _end.Animate = animate; _end.Show(match); }
            else ShowStandings();
        }

        /// <summary>Chuyển từ màn tổng kết sang bảng xếp hạng 8 người.</summary>
        public void ShowStandings()
        {
            if (_resultMatch == null) return;
            _standingsOpen = true;
            _end?.Hide();
            _result.gameObject.SetActive(true);
            _result.SetAsLastSibling();
        }

        private void BuildStandings(TftMatch match)
        {
            int place = match.PlayerById(0).Placement;
            // Lời chúc / hạng của mình đã nằm ở màn tổng kết; bảng này chỉ còn là bảng xếp hạng.
            _resultTitle.text = L("BẢNG XẾP HẠNG", "FINAL STANDINGS");
            if (_resultRibbon != null && _resultRibbon.sprite != null)
            {
                _resultRibbon.color = place == 1 ? RibbonWin : place <= 3 ? RibbonPodium : RibbonOther;
                _resultTitle.color = Color.white; // chữ trắng đọc được trên mọi màu ruy-băng
            }
            BuildPodium(match);

            var list = _result.Find("ResultPanel/Standings");
            foreach (Transform child in list) Destroy(child.gameObject);
            foreach (TftPlayer p in match.Players.OrderBy(p => p.Placement))
            {
                var row = PixelUi.PanelLite("Place" + p.Placement, list); row.color=p.Id == 0 ? OwnRowTint : PixelUi.NavyRaised;
                var le = row.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 48;
                var rank = PixelUi.Label("Rank", row.transform, "#" + p.Placement, PixelUi.TextRole.Body, PixelUi.GoldBright, TextAnchor.MiddleLeft);
                rank.rectTransform.anchorMin = new Vector2(0,0); rank.rectTransform.anchorMax = new Vector2(.07f,1); rank.rectTransform.offsetMin = new Vector2(16,0); rank.rectTransform.offsetMax = Vector2.zero;
                Avatar(row.transform, p, new Vector2(.07f,.1f), new Vector2(.12f,.9f));
                var name = PixelUi.Label("Name", row.transform, DisplayName(p.Id), PixelUi.TextRole.Body, PixelUi.Ink, TextAnchor.MiddleLeft);
                name.rectTransform.anchorMin = new Vector2(.13f,0); name.rectTransform.anchorMax = new Vector2(.33f,1); name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;
                var hpText = PixelUi.Label("Hp", row.transform, Mathf.Max(0,p.Hp) + " " + L("máu","HP"), PixelUi.TextRole.Body, PixelUi.Ink, TextAnchor.MiddleLeft);
                hpText.rectTransform.anchorMin = new Vector2(.33f,0); hpText.rectTransform.anchorMax = new Vector2(.45f,1); hpText.rectTransform.offsetMin = hpText.rectTransform.offsetMax = Vector2.zero;
                // Đội hình cuối là hàng icon tướng nhỏ + số sao (C9.2); bản cũ ghép tên bằng chữ nên dòng
                // của người hạng 1 xuống dòng và tràn sang dòng dưới.
                var team = Ui.Rect("Team", row.transform); team.anchorMin = new Vector2(.46f,.12f); team.anchorMax = new Vector2(.99f,.88f); team.offsetMin = team.offsetMax = Vector2.zero;
                var teamRow = team.gameObject.AddComponent<HorizontalLayoutGroup>(); teamRow.spacing = 4; teamRow.childAlignment = TextAnchor.MiddleLeft; teamRow.childControlWidth = false; teamRow.childForceExpandWidth = false;
                if (p.Board.Count == 0)
                {
                    // Người bị loại không còn đội trên sân: ghi rõ thay vì để trống hơn nửa dòng.
                    var gone = PixelUi.Label("Eliminated", team, L("Bị loại", "Eliminated"), PixelUi.TextRole.Caption, PixelUi.MutedInk, TextAnchor.MiddleLeft);
                    gone.gameObject.AddComponent<LayoutElement>().preferredWidth = 200;
                }
                foreach (var champion in p.Board.Values.OrderByDescending(c => c.Star).Take(8))
                {
                    var cell = Ui.Rect("Unit", team); cell.sizeDelta = new Vector2(40,40);
                    cell.gameObject.AddComponent<LayoutElement>().preferredWidth = 40;
                    var icon = PixelSharp.Apply(Ui.Image("Icon", cell, Color.white, TftPlaceholderArt.ChampionSprite(champion.Def.Id, TftArt.Database?.ChampionSprite(champion.Def.Id))));
                    // Viền trong suốt của sprite tướng chiếm gần nửa khung: cho ảnh tràn ra ngoài ô để nhân vật đủ to.
                    icon.preserveAspect = true; icon.rectTransform.Stretch(); icon.rectTransform.offsetMin = new Vector2(-10, -6); icon.rectTransform.offsetMax = new Vector2(10, 14);
                    // Giữ cỡ 16 (sàn MinFontSize): ô icon chỉ rộng 40 px nên ★★★ khó chứa ở Caption (18) – chưa đo.
                    var stars = Ui.Text("Stars", cell, new string('★', champion.Star), 16, PixelUi.GoldBright);
                    stars.rectTransform.anchorMin = new Vector2(0,0); stars.rectTransform.anchorMax = new Vector2(1,.34f); stars.rectTransform.offsetMin = stars.rectTransform.offsetMax = Vector2.zero; Ui.Stroke(stars);
                }
            }
        }

        /// <summary>Bục hạng 1–3: bệ cao thấp khác nhau, avatar và tên ở trên bệ.</summary>
        private void BuildPodium(TftMatch match)
        {
            var podium = _result.Find("ResultPanel/Podium");
            foreach (Transform child in podium) Destroy(child.gameObject);
            int[] places = { 2, 1, 3 };
            float[] steps = { .42f, .55f, .33f };
            for (int i = 0; i < places.Length; i++)
            {
                TftPlayer p = match.Players.FirstOrDefault(x => x.Placement == places[i]);
                if (p == null) continue;
                float height = steps[i];
                var slot = Ui.Rect("Podium" + places[i], podium);
                slot.anchorMin = new Vector2(i / 3f + .01f, 0); slot.anchorMax = new Vector2((i + 1) / 3f - .01f, 1); slot.offsetMin = slot.offsetMax = Vector2.zero;

                // Bệ vàng / bạc / đồng. KHÔNG dùng PixelUi.Panel: ui_panel là sprite đục, tô màu lên thì vàng/bạc/đồng
                // bị nhân thành gần đen (ba khối tối chỉ còn viền màu). ui_surface sáng nên tô ra đúng màu.
                var block = Ui.Surface("Block", slot, PodiumColors[places[i] - 1]); block.raycastTarget = false;
                block.rectTransform.anchorMin = Vector2.zero; block.rectTransform.anchorMax = new Vector2(1,height); block.rectTransform.offsetMin = block.rectTransform.offsetMax = Vector2.zero;
                // Hạng ở nửa trên bệ, tên người chơi ở nửa dưới – tên nằm TRÊN bệ thì avatar to không còn chỗ.
                var rank = Ui.Text("Rank", block.transform, "#" + places[i], places[i] == 1 ? 40 : 32, Color.white);
                rank.rectTransform.Stretch(); rank.rectTransform.offsetMin = new Vector2(0, 26); Ui.Emphasize(rank); Ui.Stroke(rank); // chữ trắng viền tối đọc được trên bệ sáng
                // Best-fit 16–20 cố ý: tên dài ("Thuyền Trưởng") phải co để vừa bệ hẹp, không có vai trò chữ nào co được.
                var name = Ui.Text("Name", block.transform, DisplayName(p.Id), 20, Color.white, TextAnchor.LowerCenter);
                name.rectTransform.Stretch(); name.rectTransform.offsetMin = new Vector2(6, 6); name.rectTransform.offsetMax = new Vector2(-6, 0);
                name.resizeTextForBestFit = true; name.resizeTextMinSize = 16; name.resizeTextMaxSize = 20; Ui.Stroke(name);

                int faceSize = places[i] == 1 ? 88 : 70;
                var face = Ui.Rect("Face", slot);
                face.anchorMin = new Vector2(.5f,height); face.anchorMax = new Vector2(.5f,height); face.pivot = new Vector2(.5f,0);
                face.sizeDelta = new Vector2(faceSize,faceSize); face.anchoredPosition = new Vector2(0,4);
                Avatar(face, p, Vector2.zero, Vector2.one);
            }
        }

        /// <summary>Avatar art thật nếu có, không thì vòng tròn màu + chữ cái đầu – giống hàng người chơi.</summary>
        private static void Avatar(Transform parent, TftPlayer p, Vector2 anchorMin, Vector2 anchorMax)
        {
            int id = Mathf.Clamp(p.Id, 0, 7);
            Sprite face = TftArt.Ui("avatar_" + p.AvatarId);
            var holder = Ui.Rect("Avatar", parent);
            holder.anchorMin = anchorMin; holder.anchorMax = anchorMax; holder.offsetMin = holder.offsetMax = Vector2.zero;
            if (face != null)
            {
                var portrait = PixelSharp.Apply(Ui.Image("Portrait", holder, Color.white, face)); portrait.preserveAspect = true; portrait.rectTransform.Stretch();
                return;
            }
            Ui.Ellipse("Bg", holder, AvatarColors[id]).rectTransform.Stretch();
            PixelUi.Label("Initial", holder, NamesEn[id].Substring(0,1), PixelUi.TextRole.Body, Color.white).rectTransform.Stretch();
        }

        public static string DisplayName(int id) { id = Mathf.Clamp(id, 0, 7); return Localization.Language == GameLanguage.Vietnamese ? NamesVi[id] : NamesEn[id]; }
        public static string AvatarId(int id) => AvatarIds[Mathf.Clamp(id,0,7)];

        public void ShowDamage(int playerId,int damage)
        {
            if(damage<=0||playerId<0||playerId>=_rows.Count)return;
            PlayerRow row=_rows[playerId]; var text=PixelUi.Label("Damage",row.Panel.transform,"-"+damage,PixelUi.TextRole.Number,PixelUi.Danger);
            text.rectTransform.Place(.75f,.5f,Vector2.zero,new Vector2(100,42)); StartCoroutine(FloatDamage(text));
        }

        private static IEnumerator FloatDamage(Text text)
        {
            float elapsed=0; Vector2 start=text.rectTransform.anchoredPosition;
            while(elapsed<1.1f&&text!=null){elapsed+=Time.unscaledDeltaTime;text.rectTransform.anchoredPosition=start+Vector2.up*elapsed*42;Color c=text.color;c.a=1-Mathf.Clamp01(elapsed/1.1f);text.color=c;yield return null;}
            if(text!=null) Destroy(text.gameObject);
        }

        private void CreateRow(Transform parent, int id)
        {
            // Panel giữ nguyên màu sprite (sprite đục: tô màu nhân ra gần đen). Trạng thái hàng (mình / đang xem /
            // đối thủ / đã bị loại) thể hiện bằng vạch màu ở mép trái + màu chữ, không bằng việc nhuộm cả hàng.
            var panel = PixelUi.PanelLite("Player" + id, parent);panel.color=Color.white;
            var accent = Ui.Image("Accent", panel.transform, Color.clear); accent.raycastTarget = false;
            accent.rectTransform.anchorMin = new Vector2(0, 0); accent.rectTransform.anchorMax = new Vector2(0, 1);
            accent.rectTransform.offsetMin = new Vector2(0, 6); accent.rectTransform.offsetMax = new Vector2(8, -6); // nằm trên viền trái như một thẻ đánh dấu
            var button = panel.gameObject.AddComponent<Button>(); button.targetGraphic = panel; int captured = id; button.onClick.AddListener(() => _view?.Invoke(captured));
            var avatarBg = Ui.Ellipse("Avatar", panel.transform, AvatarColors[id]); avatarBg.rectTransform.anchorMin = new Vector2(.02f,.18f); avatarBg.rectTransform.anchorMax = new Vector2(.27f,.82f); avatarBg.rectTransform.offsetMin = avatarBg.rectTransform.offsetMax = Vector2.zero;
            var avatar = PixelUi.Label("Initial", avatarBg.transform, NamesEn[id].Substring(0,1), PixelUi.TextRole.Body, Color.white); avatar.rectTransform.Stretch();
            var portrait = Ui.Image("Portrait", panel.transform, Color.white); portrait.preserveAspect = true; portrait.raycastTarget = false;
            portrait.rectTransform.anchorMin = new Vector2(.02f,.08f); portrait.rectTransform.anchorMax = new Vector2(.27f,.92f); portrait.rectTransform.offsetMin = portrait.rectTransform.offsetMax = Vector2.zero; portrait.gameObject.SetActive(false);
            // Best-fit 16–18 cố ý (xem dòng dưới): hàng người chơi chật, "Thuyền Trưởng" rộng hơn cột tên.
            var name = Ui.Text("Name", panel.transform, "", 18, Color.white, TextAnchor.MiddleLeft); name.rectTransform.anchorMin = new Vector2(.3f,.48f); name.rectTransform.anchorMax = new Vector2(.78f,.96f); name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;
            // "Thuyền Trưởng" rộng hơn cột tên: co chữ thay vì xuống dòng đè thanh máu. Ở sàn 16 px (màn 1920) vẫn
            // chưa vừa: không cho xuống dòng (Truncate sẽ cắt mất "Trưởng"), để tràn nhẹ sang khoảng trống trước số ±máu.
            name.resizeTextForBestFit = true; name.resizeTextMinSize = PixelUi.MinFontSize; name.resizeTextMaxSize = 18; name.verticalOverflow = VerticalWrapMode.Truncate; name.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Emphasize(name); PixelUi.PixelShadow(name);
            var hpBar = TftWidgets.CreateBar("HpTrack", "Hp", panel.transform, PixelUi.Shade(.45f), PixelUi.Success); var hpTrack = hpBar.Track; hpTrack.rectTransform.anchorMin = new Vector2(.3f,.16f); hpTrack.rectTransform.anchorMax = new Vector2(.76f,.38f); hpTrack.rectTransform.offsetMin = hpTrack.rectTransform.offsetMax = Vector2.zero;
            var hpText = PixelUi.Label("HpText", panel.transform, "", PixelUi.TextRole.Caption, Color.white, TextAnchor.MiddleRight); hpText.rectTransform.anchorMin = new Vector2(.76f,.06f); hpText.rectTransform.anchorMax = new Vector2(.97f,.46f); hpText.rectTransform.offsetMin = hpText.rectTransform.offsetMax = Vector2.zero;
            var streak = PixelUi.Label("Streak", panel.transform, "", PixelUi.TextRole.Caption, PixelUi.GoldBright, TextAnchor.MiddleRight); streak.rectTransform.anchorMin = new Vector2(.78f,.5f); streak.rectTransform.anchorMax = new Vector2(.97f,.95f); streak.rectTransform.offsetMin = streak.rectTransform.offsetMax = Vector2.zero;
            accent.transform.SetAsLastSibling(); // vạch trạng thái vẽ trên cùng, đè cả avatar
            _rows.Add(new PlayerRow { Button=button, Panel=panel, Accent=accent, Hp=hpBar, AvatarBg=avatarBg, Portrait=portrait, Avatar=avatar, Name=name, HpText=hpText, Streak=streak });
        }

        private static void UpdateRow(PlayerRow row, TftPlayer p, int id, int viewId, int opponentId, Func<TftPlayer,int> shownHp)
        {
            if (p == null) { row.Panel.gameObject.SetActive(false); return; }
            row.Panel.gameObject.SetActive(true);
            Sprite face = TftArt.Ui("avatar_" + p.AvatarId);
            row.Portrait.sprite = face; row.Portrait.gameObject.SetActive(face != null); row.AvatarBg.enabled = face == null; row.Avatar.enabled = face == null;
            row.Portrait.color = p.Placement > 0 ? EliminatedPortrait : Color.white;
            int hp = shownHp(p); float f = Mathf.Clamp01(hp/(float)TftRules.StartHp);
            row.Name.text = DisplayName(id) + (p.Placement > 0 ? "  #" + p.Placement : ""); row.HpText.text = hp.ToString();
            // Đối thủ vòng này: chữ đỏ + nền đỏ trầm (không dùng emoji ⚔ – font không có glyph, máy khác hiện ô trống).
            row.Name.color = id == opponentId ? OpponentInk : Color.white;
            row.Hp.Set(f, 1f); row.Hp.SetFillColor(f < .3f ? PixelUi.Danger : PixelUi.Success);
            // Chuỗi thắng cam "+3", chuỗi thua xanh "-2"; bản cũ dùng emoji 🔥/❄ không có trong font.
            row.Streak.text = p.Streak == 0 ? "" : (p.Streak > 0 ? "+" : "") + p.Streak;
            row.Streak.color = p.Streak > 0 ? WinStreakInk : LossStreakInk;
            row.Panel.color = p.Placement > 0 ? EliminatedPanel : Color.white;
            row.Accent.color = p.Placement > 0 ? Color.clear : id == 0 ? PixelUi.GoldBright : id == viewId ? ViewingInk : id == opponentId ? PixelUi.BoardEnemy : Color.clear;
            row.Button.interactable = p.Placement == 0;
        }

        private void BuildResult()
        {
            _result = Ui.Rect("ResultScreen", _root); _result.Stretch();
            // Nền tối phủ cả CANVAS, không chỉ SafeArea: ở 2400×1080 có tai thỏ, bản cũ để lộ một dải 120 px
            // bên trái và chỉ ~12 px bên phải nên trông lệch.
            var resultScrim = Ui.Image("Scrim", _result, ResultScrim); resultScrim.rectTransform.Stretch(); FullBleed.Apply(resultScrim.rectTransform);
            // Hai vầng sáng vàng đồng tâm sau bảng (nền gần đen phẳng cũ làm màn kết thúc trông như đã tắt máy).
            foreach (var halo in new[] { new Vector2(1500, 900), new Vector2(1060, 640) })
            {
                var glow = Ui.Ellipse("Halo", _result, ResultHalo);
                glow.raycastTarget = false; glow.rectTransform.Place(.5f, .5f, Vector2.zero, halo);
            }
            var panel = PixelUi.FramedPanel("ResultPanel", _result).rectTransform; panel.anchorMin = new Vector2(.18f,.06f); panel.anchorMax = new Vector2(.82f,.94f); panel.offsetMin = panel.offsetMax = Vector2.zero;
            // Ruy-băng sau tiêu đề: vàng khi hạng 1, xanh đá khi không (ShowResult tô màu).
            _resultRibbon = PixelUi.SkinPanel(Ui.Image("Ribbon", panel, Color.white), TftArt.Ui("ui_banner"), Color.clear);
            _resultRibbon.raycastTarget = false;
            _resultRibbon.rectTransform.anchorMin = new Vector2(0, .855f); _resultRibbon.rectTransform.anchorMax = new Vector2(1, .995f);
            _resultRibbon.rectTransform.offsetMin = new Vector2(-6, 0); _resultRibbon.rectTransform.offsetMax = new Vector2(6, 0);
            if (_resultRibbon.sprite == null) _resultRibbon.color = Color.clear;
            // Giữ 38: không vai trò nào khớp (ScreenTitle 48 / BlockTitle 28); đổi sẽ lệch ảnh nghiệm thu đã duyệt – chưa thử 48.
            _resultTitle = Ui.Text("Title", panel, "", 38, PixelUi.GoldBright); _resultTitle.rectTransform.anchorMin = new Vector2(.05f,.87f); _resultTitle.rectTransform.anchorMax = new Vector2(.95f,.98f); _resultTitle.rectTransform.offsetMin = _resultTitle.rectTransform.offsetMax = Vector2.zero; Ui.Emphasize(_resultTitle);PixelUi.PixelShadow(_resultTitle);
            // Bục hạng 1–3 dựng bằng avatar + bệ, không dùng emoji huy chương: font Baloo 2 không có glyph
            // 🥇🥈🥉 nên bản cũ chỉ ra một khoảng trống giữa tiêu đề và bảng xếp hạng.
            var podium = Ui.Rect("Podium", panel); podium.anchorMin = new Vector2(.12f,.62f); podium.anchorMax = new Vector2(.88f,.86f); podium.offsetMin = podium.offsetMax = Vector2.zero;
            var list = Ui.Rect("Standings", panel); list.anchorMin = new Vector2(.06f,.15f); list.anchorMax = new Vector2(.94f,.60f); list.offsetMin = list.offsetMax = Vector2.zero; var v = list.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing=5; v.childControlHeight=true; v.childForceExpandHeight=true;
            _replayButton = Ui.Button("Replay", panel, "", Ui.Accent, () => _replay?.Invoke()); _replayButton.GetComponent<RectTransform>().anchorMin = new Vector2(.12f,.04f); _replayButton.GetComponent<RectTransform>().anchorMax = new Vector2(.48f,.13f); _replayButton.GetComponent<RectTransform>().offsetMin = _replayButton.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            PixelUi.StyleButton(_replayButton,true);
            _menuButton = Ui.Button("Menu", panel, "", Ui.Secondary, () => _menu?.Invoke()); _menuButton.GetComponent<RectTransform>().anchorMin = new Vector2(.52f,.04f); _menuButton.GetComponent<RectTransform>().anchorMax = new Vector2(.88f,.13f); _menuButton.GetComponent<RectTransform>().offsetMin = _menuButton.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
