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
        private const float FrontX = 130f;

        public event Action Finished;

        private UnitDatabase _db;
        private AbilityRegistry _abilities;
        private UiSkin _skin;
        private RectTransform _field;
        private Text _banner;
        private Button _speedButton;
        private float _speed = 1f;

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

            var bg = Ui.Image("Background", root, skin != null && skin.battleBackground != null ? Color.white : new Color(0.45f, 0.7f, 0.9f),
                skin != null ? skin.battleBackground : null);
            bg.rectTransform.Stretch();
            bg.preserveAspect = false;

            var ground = Ui.Image("Ground", root, new Color(0.35f, 0.6f, 0.3f));
            ground.rectTransform.anchorMin = Vector2.zero;
            ground.rectTransform.anchorMax = new Vector2(1, 0.42f);
            ground.rectTransform.offsetMin = ground.rectTransform.offsetMax = Vector2.zero;
            ground.gameObject.SetActive(skin == null || skin.battleBackground == null);

            var you = Ui.Text("You", root, "BẠN", 40, Color.white);
            you.rectTransform.Place(0.5f, 0.5f, new Vector2(-500, 230), new Vector2(400, 60));
            you.fontStyle = FontStyle.Bold;
            Ui.Outline(you);
            var enemy = Ui.Text("Enemy", root, "ĐỐI THỦ", 40, Color.white);
            enemy.rectTransform.Place(0.5f, 0.5f, new Vector2(500, 230), new Vector2(400, 60));
            enemy.fontStyle = FontStyle.Bold;
            Ui.Outline(enemy);

            v._field = Ui.Rect("Field", root).Stretch();

            v._banner = Ui.Text("Banner", root, "", 110, Color.white);
            v._banner.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 330), new Vector2(1400, 160));
            v._banner.fontStyle = FontStyle.Bold;
            Ui.Outline(v._banner);

            v._speedButton = Ui.Button("Speed", root, "x1", new Color(0.3f, 0.3f, 0.4f), v.ToggleSpeed, skin != null ? skin.button : null);
            ((RectTransform)v._speedButton.transform).Place(1f, 1f, new Vector2(-30, -120), new Vector2(200, 80));
            return v;
        }

        public void ToggleSpeed()
        {
            _speed = _speed > 1f ? 1f : 2f;
            _speedButton.SetLabel("x" + _speed);
        }

        public void Hide()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        public void Play(BattleResult result, RoundOutcome outcome)
        {
            gameObject.SetActive(true);
            StopAllCoroutines();
            Clear();
            _banner.text = "";

            foreach (var s in result.StartA) Spawn(s, _aliveA);
            foreach (var s in result.StartB) Spawn(s, _aliveB);
            LayoutInstant();
            StartCoroutine(Run(result, outcome));
        }

        private void Clear()
        {
            foreach (var v in _views.Values) if (v != null) Destroy(v.gameObject);
            _views.Clear();
            _aliveA.Clear();
            _aliveB.Clear();
            for (int i = _field.childCount - 1; i >= 0; i--) Destroy(_field.GetChild(i).gameObject);
        }

        private void Spawn(BattleUnitSnapshot s, List<UnitView> list)
        {
            var v = UnitView.Create(_field, _skin);
            v.BattleId = s.Id;
            v.Set(s.Def, s.Attack, s.Health, _db.Find(s.Def.Id));
            v.SetLevel(s.Level, -1);
            v.Face(s.Side == BattleSide.A);
            _views[s.Id] = v;
            list.Add(v);
        }

        private static Vector2 SlotPos(bool sideA, int index) =>
            new Vector2(sideA ? -(FrontX + index * Spacing) : FrontX + index * Spacing, 0);

        private void LayoutInstant()
        {
            for (int i = 0; i < _aliveA.Count; i++) _aliveA[i].Rect.Place(0.5f, 0.5f, SlotPos(true, i), new Vector2(UnitView.Size, UnitView.Size));
            for (int i = 0; i < _aliveB.Count; i++) _aliveB[i].Rect.Place(0.5f, 0.5f, SlotPos(false, i), new Vector2(UnitView.Size, UnitView.Size));
        }

        private IEnumerator Relayout()
        {
            float d = 0.25f / _speed;
            for (int i = 0; i < _aliveA.Count; i++) StartCoroutine(Tween.Move(_aliveA[i].Rect, SlotPos(true, i), d));
            for (int i = 0; i < _aliveB.Count; i++) StartCoroutine(Tween.Move(_aliveB[i].Rect, SlotPos(false, i), d));
            yield return Wait(0.27f);
        }

        private WaitForSeconds Wait(float seconds) => new WaitForSeconds(seconds / _speed);

        private UnitView Get(int id) => _views.TryGetValue(id, out var v) ? v : null;

        private IEnumerator Run(BattleResult result, RoundOutcome outcome)
        {
            yield return Wait(0.5f);
            bool needRelayout = false;

            foreach (var e in result.Events)
            {
                switch (e.Type)
                {
                    case BattleEventType.AbilityTrigger:
                    {
                        var v = Get(e.SourceId);
                        var ability = _abilities.Get(e.AbilityId);
                        if (v != null)
                        {
                            v.Flash(Ui.Highlight);
                            FloatingText.Spawn(_field, v.Rect.anchoredPosition + new Vector2(0, 150),
                                (ability != null ? ability.Description : e.AbilityId), Ui.Highlight, 26, 1.4f / _speed);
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
                        var a = Get(e.SourceId);
                        var b = Get(e.TargetId);
                        if (a != null) StartCoroutine(Lunge(a.Rect, 1));
                        if (b != null) StartCoroutine(Lunge(b.Rect, -1));
                        yield return Wait(0.18f);
                        break;
                    }
                    case BattleEventType.Damage:
                    {
                        var v = Get(e.TargetId);
                        if (v != null)
                        {
                            v.SetStats(e.Attack, e.Health);
                            v.Flash(Ui.Bad);
                            FloatingText.Spawn(_field, v.Rect.anchoredPosition + new Vector2(0, 90), "-" + e.Amount, Ui.Bad, 48, 0.8f / _speed);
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
                            FloatingText.Spawn(_field, v.Rect.anchoredPosition + new Vector2(0, 90),
                                "+" + e.AttackDelta + "/+" + e.HealthDelta, Ui.Good, 40, 0.9f / _speed);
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
                            _views.Remove(e.TargetId);
                            StartCoroutine(DieRoutine(v));
                        }
                        needRelayout = true;
                        yield return Wait(0.25f);
                        break;
                    }
                    case BattleEventType.BattleEnd:
                    {
                        if (needRelayout) yield return Relayout();
                        ShowBanner(outcome);
                        yield return Wait(1.6f);
                        break;
                    }
                }
            }

            Finished?.Invoke();
        }

        private void ShowBanner(RoundOutcome outcome)
        {
            switch (outcome)
            {
                case RoundOutcome.Win:
                    _banner.text = "THẮNG!";
                    _banner.color = Ui.Good;
                    break;
                case RoundOutcome.Loss:
                    _banner.text = "THUA  (-" + GameRules.LossDamage + " máu)";
                    _banner.color = Ui.Bad;
                    break;
                default:
                    _banner.text = "HÒA";
                    _banner.color = Color.white;
                    break;
            }
        }

        private IEnumerator Lunge(RectTransform rt, int dir)
        {
            Vector2 home = rt.anchoredPosition;
            yield return Tween.Move(rt, home + new Vector2(60 * dir, 0), 0.08f / _speed);
            yield return Tween.Move(rt, home, 0.1f / _speed);
        }

        private IEnumerator DieRoutine(UnitView v)
        {
            var cg = v.gameObject.AddComponent<CanvasGroup>();
            StartCoroutine(Tween.Fade(cg, 0f, 0.25f / _speed));
            yield return Tween.Scale(v.transform, 0.3f, 0.25f / _speed);
            if (v != null) Destroy(v.gameObject);
        }
    }
}
