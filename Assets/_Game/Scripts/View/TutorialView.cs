using System;
using System.Collections.Generic;
using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>
    /// Hướng dẫn tương tác ở ván chơi với máy đầu tiên: làm tối màn, khoanh vùng cần bấm và giải thích từng bước.
    /// Bước cần thao tác tự qua khi người chơi làm xong; chỉ đọc PlayerState, không tự đổi luật hay trạng thái ván.
    /// </summary>
    public sealed class TutorialView : MonoBehaviour
    {
        public const string DonePreference = "Game.TutorialDone";
        private static readonly Color Dim = new Color(0.02f, 0.06f, 0.07f, 0.58f);
        private const float HolePadding = 10f;
        private const float FrameThickness = 5f;
        private const float TopBarReserve = 164f;

        private enum Phase { Prep, Battle }

        private sealed class Step
        {
            public int Round;
            public Phase Phase;
            public Func<string> Text;
            public Func<IEnumerable<RectTransform>> Targets;
            /// <summary>null = chỉ qua bằng nút Tiếp.</summary>
            public Func<bool> Done;
            /// <summary>Hiện nút Tiếp kể cả khi có điều kiện tự qua.</summary>
            public bool AllowNext;
            /// <summary>Người chơi bỏ thao tác dở (vd bỏ chọn quân) → lùi một bước.</summary>
            public Func<bool> Back;
            public string NextLabel = "tut_next";
        }

        private OnlineGameController _game;
        private RectTransform _overlay;
        /// <summary>Phần hiển thị; gốc luôn bật để Update tiếp tục theo dõi khi tạm ẩn.</summary>
        private GameObject _visual;
        private readonly RectTransform[] _dim = new RectTransform[4];
        private readonly Image[] _frame = new Image[4];
        private RectTransform _bubble;
        private Text _text;
        private Text _counter;
        private Button _next;
        private readonly List<Step> _steps = new List<Step>();
        private int _index = -1;
        private int _foodAtStart = -1;

        /// <summary>Đang hướng dẫn (giữ đồng hồ pha chuẩn bị của ván với máy).</summary>
        public bool Running => _index >= 0 && _index < _steps.Count;

        public static bool Completed
        {
            get => PlayerPrefs.GetInt(DonePreference, 0) == 1;
            set { PlayerPrefs.SetInt(DonePreference, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static TutorialView Create(RectTransform parent, OnlineGameController game, UiSkin skin)
        {
            var overlay = Ui.Rect("Tutorial", parent).Stretch();
            FullBleed.Apply(overlay);
            var v = overlay.gameObject.AddComponent<TutorialView>();
            v._game = game;
            v._overlay = overlay;
            var visual = Ui.Rect("Visual", overlay).Stretch();
            v._visual = visual.gameObject;
            for (int i = 0; i < 4; i++)
            {
                var dim = Ui.Image("Dim" + i, visual, Dim);
                dim.raycastTarget = false;
                v._dim[i] = dim.rectTransform;
            }
            for (int i = 0; i < 4; i++)
            {
                v._frame[i] = Ui.Image("Frame" + i, visual, Ui.Highlight);
                v._frame[i].raycastTarget = false;
            }

            var bubble = Ui.ParchmentPanel("TutorialBubble", visual);
            Ui.Elevate(bubble, 8f);
            Ui.Focus(bubble, true);
            v._bubble = bubble.rectTransform;
            v._bubble.anchorMin = v._bubble.anchorMax = v._bubble.pivot = new Vector2(0.5f, 0.5f);
            v._counter = Ui.Text("Counter", bubble.transform, "", 18, Ui.Accent, TextAnchor.MiddleLeft);
            v._counter.rectTransform.anchorMin = new Vector2(0, 1);
            v._counter.rectTransform.anchorMax = Vector2.one;
            v._counter.rectTransform.pivot = new Vector2(0.5f, 1);
            v._counter.rectTransform.offsetMin = new Vector2(26, -44);
            v._counter.rectTransform.offsetMax = new Vector2(-26, -12);
            Ui.Emphasize(v._counter);
            v._text = Ui.Text("Message", bubble.transform, "", 26, Ui.Dark, TextAnchor.UpperLeft);
            v._text.rectTransform.anchorMin = Vector2.zero;
            v._text.rectTransform.anchorMax = Vector2.one;
            v._text.rectTransform.offsetMin = new Vector2(26, 88);
            v._text.rectTransform.offsetMax = new Vector2(-26, -48);
            v._text.resizeTextForBestFit = true;
            v._text.verticalOverflow = VerticalWrapMode.Truncate; // Best Fit chỉ co chữ khi bị cắt
            v._text.resizeTextMinSize = 18;
            v._text.resizeTextMaxSize = 26;

            var btnSprite = skin != null ? skin.button : null;
            var skip = Ui.Button("TutorialSkip", bubble.transform, "", Ui.Secondary, v.Skip, btnSprite);
            Ui.Localize(skip, () => Localization.Get("tut_skip"));
            ((RectTransform)skip.transform).Place(0, 0, new Vector2(20, 18), new Vector2(200, 60));
            v._next = Ui.Button("TutorialNext", bubble.transform, "", Ui.Accent, v.Next, btnSprite);
            ((RectTransform)v._next.transform).Place(1, 0, new Vector2(-20, 18), new Vector2(230, 60));

            v.BuildSteps();
            v._visual.SetActive(false);
            return v;
        }

        /// <summary>Bắt đầu nếu người chơi chưa xem hết hướng dẫn.</summary>
        public void Begin()
        {
            if (Completed) { Stop(); return; }
            _index = 0;
            _foodAtStart = -1;
            Refresh();
        }

        public void Stop()
        {
            _index = -1;
            _visual.SetActive(false);
        }

        private void Skip() => Finish();

        private void Finish()
        {
            Completed = true;
            Stop();
        }

        private void Next() => Advance();

        private void Advance()
        {
            _index++;
            _foodAtStart = -1;
            if (_index >= _steps.Count) { Finish(); return; }
            Refresh();
        }

        private PlayerState State => _game.Prep != null ? _game.Prep.State : null;

        private void BuildSteps()
        {
            _steps.Clear();
            Add(1, Phase.Prep, () => Localization.Format("tut_welcome", GameRules.StartHp, GameRules.WinsToVictory), () => Stats(1, 2));
            Add(1, Phase.Prep, () => Localization.Format("tut_gold", GameRules.GoldPerRound, GameRules.UnitCost), () => Stats(0));
            _steps.Add(new Step
            {
                Round = 1, Phase = Phase.Prep, Text = () => Localization.Get("tut_pick"), Targets = () => Slots("Shop", GameRules.ShopSize),
                Done = () => _game.Prep.SelectedShop >= 0 || BoardCount() > 0,
            });
            _steps.Add(new Step
            {
                Round = 1, Phase = Phase.Prep, Text = () => Localization.Get("tut_place"), Targets = () => Slots("Board", GameRules.BoardSize),
                Done = () => BoardCount() > 0, Back = () => _game.Prep.SelectedShop < 0 && BoardCount() == 0,
            });
            Add(1, Phase.Prep, () => Localization.Get("tut_stats"), () => Occupied());
            _steps.Add(new Step
            {
                Round = 1, Phase = Phase.Prep, Text = () => Localization.Get("tut_more"),
                Targets = () => Concat(Slots("Shop", GameRules.ShopSize), Slots("Board", GameRules.BoardSize)),
                Done = () => State != null && State.Gold < GameRules.UnitCost, AllowNext = true,
            });
            _steps.Add(new Step
            {
                Round = 1, Phase = Phase.Prep, Text = () => Localization.Get("tut_ready"), Targets = () => Find(_game.Prep, "ActionBar/Ready"),
                Done = () => false,
            });
            _steps.Add(new Step
            {
                Round = 1, Phase = Phase.Battle, Text = () => Localization.Get("tut_battle"), Targets = () => null,
                NextLabel = "got_it",
            });
            _steps.Add(new Step
            {
                Round = 2, Phase = Phase.Prep, Text = () => Localization.Format("tut_food", GameRules.FoodCost),
                Targets = () => Concat(Slots("Food", GameRules.FoodShopSize), Slots("Board", GameRules.BoardSize)),
                Done = FoodUsed, AllowNext = true,
            });
            Add(2, Phase.Prep, () => Localization.Format("tut_manage", GameRules.SellValue, GameRules.RerollCost), () => Find(_game.Prep, "ActionBar"));
            _steps.Add(new Step
            {
                Round = 2, Phase = Phase.Prep, Text = () => Localization.Get("tut_done"), Targets = () => Find(_game.Prep, "UnitDetails"),
                NextLabel = "tut_finish",
            });
        }

        private void Add(int round, Phase phase, Func<string> text, Func<IEnumerable<RectTransform>> targets)
            => _steps.Add(new Step { Round = round, Phase = phase, Text = text, Targets = targets });

        private int BoardCount()
        {
            var s = State;
            if (s == null) return 0;
            int n = 0;
            foreach (var u in s.Board) if (u != null) n++;
            return n;
        }

        private bool FoodUsed()
        {
            var s = State;
            if (s == null) return false;
            int n = 0;
            foreach (var f in s.FoodShop) if (f != null) n++;
            if (_foodAtStart < 0) _foodAtStart = n;
            return n < _foodAtStart;
        }

        private IEnumerable<RectTransform> Stats(params int[] slots)
        {
            var hud = _game.Hud != null ? _game.Hud.transform : null;
            if (hud == null) yield break;
            foreach (int i in slots)
            {
                var stat = hud.Find("Stat" + i);
                if (stat != null) yield return (RectTransform)stat;
            }
        }

        private IEnumerable<RectTransform> Slots(string prefix, int count)
        {
            if (_game.Prep == null) yield break;
            for (int i = 0; i < count; i++)
            {
                var slot = _game.Prep.transform.Find(prefix + i);
                if (slot != null && slot.gameObject.activeInHierarchy) yield return (RectTransform)slot;
            }
        }

        private IEnumerable<RectTransform> Occupied()
        {
            var s = State;
            if (s == null || _game.Prep == null) yield break;
            for (int i = 0; i < s.Board.Length; i++)
                if (s.Board[i] != null)
                {
                    var slot = _game.Prep.transform.Find("Board" + i);
                    if (slot != null) yield return (RectTransform)slot;
                }
        }

        private static IEnumerable<RectTransform> Find(Component root, string path)
        {
            var t = root != null ? root.transform.Find(path) : null;
            if (t != null && t.gameObject.activeInHierarchy) yield return (RectTransform)t;
        }

        private static IEnumerable<RectTransform> Concat(IEnumerable<RectTransform> a, IEnumerable<RectTransform> b)
        {
            foreach (var x in a) yield return x;
            foreach (var x in b) yield return x;
        }

        /// <summary>Màn hiện tại theo thứ tự ván: (vòng, chuẩn bị/trận). -1 = đang chờ, không hiện gì.</summary>
        private int Context(out int round)
        {
            round = State != null ? State.Round : 0;
            if (_game.Battle != null && _game.Battle.gameObject.activeSelf) return round * 2 + 1;
            if (_game.Prep != null && _game.Prep.gameObject.activeSelf) return round * 2;
            return -1;
        }

        private void Update()
        {
            if (!Running) return;
            if (_game.Prep == null) { Stop(); return; }
            int context = Context(out _);
            // Người chơi đi nhanh hơn hướng dẫn (bấm Sẵn sàng sớm…) → bỏ qua các bước của màn đã qua.
            int before = _index;
            while (Running && context >= 0 && Key(_steps[_index]) < context) { _index++; _foodAtStart = -1; }
            if (!Running) { Finish(); return; }
            if (_index != before) Refresh();
            var step = _steps[_index];
            if (context != Key(step)) { SetVisible(false); return; }
            SetVisible(true);
            if (step.Done != null && step.Done()) { Advance(); return; }
            if (step.Back != null && step.Back() && _index > 0) { _index--; Refresh(); return; }
        }

        private void LateUpdate()
        {
            if (!Running || !_visual.activeSelf) return;
            Layout(_steps[_index]);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            foreach (var f in _frame) f.color = new Color(Ui.Highlight.r, Ui.Highlight.g, Ui.Highlight.b, pulse);
        }

        private static int Key(Step step) => step.Round * 2 + (step.Phase == Phase.Battle ? 1 : 0);

        private void SetVisible(bool visible)
        {
            if (_visual.activeSelf != visible) _visual.SetActive(visible);
            if (visible) transform.SetAsLastSibling();
        }

        private void Refresh()
        {
            if (!Running) return;
            var step = _steps[_index];
            _text.text = step.Text();
            _counter.text = Localization.Format("tut_step", _index + 1, _steps.Count);
            bool showNext = step.Done == null || step.AllowNext;
            _next.gameObject.SetActive(showNext);
            if (showNext) _next.SetLabel(Localization.Get(step.NextLabel));
            Layout(step);
        }

        private void OnEnable() => Localization.Changed += Refresh;
        private void OnDisable() => Localization.Changed -= Refresh;

        /// <summary>Đặt lỗ sáng quanh vùng mục tiêu và bóng thoại ở phía còn nhiều chỗ trống.</summary>
        private void Layout(Step step)
        {
            var area = _overlay.rect;
            bool any = false;
            var min = Vector2.zero;
            var max = Vector2.zero;
            var corners = new Vector3[4];
            var targets = step.Targets?.Invoke();
            if (targets != null)
                foreach (var target in targets)
                {
                    if (target == null) continue;
                    target.GetWorldCorners(corners);
                    foreach (var c in corners)
                    {
                        Vector2 p = _overlay.InverseTransformPoint(c);
                        if (!any) { min = max = p; any = true; }
                        else { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                    }
                }

            Rect hole;
            if (any)
            {
                min -= Vector2.one * HolePadding;
                max += Vector2.one * HolePadding;
                hole = Rect.MinMaxRect(Mathf.Max(min.x, area.xMin), Mathf.Max(min.y, area.yMin), Mathf.Min(max.x, area.xMax), Mathf.Min(max.y, area.yMax));
            }
            else hole = new Rect(area.center, Vector2.zero);

            if (any)
            {
                SetRect(_dim[0], Rect.MinMaxRect(area.xMin, hole.yMax, area.xMax, area.yMax));
                SetRect(_dim[1], Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, hole.yMin));
                SetRect(_dim[2], Rect.MinMaxRect(area.xMin, hole.yMin, hole.xMin, hole.yMax));
                SetRect(_dim[3], Rect.MinMaxRect(hole.xMax, hole.yMin, area.xMax, hole.yMax));
            }
            else
            {
                SetRect(_dim[0], area);
                for (int i = 1; i < 4; i++) SetRect(_dim[i], new Rect(area.center, Vector2.zero));
            }
            float t = FrameThickness;
            for (int i = 0; i < 4; i++) _frame[i].gameObject.SetActive(any);
            if (any)
            {
                SetRect(_frame[0].rectTransform, Rect.MinMaxRect(hole.xMin - t, hole.yMax, hole.xMax + t, hole.yMax + t));
                SetRect(_frame[1].rectTransform, Rect.MinMaxRect(hole.xMin - t, hole.yMin - t, hole.xMax + t, hole.yMin));
                SetRect(_frame[2].rectTransform, Rect.MinMaxRect(hole.xMin - t, hole.yMin, hole.xMin, hole.yMax));
                SetRect(_frame[3].rectTransform, Rect.MinMaxRect(hole.xMax, hole.yMin, hole.xMax + t, hole.yMax));
            }

            // Bóng thoại: phía trên hoặc dưới vùng sáng (bên nào rộng hơn), luôn trong vùng an toàn (tai thỏ);
            // không có mục tiêu thì ở khoảng 1/4 trên màn.
            var safe = SafeRect(area);
            float width = Mathf.Min(760, safe.width - 32);
            float height = 236;
            Vector2 center;
            if (!any) center = new Vector2(safe.center.x, safe.yMax - safe.height * 0.28f);
            else
            {
                float above = safe.yMax - hole.yMax;
                float below = hole.yMin - safe.yMin;
                float y = above >= below ? hole.yMax + 36 + height / 2 : hole.yMin - 36 - height / 2;
                center = new Vector2(hole.center.x, y);
            }
            center.x = Mathf.Clamp(center.x, safe.xMin + 16 + width / 2, safe.xMax - 16 - width / 2);
            // Không đè hàng trên cùng (HUD, nút Cài đặt/ngôn ngữ nằm trên lớp hướng dẫn).
            center.y = Mathf.Clamp(center.y, safe.yMin + 16 + height / 2, safe.yMax - TopBarReserve - height / 2);
            _bubble.sizeDelta = new Vector2(width, height);
            _bubble.anchoredPosition = center - area.center;
            _bubble.SetAsLastSibling();
        }

        /// <summary>Vùng của cha (nằm trong SafeArea) đổi sang toạ độ overlay.</summary>
        private Rect SafeRect(Rect fallback)
        {
            var parent = _overlay.parent as RectTransform;
            if (parent == null) return fallback;
            var corners = new Vector3[4];
            parent.GetWorldCorners(corners);
            Vector2 min = _overlay.InverseTransformPoint(corners[0]), max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 p = _overlay.InverseTransformPoint(corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void SetRect(RectTransform rt, Rect r)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Mathf.Max(0, r.width), Mathf.Max(0, r.height));
            rt.anchoredPosition = r.center - _overlay.rect.center;
            // Các phần tử nằm trong Visual (giãn kín overlay) nên tâm cha trùng tâm overlay.
        }
    }
}
