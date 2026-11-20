using System;
using System.Collections;
using System.Linq;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>
    /// Màn tổng kết toàn ván – bước đầu của hai bước "tổng kết → bảng xếp hạng" như game gốc. Ba dạng theo hạng
    /// của người chơi: <see cref="Kind.Victory"/> (hạng 1: tia sáng quay, mưa giấy, vương miện vàng),
    /// <see cref="Kind.Podium"/> (hạng 2–4: vào top 4, tông xanh) và <see cref="Kind.Defeat"/> (hạng 5–8: bị loại,
    /// tông đỏ trầm, không hiệu ứng ăn mừng). Chỉ hiển thị kết quả đã có trong <see cref="TftMatch"/>; không tính luật.
    /// </summary>
    public sealed class TftEndScreen : MonoBehaviour
    {
        public enum Kind { Victory, Podium, Defeat }

        /// <summary>Hạng → dạng màn. Mốc top 4 dùng chung với <see cref="TftProfileStats.TopFourCutoff"/>.</summary>
        public static Kind KindFor(int placement)
            => placement == 1 ? Kind.Victory : placement >= 2 && placement <= TftProfileStats.TopFourCutoff ? Kind.Podium : Kind.Defeat;

        // Màu theo dạng (đặt tên một chỗ; màu dùng chung nằm ở PixelUi).
        private static readonly Color ScrimVictory = new Color(.05f, .04f, .10f, .95f), ScrimPodium = new Color(.03f, .06f, .13f, .95f), ScrimDefeat = new Color(.07f, .03f, .05f, .96f);
        private static readonly Color RibbonVictory = new Color(.78f, .55f, .12f), RibbonPodium = new Color(.22f, .36f, .66f), RibbonDefeat = new Color(.55f, .16f, .20f);
        private static readonly Color RaysVictory = new Color(1f, .80f, .30f, .20f), RaysPodium = new Color(.50f, .72f, 1f, .13f);
        private static readonly Color HaloVictory = new Color(1f, .78f, .30f, .20f), HaloPodium = new Color(.45f, .65f, 1f, .14f), HaloDefeat = new Color(.85f, .25f, .25f, .10f);

        private const float ContentWidth = 940f;

        private RectTransform _root, _content;
        private Image _scrim, _vignette, _rays, _halo, _emblem, _ribbon;
        private Text _title, _subtitle;
        private RectTransform _chips, _team, _emblemHolder, _ribbonHolder;
        private Button _standingsButton, _replayButton, _menuButton;
        private TftConfetti _confetti;
        private Action _standings, _replay, _menu;
        private Coroutine _intro;
        private TftMatch _match;

        public bool IsVisible => _root != null && _root.gameObject.activeSelf;
        public Kind Current { get; private set; }

        /// <summary>Tắt hoạt ảnh vào màn (ảnh chụp nghiệm thu cần khung hình đầy đủ, không phải khung giữa chừng).</summary>
        public bool Animate { get; set; } = true;

        public void Build(Transform parent, Action standings, Action replay, Action menu)
        {
            _standings = standings; _replay = replay; _menu = menu;
            _root = Ui.Rect("TftEndScreen", parent); _root.Stretch();
            // Thang sortingOrder (xem TftMenuScreen.BuildSettings): 115 – trên băng kết quả hiệp (110), dưới Cài đặt (130).
            if (parent.GetComponentInParent<Canvas>() != null)
            {
                var layer = _root.gameObject.AddComponent<Canvas>(); layer.overrideSorting = true; layer.sortingOrder = 115;
                _root.gameObject.AddComponent<GraphicRaycaster>();
            }

            _scrim = Ui.Image("Scrim", _root, ScrimVictory); _scrim.rectTransform.Stretch(); FullBleed.Apply(_scrim.rectTransform);
            _rays = Ui.Image("Rays", _root, RaysVictory, TftEffects.Rays); _rays.raycastTarget = false;
            _rays.type = Image.Type.Simple; _rays.preserveAspect = false;
            _rays.rectTransform.Place(.5f, .56f, Vector2.zero, new Vector2(2300, 2300));
            _rays.gameObject.AddComponent<TftSpin>().DegreesPerSecond = 7f;
            _halo = Ui.Ellipse("Halo", _root, HaloVictory); _halo.rectTransform.Place(.5f, .62f, Vector2.zero, new Vector2(900, 700));
            _vignette = Ui.Image("Vignette", _root, new Color(0, 0, 0, .75f), TftEffects.Vignette);
            _vignette.type = Image.Type.Simple; _vignette.preserveAspect = false; _vignette.raycastTarget = false;
            _vignette.rectTransform.Stretch(); FullBleed.Apply(_vignette.rectTransform);
            _confetti = TftConfetti.Create(_root, 70);
            FullBleed.Apply(_confetti.GetComponent<RectTransform>());

            _content = Ui.Rect("Content", _root);
            _content.Place(.5f, .5f, Vector2.zero, new Vector2(ContentWidth, 760));
            var column = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 14; column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = true; column.childControlHeight = true;
            column.childForceExpandWidth = false; column.childForceExpandHeight = false;

            _emblemHolder = Row("EmblemHolder", 232f, 232f);
            _emblem = Ui.Image("Emblem", _emblemHolder, Color.white); _emblem.raycastTarget = false;
            _emblem.preserveAspect = true; PixelSharp.Apply(_emblem); _emblem.rectTransform.Stretch();
            var emblemShadow = Ui.Ellipse("Shadow", _emblemHolder, PixelUi.Shade(.45f));
            emblemShadow.rectTransform.Place(.5f, 0f, new Vector2(0, -6), new Vector2(190, 26)); emblemShadow.transform.SetAsFirstSibling();

            _ribbonHolder = Row("RibbonHolder", ContentWidth, 120f);
            _ribbon = PixelUi.SkinPanel(Ui.Image("Ribbon", _ribbonHolder, Color.white), TftArt.Ui("ui_banner"), Color.clear);
            _ribbon.raycastTarget = false; _ribbon.rectTransform.Stretch();
            if (_ribbon.sprite == null) _ribbon.color = Color.clear;
            _title = Ui.Text("Title", _ribbonHolder, "", 58, Color.white);
            _title.rectTransform.Stretch(); _title.rectTransform.offsetMin = new Vector2(70, 8); _title.rectTransform.offsetMax = new Vector2(-70, -8);
            _title.resizeTextForBestFit = true; _title.resizeTextMinSize = PixelUi.MinFontSize; _title.resizeTextMaxSize = 58;
            Ui.Emphasize(_title); Ui.Stroke(_title);

            _subtitle = PixelUi.Label("Subtitle", _content, "", PixelUi.TextRole.BlockTitle, PixelUi.Ink);
            Size(_subtitle.gameObject, ContentWidth, 40f);

            _chips = Row("Chips", ContentWidth, 92f);
            var chipLayout = _chips.gameObject.AddComponent<HorizontalLayoutGroup>();
            chipLayout.spacing = 14; chipLayout.childAlignment = TextAnchor.MiddleCenter;
            chipLayout.childControlWidth = chipLayout.childControlHeight = true; chipLayout.childForceExpandWidth = chipLayout.childForceExpandHeight = true;

            _team = Row("Team", ContentWidth, 74f);
            var teamLayout = _team.gameObject.AddComponent<HorizontalLayoutGroup>();
            teamLayout.spacing = 6; teamLayout.childAlignment = TextAnchor.MiddleCenter;
            teamLayout.childControlWidth = teamLayout.childControlHeight = false; teamLayout.childForceExpandWidth = teamLayout.childForceExpandHeight = false;

            var buttons = Row("Buttons", ContentWidth, PixelUi.ButtonHeight + 12f);
            var buttonLayout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            buttonLayout.spacing = 16; buttonLayout.childAlignment = TextAnchor.MiddleCenter;
            buttonLayout.childControlWidth = buttonLayout.childControlHeight = true; buttonLayout.childForceExpandWidth = buttonLayout.childForceExpandHeight = true;
            _replayButton = Ui.Button("EndReplay", buttons, "", Ui.Accent, () => _replay?.Invoke());
            PixelUi.StyleButton(_replayButton, true);
            _standingsButton = Ui.Button("EndStandings", buttons, "", Ui.Secondary, () => _standings?.Invoke());
            _menuButton = Ui.Button("EndMenu", buttons, "", Ui.Secondary, () => _menu?.Invoke());

            Localization.Changed += RefreshLanguage;
            _root.gameObject.SetActive(false);
        }

        private void OnDestroy() => Localization.Changed -= RefreshLanguage;

        public void Hide()
        {
            if (_root == null) return;
            if (_intro != null) { StopCoroutine(_intro); _intro = null; }
            _root.gameObject.SetActive(false);
        }

        /// <summary>Hiện màn tổng kết cho người chơi (id 0) của <paramref name="match"/> đã kết thúc.</summary>
        public void Show(TftMatch match)
        {
            if (_root == null || match == null) return;
            _match = match;
            TftPlayer me = match.PlayerById(0);
            Current = KindFor(me.Placement);
            Apply(me);
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            if (_intro != null) StopCoroutine(_intro);
            _intro = Animate && Application.isPlaying ? StartCoroutine(Intro()) : null;
        }

        private void RefreshLanguage()
        {
            if (_match == null || !IsVisible) return;
            Apply(_match.PlayerById(0));
        }

        private void Apply(TftPlayer me)
        {
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            int place = me.Placement;
            bool victory = Current == Kind.Victory, podium = Current == Kind.Podium;

            _scrim.color = victory ? ScrimVictory : podium ? ScrimPodium : ScrimDefeat;
            _rays.gameObject.SetActive(victory || podium);
            _rays.color = victory ? RaysVictory : RaysPodium;
            _halo.color = victory ? HaloVictory : podium ? HaloPodium : HaloDefeat;
            _confetti.gameObject.SetActive(victory);

            _emblem.sprite = TftArt.Ui(victory ? "icon_crown" : podium ? "icon_trophy" : "icon_eliminated");
            _emblem.enabled = _emblem.sprite != null;
            _emblem.color = victory ? Color.white : podium ? new Color(.82f, .90f, 1f) : new Color(.78f, .70f, .72f);

            _ribbon.color = _ribbon.sprite == null ? Color.clear : victory ? RibbonVictory : podium ? RibbonPodium : RibbonDefeat;
            _title.text = victory ? L("CHIẾN THẮNG", "VICTORY")
                : podium ? TopFourTitle(place, vi)
                : L("BỊ LOẠI", "ELIMINATED");
            _title.color = Color.white;

            _subtitle.text = victory ? L("Bạn là nhà vô địch của cả 8 người chơi!", "You outlasted all 8 players – you are the champion!")
                : podium ? L("Một ván đấu xuất sắc – bạn đã vào top 4.", "A great run – you made the top 4.")
                : string.Format(L("Bạn về hạng {0}/8. Thử lại để leo hạng!", "You placed {0}/8. Try again to climb!"), place);
            _subtitle.color = victory ? PixelUi.GoldBright : podium ? PixelUi.Ink : PixelUi.MutedInk;

            BuildChips(me, vi);
            BuildTeam(me);
            _replayButton.SetLabel(L("CHƠI LẠI", "PLAY AGAIN"));
            _standingsButton.SetLabel(L("BẢNG XẾP HẠNG", "STANDINGS"));
            _menuButton.SetLabel(L("VỀ MENU", "MENU"));
        }

        private static string TopFourTitle(int place, bool vi)
            => vi ? "HẠNG " + place + " · TOP 4" : OrdinalEn(place) + " PLACE · TOP 4";

        private static string OrdinalEn(int n) => n == 2 ? "2ND" : n == 3 ? "3RD" : n + "TH";

        private void BuildChips(TftPlayer me, bool vi)
        {
            foreach (Transform child in _chips) Destroy(child.gameObject);
            Chip(L("Hạng", "Place"), "#" + me.Placement + "/" + _match.Players.Count, Current == Kind.Defeat ? PixelUi.Ink : PixelUi.GoldBright);
            Chip(L("Máu còn", "HP left"), Mathf.Max(0, me.Hp).ToString(), me.Hp > 0 ? PixelUi.Success : PixelUi.Danger);
            Chip(L("Vòng cuối", "Last round"), _match.Stage + "-" + _match.StageRound, PixelUi.Ink);
            Chip(L("Cấp độ", "Level"), me.Level.ToString(), PixelUi.Ink);
        }

        private void Chip(string caption, string value, Color valueColor)
        {
            var chip = PixelUi.PanelLite("Chip", _chips);
            var number = PixelUi.Label("Value", chip.transform, value, PixelUi.TextRole.Number, valueColor);
            number.rectTransform.anchorMin = new Vector2(0, .38f); number.rectTransform.anchorMax = Vector2.one;
            number.rectTransform.offsetMin = new Vector2(8, 0); number.rectTransform.offsetMax = new Vector2(-8, -6);
            var label = PixelUi.Label("Caption", chip.transform, caption, PixelUi.TextRole.Caption, PixelUi.MutedInk);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = new Vector2(1, .42f);
            label.rectTransform.offsetMin = new Vector2(8, 4); label.rectTransform.offsetMax = new Vector2(-8, 0);
        }

        /// <summary>Hàng icon đội hình cuối + số sao. Người bị loại không còn đội trên sân nên ẩn cả hàng.</summary>
        private void BuildTeam(TftPlayer me)
        {
            foreach (Transform child in _team) Destroy(child.gameObject);
            var units = me.Board.Values.OrderByDescending(c => c.Star).ThenByDescending(c => c.Def.Cost).Take(9).ToArray();
            _team.gameObject.SetActive(units.Length > 0);
            foreach (var champion in units)
            {
                var cell = Ui.Rect("Unit", _team); cell.sizeDelta = new Vector2(70, 70);
                var back = Ui.Image("Back", cell, new Color(PixelUi.CostColor(champion.Def.Cost).r, PixelUi.CostColor(champion.Def.Cost).g, PixelUi.CostColor(champion.Def.Cost).b, .28f));
                back.rectTransform.Stretch(); back.raycastTarget = false;
                var icon = PixelSharp.Apply(Ui.Image("Icon", cell, Color.white, TftPlaceholderArt.ChampionSprite(champion.Def.Id, TftArt.Database?.ChampionSprite(champion.Def.Id))));
                icon.preserveAspect = true; icon.raycastTarget = false;
                icon.rectTransform.Stretch(); icon.rectTransform.offsetMin = new Vector2(-8, -4); icon.rectTransform.offsetMax = new Vector2(8, 14);
                var stars = Ui.Text("Stars", cell, new string('★', champion.Star), PixelUi.MinFontSize, PixelUi.GoldBright);
                stars.rectTransform.anchorMin = Vector2.zero; stars.rectTransform.anchorMax = new Vector2(1, .34f);
                stars.rectTransform.offsetMin = stars.rectTransform.offsetMax = Vector2.zero; Ui.Stroke(stars);
            }
        }

        // Vào màn: huy hiệu nảy ra, ruy-băng bung ngang, hàng số liệu hiện lần lượt. Nút luôn bấm được (không chờ hoạt ảnh).
        private IEnumerator Intro()
        {
            var parts = new[] { (Transform)_emblemHolder, _ribbonHolder, _subtitle.rectTransform, _chips, _team };
            var delay = new[] { .10f, .38f, .62f, .74f, .90f };
            foreach (var part in parts) part.localScale = Vector3.zero;
            var group = _content.GetComponent<CanvasGroup>() ?? _content.gameObject.AddComponent<CanvasGroup>();
            float elapsed = 0f;
            while (elapsed < 1.5f)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / .2f);
                for (int i = 0; i < parts.Length; i++)
                {
                    float t = Mathf.Clamp01((elapsed - delay[i]) / (i == 0 ? .55f : .28f));
                    float s = i == 0 ? BackOut(t) : Mathf.SmoothStep(0f, 1f, t);
                    parts[i].localScale = i == 1 ? new Vector3(s, Mathf.Min(1f, s * 1.4f), 1f) : Vector3.one * s;
                }
                yield return null;
            }
            foreach (var part in parts) part.localScale = Vector3.one;
            group.alpha = 1f;
            _intro = null;
        }

        private static float BackOut(float t) { const float c = 1.9f; t -= 1f; return 1f + (c + 1f) * t * t * t + c * t * t; }

        private RectTransform Row(string name, float width, float height)
        {
            var rect = Ui.Rect(name, _content);
            Size(rect.gameObject, width, height);
            return rect;
        }

        private static void Size(GameObject go, float width, float height)
        {
            var e = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            e.preferredWidth = e.minWidth = width; e.preferredHeight = e.minHeight = height;
        }

        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
