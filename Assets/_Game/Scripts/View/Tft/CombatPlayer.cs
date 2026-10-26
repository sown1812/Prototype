using System.Collections;
using System.Collections.Generic;
using Game.Data;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>Replays CombatResult events without reproducing any combat rules.</summary>
    public sealed class CombatPlayer : MonoBehaviour
    {
        [SerializeField] private TftDatabase database;
        [SerializeField] private HexLayout layout;
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private Sprite boltSprite;
        [SerializeField] private Sprite fireballSprite;
        [SerializeField] private Sprite slashSprite;
        [SerializeField] private Sprite healSprite;

        private readonly Dictionary<int, CombatUnitView> _units = new Dictionary<int, CombatUnitView>();
        private readonly Dictionary<int, UnitArt> _art = new Dictionary<int, UnitArt>();
        private readonly HashSet<GameObject> _effects = new HashSet<GameObject>();
        private Coroutine _replay;
        private CombatResult _result;
        private bool _selfIsA = true;
        private int _damageToLoser;
        private int _cursor;
        private float _clockMs;
        private bool _showResult;
        private AiDecisionOverlay _aiOverlay;
        private static Sprite _whiteSprite;

        private struct UnitArt { public Sprite Idle; public Sprite Attack; public bool Enemy; public Color TraitColor; public int ManaMax; }

        public static float PlaybackSpeed { get; private set; } = 1f;
        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite != null) return _whiteSprite;
                var texture = new Texture2D(1, 1) { name = "TFT White Pixel", filterMode = FilterMode.Point };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                _whiteSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                return _whiteSprite;
            }
        }

        private void Awake()
        {
            if (layout == null) layout = GetComponent<HexLayout>();
            _aiOverlay = GetComponent<AiDecisionOverlay>();
            if (_aiOverlay == null) _aiOverlay = gameObject.AddComponent<AiDecisionOverlay>();
        }

        public void Play(CombatResult result, CombatSetup setupA, CombatSetup setupB, bool selfIsA = true, int damageToLoser = 0)
        {
            Stop();
            if (result == null) return;
            _result = result;
            _selfIsA = selfIsA;
            _damageToLoser = damageToLoser;
            IndexSetup(setupA, !selfIsA);
            IndexSetup(setupB, selfIsA);
            _replay = StartCoroutine(Replay());
        }

        public void Stop()
        {
            StopAllCoroutines();
            _replay = null;
            foreach (var unit in _units.Values) if (unit != null) Destroy(unit.gameObject);
            foreach (var effect in _effects) if (effect != null) Destroy(effect);
            _units.Clear();
            _effects.Clear();
            _art.Clear();
            if (_aiOverlay != null) _aiOverlay.Clear();
            _result = null;
            _cursor = 0;
            _clockMs = 0f;
            _showResult = false;
        }

        public void SetSpeed(float speed) => PlaybackSpeed = speed >= 2f ? 2f : 1f;

        public void Skip()
        {
            if (_result == null) return;
            StopAllCoroutines();
            foreach (var unit in _units.Values) if (unit != null) unit.CancelAnimations();
            foreach (var effect in _effects) if (effect != null) Destroy(effect);
            _effects.Clear();
            while (_cursor < _result.Events.Count) Apply(_result.Events[_cursor++], true);
            _showResult = true;
            _replay = null;
        }

        private void IndexSetup(CombatSetup setup, bool enemy)
        {
            if (setup == null) return;
            foreach (var entry in setup.Entries)
            {
                string id = entry.Champion != null ? entry.Champion.Def.Id : entry.Creep?.Id;
                Sprite idle = entry.Champion != null ? database?.ChampionSprite(id) : database?.CreepSprite(id);
                if (idle == null) idle = entry.Champion != null ? TftPlaceholderArt.Champion(entry.Champion.Def) : TftPlaceholderArt.Creep(entry.Creep);
                Sprite attack = entry.Champion != null ? database?.AttackSprite(id) : database?.CreepAttackSprite(id);
                _art[entry.Uid] = new UnitArt
                {
                    Enemy = enemy,
                    Idle = idle,
                    Attack = attack != null ? attack : idle,
                    TraitColor = TraitColor(entry.Champion?.Def.TraitIds),
                    ManaMax = entry.Champion != null ? entry.Champion.Def.ManaMax : 1
                };
            }
        }

        private static Color TraitColor(IReadOnlyList<string> traits)
        {
            string id = traits != null && traits.Count > 0 ? traits[0] : "creep";
            uint hash = 2166136261;
            for (int i = 0; i < id.Length; i++) hash = (hash ^ id[i]) * 16777619;
            return Color.HSVToRGB((hash % 360) / 360f, 0.68f, 1f);
        }

        private IEnumerator Replay()
        {
            PlaybackSpeed = 1f;
            while (_cursor < _result.Events.Count)
            {
                _clockMs += Time.unscaledDeltaTime * 1000f * PlaybackSpeed;
                while (_cursor < _result.Events.Count && _result.Events[_cursor].TimeMs <= _clockMs)
                    Apply(_result.Events[_cursor++], false);
                yield return null;
            }
            _showResult = true;
            _replay = null;
        }

        private Cell DisplayCell(Cell cell) => _selfIsA ? cell : cell.ForSide(1);

        private void Apply(CombatEvent e, bool instant)
        {
            CombatUnitView source = Find(e.Source);
            CombatUnitView target = Find(e.Target);
            switch (e.Type)
            {
                case CombatEventType.Spawn:
                    Spawn(e.Source, e.To, e.Amount, e.Hp);
                    break;
                case CombatEventType.Move:
                    if (source != null)
                    {
                        Vector3 destination = layout.CellToWorld(DisplayCell(e.To));
                        if (instant) source.SnapTo(destination);
                        else StartCoroutine(source.MoveTo(destination, e.DurationMs / 1000f));
                    }
                    break;
                case CombatEventType.Attack:
                    if (!instant && source != null && target != null) StartCoroutine(source.Attack(target.transform.position));
                    break;
                case CombatEventType.Projectile:
                    if (!instant && source != null && target != null) StartCoroutine(Projectile(source, target, e));
                    break;
                case CombatEventType.Damage:
                    if (target != null)
                    {
                        target.SetHp(e.Hp);
                        if (!instant) { StartCoroutine(target.FlashDamage()); FloatNumber(target, e); }
                    }
                    break;
                case CombatEventType.Heal:
                    if (target != null) { target.SetHp(e.Hp); if (!instant) FloatText(target, "+" + e.Amount, new Color(0.25f, 1f, 0.4f), false); }
                    break;
                case CombatEventType.Shield:
                    if (target != null) target.SetShield(e.Amount);
                    break;
                case CombatEventType.Mana:
                    if (source != null) source.SetMana(e.Amount);
                    break;
                case CombatEventType.Cast:
                    if (!instant && source != null) StartCoroutine(CastFlash(source, e.AbilityId));
                    break;
                case CombatEventType.StatusOn:
                    if (!instant && target != null) StartCoroutine(target.ShowStatus(e.Status, e.DurationMs / 1000f));
                    break;
                case CombatEventType.StatusOff:
                    break;
                case CombatEventType.Death:
                    if (target != null) { if (instant) target.gameObject.SetActive(false); else StartCoroutine(target.Die()); }
                    if (_aiOverlay != null) _aiOverlay.UnitDied(e.Target);
                    break;
                case CombatEventType.End:
                    _showResult = true;
                    break;
                case CombatEventType.Decision:
                    if (_aiOverlay != null) _aiOverlay.ShowDecision(source, target, e.Amount);
                    break;
            }
        }

        private CombatUnitView Find(int uid) => _units.TryGetValue(uid, out var unit) ? unit : null;

        private void Spawn(int uid, Cell cell, int maxHp, int hp)
        {
            if (_units.ContainsKey(uid)) return;
            _art.TryGetValue(uid, out var art);
            var go = new GameObject("Combat Unit " + uid);
            go.transform.SetParent(transform, false);
            var unit = go.AddComponent<CombatUnitView>();
            unit.Initialize(uid, art.Enemy, art.Idle, art.Attack, WhiteSprite, maxHp, art.ManaMax, layout.CellToWorld(DisplayCell(cell)));
            unit.SetHp(hp);
            _units.Add(uid, unit);
        }

        private IEnumerator Projectile(CombatUnitView source, CombatUnitView target, CombatEvent e)
        {
            var go = new GameObject("Projectile " + e.Projectile);
            _effects.Add(go);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = e.Projectile == ProjectileKind.Arrow ? arrowSprite : e.Projectile == ProjectileKind.Fireball ? fireballSprite : boltSprite;
            if (renderer.sprite == null) renderer.sprite = WhiteSprite;
            renderer.sortingOrder = 40;
            renderer.color = e.Projectile == ProjectileKind.Bomb ? Color.black :
                e.Projectile == ProjectileKind.Fireball ? new Color(1f, 0.35f, 0.05f) :
                _art.TryGetValue(source.Uid, out var sourceArt) ? sourceArt.TraitColor : Color.cyan;
            go.transform.localScale = e.Projectile == ProjectileKind.Fireball ? Vector3.one * 0.25f : new Vector3(0.28f, 0.08f, 1f);
            Vector3 start = source.transform.position;
            float elapsed = 0f, duration = Mathf.Max(0.05f, e.DurationMs / 1000f);
            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime * PlaybackSpeed;
                go.transform.position = Vector3.Lerp(start, target.transform.position, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            _effects.Remove(go);
            Destroy(go);
        }

        private IEnumerator CastFlash(CombatUnitView source, string abilityId)
        {
            var ring = new GameObject("Cast " + abilityId);
            _effects.Add(ring);
            var renderer = ring.AddComponent<SpriteRenderer>();
            bool heals = abilityId == "sprite" || abilityId == "treant" || abilityId == "rune_priest" ||
                         abilityId == "high_priestess" || abilityId == "archdruid";
            renderer.sprite = heals ? healSprite : slashSprite;
            if (renderer.sprite == null) renderer.sprite = WhiteSprite;
            renderer.color = heals
                ? new Color(0.2f, 1f, 0.45f, 0.65f) : new Color(0.75f, 0.35f, 1f, 0.65f);
            renderer.sortingOrder = 15;
            ring.transform.position = source.transform.position;
            float elapsed = 0f;
            while (elapsed < 0.25f)
            {
                elapsed += Time.unscaledDeltaTime * PlaybackSpeed;
                ring.transform.localScale = Vector3.one * (0.3f + elapsed * 3f);
                renderer.color = new Color(renderer.color.r, renderer.color.g, renderer.color.b, 0.65f * (1f - elapsed / 0.25f));
                yield return null;
            }
            _effects.Remove(ring);
            Destroy(ring);
        }

        private void FloatNumber(CombatUnitView unit, CombatEvent e)
        {
            Color color = e.DamageType == DamageType.Physical ? new Color(1f, 0.55f, 0.15f) :
                e.DamageType == DamageType.Magic ? new Color(0.75f, 0.35f, 1f) : Color.white;
            FloatText(unit, e.Amount + (e.IsCrit ? "!" : ""), color, e.IsCrit);
        }

        private void FloatText(CombatUnitView unit, string value, Color color, bool large)
        {
            var go = new GameObject("Float " + value);
            _effects.Add(go);
            var text = go.AddComponent<TextMesh>();
            text.text = value;
            text.fontSize = large ? 48 : 36;
            text.characterSize = 0.045f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = color;
            text.GetComponent<MeshRenderer>().sortingOrder = 60;
            go.transform.position = unit.transform.position + Vector3.up * 0.9f;
            StartCoroutine(FloatAndDestroy(go));
        }

        private IEnumerator FloatAndDestroy(GameObject go)
        {
            float elapsed = 0f;
            while (elapsed < 0.6f)
            {
                elapsed += Time.unscaledDeltaTime * PlaybackSpeed;
                go.transform.position += Vector3.up * Time.unscaledDeltaTime * PlaybackSpeed * 0.7f;
                yield return null;
            }
            _effects.Remove(go);
            Destroy(go);
        }

        private void OnGUI()
        {
            if (_result == null) return;
            const float width = 92f;
            if (GUI.Button(new Rect(Screen.width / 2f - 150f, 18f, width, 38f), "x1")) SetSpeed(1f);
            if (GUI.Button(new Rect(Screen.width / 2f - 46f, 18f, width, 38f), "x2")) SetSpeed(2f);
            if (GUI.Button(new Rect(Screen.width / 2f + 58f, 18f, width, 38f), Localization.Get("tut_skip"))) Skip();
            string debugLabel = Localization.Get(_aiOverlay != null && _aiOverlay.Visible ? "tft.ai_on" : "tft.ai_off");
            if (GUI.Button(new Rect(Screen.width / 2f + 162f, 18f, width, 38f), debugLabel) && _aiOverlay != null)
                _aiOverlay.Toggle();
            if (!_showResult) return;
            int selfSide = _selfIsA ? 0 : 1;
            string label = Localization.Get(_result.Winner < 0 ? "tft.draw" : _result.Winner == selfSide ? "tft.win" : "tft.lose");
            if (_damageToLoser > 0) label += "  ·  -" + _damageToLoser + " HP";
            var style = new GUIStyle(GUI.skin.box) { fontSize = 38, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            GUI.Box(new Rect(Screen.width / 2f - 220f, Screen.height / 2f - 55f, 440f, 110f), label, style);
        }
    }
}
