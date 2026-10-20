using System;
using System.Collections;
using System.Collections.Generic;
using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Phát lại BattleResult từng event. Không tính toán gì – chỉ hiển thị chỉ số có trong event.</summary>
    public sealed class BattleView : MonoBehaviour
    {
        private const float Spacing = 180f;
        private const float FrontX = 140f;
        /// <summary>Quân trong trận to hơn ở chuẩn bị (sân rộng, ít chữ).</summary>
        private const float UnitScale = 1.15f;
        private const float CompactFieldScale = 0.82f;
        /// <summary>Độ cao hàng quân: đứng trên bãi cỏ nửa dưới màn, chừa trời cho băng-rôn và nhãn đội.</summary>
        private const float LineY = -112f;
        // Portrait: hai hàng chồng nhau (địch trên, mình dưới), con đứng đầu ở bên phải và thẳng cột với nhau.
        private const float PortraitSpacing = 172f;
        private const float PortraitFrontX = 344f;
        private const float PortraitRowY = 175f;
        private const float PortraitClashY = 100f;
        /// <summary>Hạ cả trận xuống giữa vùng trống dưới HUD + bảng người chơi.</summary>
        private const float PortraitCenterY = -80f;
        private static readonly Color BannerCombat = new Color(0.14f, 0.20f, 0.23f, 0.92f);
        private static readonly Color BannerWin = new Color(0.16f, 0.52f, 0.33f, 0.96f);
        private static readonly Color BannerLoss = new Color(0.70f, 0.23f, 0.21f, 0.96f);
        private static readonly Color BannerDraw = new Color(0.34f, 0.41f, 0.47f, 0.96f);

        public event Action Finished;

        private UnitDatabase _db;
        private AbilityRegistry _abilities;
        private UiSkin _skin;
        private RectTransform _field;
        private float _sceneryClock;
        private RectTransform _farScenery;
        private RectTransform _nearScenery;
        private Text _banner;
        private Image _bannerPanel;
        private Button _speedButton;
        private float _speed = 1f;
        private bool _hasOutcome;
        private RoundOutcome _outcome;
        private int _hpLoss;
        private bool _selfIsA = true;
        private string _opponentName;
        private bool _ghost;
        private string _spectatingSubject;
        private UnitView _frontA;
        private UnitView _frontB;
        private Vector2 _homeA;
        private Vector2 _homeB;
        private bool _abilityDamage;
        private bool _portrait;
        private readonly Dictionary<int, Vector2> _lastPositions = new Dictionary<int, Vector2>();

        private readonly Dictionary<int, UnitView> _views = new Dictionary<int, UnitView>();
        private readonly List<UnitView> _aliveA = new List<UnitView>();
        private readonly List<UnitView> _aliveB = new List<UnitView>();

        public static BattleView Create(RectTransform parent, UnitDatabase db, AbilityRegistry abilities, UiSkin skin)
        {
            var root = Ui.Rect("Battle", parent).Stretch();
            var v = root.gameObject.AddComponent<BattleView>();
            v._db = db;
            v._abilities = abilities;
            v._skin = skin;

            // Scenery covers the whole screen even when the battle itself sits inside the safe area.
            bool portrait = ScreenLayout.Portrait;
            bool compact = ScreenLayout.Compact && !portrait;
            v._portrait = portrait;
            var scenery = Ui.Rect("Scenery", root).Stretch();
            FullBleed.Apply(scenery);
            var bg = Ui.Background("Background", scenery, skin != null ? skin.battleBackground : null, new Color(0.45f, 0.7f, 0.9f));
            bg.rectTransform.offsetMin = new Vector2(-18, -12);
            bg.rectTransform.offsetMax = new Vector2(18, 12);
            v._farScenery = bg.rectTransform;

            // A clipped foreground layer reuses the background art with stronger motion.
            var nearMask = Ui.Rect("NearScenery", scenery).Stretch();
            nearMask.anchorMax = new Vector2(1, 0.46f);
            nearMask.gameObject.AddComponent<RectMask2D>();
            var near = Ui.Background("NearBackground", nearMask, bg.sprite, bg.color);
            near.raycastTarget = false;
            near.preserveAspect = false;
            near.rectTransform.anchorMin = Vector2.zero;
            near.rectTransform.anchorMax = new Vector2(1, 1 / 0.46f);
            near.rectTransform.offsetMin = new Vector2(-28, -16);
            near.rectTransform.offsetMax = new Vector2(28, 16);
            v._nearScenery = near.rectTransform;

            var plane = Ui.Rect("ArenaPlane", root);
            if (portrait) plane.Place(0.5f, 0.5f, new Vector2(0, PortraitCenterY - 20), new Vector2(980, 700));
            else plane.Place(0.5f, 0.5f, new Vector2(0, LineY - 70), new Vector2(1870, 250));
            if (compact) plane.localScale = new Vector3(CompactFieldScale, CompactFieldScale, 1);
            var surface = plane.gameObject.AddComponent<ArenaPlane>();
            surface.color = new Color(0.29f, 0.48f, 0.25f, 0.48f);
            surface.raycastTarget = false;

            var ground = Ui.Image("Ground", scenery, new Color(0.35f, 0.6f, 0.3f));
            ground.rectTransform.anchorMin = Vector2.zero;
            ground.rectTransform.anchorMax = new Vector2(1, 0.42f);
            ground.rectTransform.offsetMin = ground.rectTransform.offsetMax = Vector2.zero;
            ground.gameObject.SetActive(skin == null || skin.battleBackground == null);

            // Nhãn hai đội nằm trên viên nền tối phía trên hàng quân (compact: hai bên băng-rôn).
            var you = Ui.Plate("You", root, () => v._spectatingSubject == null ? Localization.Get("you") : Localization.Format("spectating", v._spectatingSubject), compact ? 24 : 26);
            if (portrait) Ui.PlateRect(you).Place(0.5f, 0.5f, new Vector2(0, PortraitCenterY - PortraitRowY - 160), Vector2.zero);
            else Ui.PlateRect(you).Place(0.5f, 0.5f, compact ? new Vector2(-590, 200) : new Vector2(-(FrontX + 2 * Spacing), LineY - 178), Vector2.zero);
            var enemy = Ui.Plate("Enemy", root, () => (v._opponentName ?? Localization.Get("enemy")) + (v._ghost ? " " + Localization.Get("ghost") : ""), compact ? 24 : 26);
            if (portrait) Ui.PlateRect(enemy).Place(0.5f, 0.5f, new Vector2(0, PortraitCenterY + PortraitRowY + 160), Vector2.zero);
            else Ui.PlateRect(enemy).Place(0.5f, 0.5f, compact ? new Vector2(590, 200) : new Vector2(FrontX + 2 * Spacing, LineY - 178), Vector2.zero);

            v._field = Ui.Rect("Field", root).Stretch();
            // Phones are narrower in canvas units: shrink the lineup (and its effects) together.
            if (compact) v._field.localScale = new Vector3(CompactFieldScale, CompactFieldScale, 1);

            var bannerPanel = Ui.Surface("BannerPanel", root, BannerCombat);
            Ui.Elevate(bannerPanel, 6f);
            if (portrait) bannerPanel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, PortraitCenterY + PortraitRowY + 250), new Vector2(640, 76));
            else bannerPanel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, compact ? 200 : 236), new Vector2(compact ? 640 : 720, 76));
            bannerPanel.raycastTarget = false;
            v._bannerPanel = bannerPanel;
            v._banner = Ui.Text("Banner", bannerPanel.transform, "", 40, Color.white);
            v._banner.rectTransform.Stretch();
            Ui.Emphasize(v._banner);

            v._speedButton = Ui.Button("Speed", root, "", Ui.Secondary, v.ToggleSpeed, skin != null ? skin.button : null);
            Ui.Localize(v._speedButton, () => Localization.Format("speed", v._speed));
            if (compact || portrait) ((RectTransform)v._speedButton.transform).Place(1f, 0f, new Vector2(-20, 20), new Vector2(220, 84));
            else ((RectTransform)v._speedButton.transform).Place(1f, 0f, new Vector2(-56, 56), new Vector2(248, 78));
            return v;
        }

        public void ToggleSpeed()
        {
            _speed = _speed > 1f ? 1f : 2f;
            _speedButton.SetLabel(Localization.Format("speed", _speed));
            foreach (var unit in _views.Values) if (unit != null) unit.AnimationSpeed = _speed;
        }

        public void Hide()
        {
            StopAllCoroutines();
            _banner.transform.parent.localScale = Vector3.one;
            gameObject.SetActive(false);
        }

        public void Play(BattleResult result, RoundOutcome outcome, int hpLoss = -1, bool selfIsA = true, string opponentName = null, bool ghost = false, string spectatingSubject = null)
        {
            Feel.BattleMusic();
            _selfIsA = selfIsA;
            _opponentName = opponentName;
            _ghost = ghost;
            _spectatingSubject = spectatingSubject;
            _hpLoss = spectatingSubject == null ? hpLoss : -1;
            _hasOutcome = false;
            gameObject.SetActive(true);
            StopAllCoroutines();
            Clear();
            _banner.text = Localization.Get("combat");
            _banner.color = Color.white;
            _bannerPanel.color = BannerCombat;

            foreach (var s in result.StartA) Spawn(s, _aliveA);
            foreach (var s in result.StartB) Spawn(s, _aliveB);
            LayoutInstant();
            var enemy = GetComponentsInChildren<Text>(true);
            foreach (var text in enemy) if (text.name == "Enemy") text.text = (_opponentName ?? Localization.Get("enemy")) + (_ghost ? " " + Localization.Get("ghost") : "");
            foreach (var text in enemy) if (text.name == "You") text.text = _spectatingSubject == null ? Localization.Get("you") : Localization.Format("spectating", _spectatingSubject);
            StartCoroutine(Run(result, outcome));
        }

        private void Clear()
        {
            foreach (var v in _views.Values) if (v != null) Destroy(v.gameObject);
            _views.Clear();
            _lastPositions.Clear();
            _frontA = _frontB = null;
            _abilityDamage = false;
            _aliveA.Clear();
            _aliveB.Clear();
            for (int i = _field.childCount - 1; i >= 0; i--) Destroy(_field.GetChild(i).gameObject);
        }

        private void Spawn(BattleUnitSnapshot s, List<UnitView> list)
        {
            var v = UnitView.Create(_field, _skin);
            v.BattleId = s.Id;
            v.AnimationSpeed = _speed;
            v.Set(s.Def, s.Attack, s.Health, _db.Find(s.Def.Id));
            v.SetBattlePresentation(true);
            v.SetLevel(s.Level, -1);
            v.Face((s.Side == BattleSide.A) == _selfIsA);
            _views[s.Id] = v;
            list.Add(v);
        }

        private Vector2 SlotPos(bool sideA, int index)
        {
            bool self = sideA == _selfIsA;
            if (_portrait) return new Vector2(PortraitFrontX - index * PortraitSpacing, PortraitCenterY + (self ? -PortraitRowY : PortraitRowY));
            return new Vector2(self ? -(FrontX + index * Spacing) : FrontX + index * Spacing, LineY + index * 12);
        }

        /// <summary>Điểm con đứng đầu lao tới khi đánh: ngang thì sát giữa, dọc thì sát hàng đối diện.</summary>
        private Vector2 ClashPos(bool self, Vector2 home) => _portrait
            ? new Vector2(home.x, PortraitCenterY + (self ? -PortraitClashY : PortraitClashY))
            : new Vector2(self ? -64 : 64, home.y);

        private void LayoutInstant()
        {
            for (int i = 0; i < _aliveA.Count; i++) _aliveA[i].SetPerspective(UnitScale * (1 - i * 0.0175f));
            for (int i = 0; i < _aliveB.Count; i++) _aliveB[i].SetPerspective(UnitScale * (1 - i * 0.0175f));
            for (int i = 0; i < _aliveA.Count; i++) _aliveA[i].Rect.Place(0.5f, 0.5f, SlotPos(true, i), new Vector2(UnitView.Size, UnitView.Size));
            for (int i = 0; i < _aliveB.Count; i++) _aliveB[i].Rect.Place(0.5f, 0.5f, SlotPos(false, i), new Vector2(UnitView.Size, UnitView.Size));
        }

        private IEnumerator Relayout()
        {
            for (int i = 0; i < _aliveA.Count; i++) _aliveA[i].SetPerspective(UnitScale * (1 - i * 0.0175f));
            for (int i = 0; i < _aliveB.Count; i++) _aliveB[i].SetPerspective(UnitScale * (1 - i * 0.0175f));
            for (int i = 0; i < _aliveA.Count; i++) StartCoroutine(Fx.Hop(_aliveA[i].Rect, SlotPos(true, i), 0.25f, 18, () => _speed));
            for (int i = 0; i < _aliveB.Count; i++) StartCoroutine(Fx.Hop(_aliveB[i].Rect, SlotPos(false, i), 0.25f, 18, () => _speed));
            yield return Wait(0.25f);
            foreach (var unit in _aliveA) unit.Squash(0.14f, 0.26f);
            foreach (var unit in _aliveB) unit.Squash(0.14f, 0.26f);
            yield return Wait(0.02f);
        }

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime * _speed) yield return null;
        }

        private IEnumerator EnterTeams()
        {
            foreach (var unit in _aliveA) unit.Rect.anchoredPosition += (_selfIsA ? Vector2.left : Vector2.right) * 1200;
            foreach (var unit in _aliveB) unit.Rect.anchoredPosition += (_selfIsA ? Vector2.right : Vector2.left) * 1200;
            for (int i = 0; i < Mathf.Max(_aliveA.Count, _aliveB.Count); i++)
            {
                if (i < _aliveA.Count)
                {
                    var unit = _aliveA[i];
                    var target = SlotPos(true, i);
                    StartCoroutine(Fx.Hop(unit.Rect, target, 0.4f, 16, () => _speed));
                }
                if (i < _aliveB.Count)
                {
                    var unit = _aliveB[i];
                    var target = SlotPos(false, i);
                    StartCoroutine(Fx.Hop(unit.Rect, target, 0.4f, 16, () => _speed));
                }
                yield return Wait(0.05f);
            }
            yield return Wait(0.4f);
            // Tiếp đất sau khi chạy vào sân.
            foreach (var unit in _aliveA) unit.Squash(0.2f, 0.32f);
            foreach (var unit in _aliveB) unit.Squash(0.2f, 0.32f);
        }

        private IEnumerator ReturnFronts()
        {
            if (_frontA == null && _frontB == null) yield break;
            if (_frontA != null) StartCoroutine(Fx.Hop(_frontA.Rect, _homeA, 0.16f, 12, () => _speed));
            if (_frontB != null) StartCoroutine(Fx.Hop(_frontB.Rect, _homeB, 0.16f, 12, () => _speed));
            yield return Wait(0.16f);
            if (_frontA != null) _frontA.SetNameVisible(true);
            if (_frontB != null) _frontB.SetNameVisible(true);
            _frontA = _frontB = null;
        }

        private UnitView Get(int id) => _views.TryGetValue(id, out var v) ? v : null;

        private IEnumerator Run(BattleResult result, RoundOutcome outcome)
        {
            yield return EnterTeams();
            bool needRelayout = false;

            foreach (var e in result.Events)
            {
                if (e.Type != BattleEventType.Damage) yield return ReturnFronts();
                switch (e.Type)
                {
                    case BattleEventType.AbilityTrigger:
                    {
                        _abilityDamage = true;
                        var v = Get(e.SourceId);
                        if (v != null || _lastPositions.ContainsKey(e.SourceId))
                        {
                            if (v != null) v.Flash(Ui.Highlight);
                            var pos = v != null ? v.Rect.anchoredPosition : _lastPositions[e.SourceId];
                            Feel.Ability(_field, pos);
                            FloatingText.SpawnLocalized(_field, pos + new Vector2(0, 150),
                                "ability", Ui.Highlight, 24, 1.2f, () => _speed);
                        }
                        yield return Wait(0.55f);
                        break;
                    }
                    case BattleEventType.Attack:
                    {
                        if (needRelayout)
                        {
                            yield return Relayout();
                            needRelayout = false;
                        }
                        _abilityDamage = false;
                        Feel.Attack();
                        _frontA = Get(e.SourceId);
                        _frontB = Get(e.TargetId);
                        if (_frontA != null) _frontA.Squash(-0.2f, 0.26f);
                        if (_frontB != null) _frontB.Squash(-0.2f, 0.26f);
                        if (_frontA != null)
                        {
                            _frontA.SetNameVisible(false);
                            _homeA = _frontA.Rect.anchoredPosition;
                            StartCoroutine(Fx.Hop(_frontA.Rect, ClashPos(_selfIsA, _homeA), 0.18f, 36, () => _speed));
                        }
                        if (_frontB != null)
                        {
                            _frontB.SetNameVisible(false);
                            _homeB = _frontB.Rect.anchoredPosition;
                            StartCoroutine(Fx.Hop(_frontB.Rect, ClashPos(!_selfIsA, _homeB), 0.18f, 36, () => _speed));
                        }
                        yield return Wait(0.18f);
                        break;
                    }
                    case BattleEventType.Damage:
                    {
                        var v = Get(e.TargetId);
                        if (v != null)
                        {
                            bool melee = !_abilityDamage && ((_frontA != null && _frontB != null) &&
                                ((e.SourceId == _frontA.BattleId && e.TargetId == _frontB.BattleId) ||
                                 (e.SourceId == _frontB.BattleId && e.TargetId == _frontA.BattleId)));
                            var source = Get(e.SourceId);
                            if (!melee && (source != null || _lastPositions.ContainsKey(e.SourceId)))
                            {
                                var from = source != null ? source.Rect.anchoredPosition : _lastPositions[e.SourceId];
                                Feel.Projectile();
                                yield return Fx.Projectile(_field, from, v.Rect.anchoredPosition, Ui.AttackColor, 0.3f, 100, () => _speed);
                            }
                            v.SetStats(e.Attack, e.Health);
                            v.Flash(Ui.Bad);
                            v.Squash(0.28f, 0.3f);
                            Feel.Hit(_field, v.Rect.anchoredPosition, e.Amount);
                            StartCoroutine(Fx.Shake(v.Rect, 10, 0.12f, () => _speed));
                            FloatingText.Spawn(_field, v.Rect.anchoredPosition + new Vector2(0, 10), "-" + e.Amount, Ui.Bad, 56, 0.8f, () => _speed);
                        }
                        yield return Wait(0.15f);
                        break;
                    }
                    case BattleEventType.Buff:
                    {
                        var v = Get(e.TargetId);
                        if (v != null)
                        {
                            v.SetStats(e.Attack, e.Health);
                            v.Flash(Ui.Good);
                            v.Squash(-0.16f, 0.3f);
                            Feel.Buff(_field, v.Rect.anchoredPosition);
                            Fx.Burst(this, _field, v.Rect.anchoredPosition, Ui.Good, 12, 260, 0.4f, () => _speed);
                            FloatingText.Spawn(_field, v.Rect.anchoredPosition + new Vector2(0, 10),
                                "+" + e.AttackDelta + "/+" + e.HealthDelta, Ui.Good, 44, 0.9f, () => _speed);
                        }
                        yield return Wait(0.35f);
                        break;
                    }
                    case BattleEventType.Die:
                    {
                        var v = Get(e.TargetId);
                        if (v != null)
                        {
                            _aliveA.Remove(v);
                            _aliveB.Remove(v);
                            _lastPositions[e.TargetId] = v.Rect.anchoredPosition;
                            Feel.Faint(_field, v.Rect.anchoredPosition);
                            _views.Remove(e.TargetId);
                            StartCoroutine(DieRoutine(v));
                        }
                        needRelayout = true;
                        yield return Wait(0.25f);
                        break;
                    }
                    case BattleEventType.Summon:
                    {
                        var list = e.Side == BattleSide.A ? _aliveA : _aliveB;
                        var unit = new BattleUnit(e.TargetId, e.Side, e.Def, e.Attack, e.Health);
                        Spawn(new BattleUnitSnapshot(unit), list);
                        var summoned = list[list.Count - 1];
                        list.RemoveAt(list.Count - 1);
                        list.Insert(e.Index, summoned);
                        summoned.Rect.Place(0.5f, 0.5f, SlotPos(e.Side == BattleSide.A, e.Index),
                            new Vector2(UnitView.Size, UnitView.Size));
                        summoned.Pop();
                        summoned.Flash(Ui.Good);
                        Feel.Summon(_field, summoned.Rect.anchoredPosition);
                        yield return Relayout();
                        needRelayout = false;
                        break;
                    }
                    case BattleEventType.BattleEnd:
                    {
                        if (needRelayout) yield return Relayout();
                        ShowBanner(outcome);
                        Feel.Result(_field.root as RectTransform,
                            outcome == RoundOutcome.Win ? "win" : outcome == RoundOutcome.Loss ? "loss" : "draw");
                        StartCoroutine(Fx.Punch(_banner.transform.parent, 1.15f, 0.35f, () => _speed));
                        yield return Wait(1.6f);
                        break;
                    }
                }
            }

            Finished?.Invoke();
        }

        private void ShowBanner(RoundOutcome outcome)
        {
            _hasOutcome = true;
            _outcome = outcome;
            switch (outcome)
            {
                case RoundOutcome.Win:
                    _banner.text = Localization.Get("win");
                    _bannerPanel.color = BannerWin;
                    break;
                case RoundOutcome.Loss:
                    _banner.text = _hpLoss >= 0 ? Localization.Format(_hpLoss == 1 ? "loss_one" : "loss", _hpLoss) : Localization.Get("loss_plain");
                    _bannerPanel.color = BannerLoss;
                    break;
                default:
                    _banner.text = Localization.Get("draw");
                    _bannerPanel.color = BannerDraw;
                    break;
            }
        }

        private void Update()
        {
            _sceneryClock += Time.deltaTime * _speed;
            float drift = Mathf.Sin(_sceneryClock * 0.25f);
            if (_farScenery != null) _farScenery.anchoredPosition = new Vector2(drift * 5, 0);
            if (_nearScenery != null) _nearScenery.anchoredPosition = new Vector2(drift * 12, Mathf.Sin(_sceneryClock * 0.18f) * 2);
        }

        private void OnEnable() => Localization.Changed += RefreshLanguage;
        private void OnDisable() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if (_banner == null) return;
            if (_hasOutcome) ShowBanner(_outcome);
            else _banner.text = Localization.Get("combat");
        }

        private IEnumerator DieRoutine(UnitView v)
        {
            var cg = v.gameObject.AddComponent<CanvasGroup>();
            var home = v.Rect.anchoredPosition;
            var rotation = v.Rect.localRotation;
            for (float t = 0; t < 0.35f; t += Time.deltaTime * _speed)
            {
                if (v == null) yield break;
                float k = t / 0.35f;
                v.Rect.anchoredPosition = home + Vector2.up * (90 * k);
                v.Rect.localRotation = rotation * Quaternion.Euler(0, 0, 35 * k);
                cg.alpha = 1 - k;
                yield return null;
            }
            if (v != null) Destroy(v.gameObject);
        }
    }
}
