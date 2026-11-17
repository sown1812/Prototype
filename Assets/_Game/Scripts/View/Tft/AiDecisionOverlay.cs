using System.Collections.Generic;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>Presentation-only view of explainable brain decisions recorded in the combat log.</summary>
    public sealed class AiDecisionOverlay : MonoBehaviour
    {
        private sealed class Marker { public CombatUnitView Source; public CombatUnitView Target; public LineRenderer Line; public SpriteRenderer Badge; public int Mode; }
        private readonly Dictionary<int, Marker> _markers = new Dictionary<int, Marker>();
        public bool Visible { get; private set; }

        private static Material _lineMaterial;

        public void SetVisible(bool visible)
        {
            Visible = visible;
            foreach (var marker in _markers.Values) SetMarkerVisible(marker, visible);
        }

        public void Toggle() => SetVisible(!Visible);

        public void ShowDecision(CombatUnitView source, CombatUnitView target, int mode)
        {
            if (source == null) return;
            Remove(source.Uid);
            if (target == null) return;

            var lineObject = new GameObject("AI Target " + source.Uid);
            lineObject.transform.SetParent(transform, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.025f;
            line.endWidth = 0.012f;
            line.numCapVertices = 2;
            line.sortingOrder = 70;
            line.useWorldSpace = true;
            if (_lineMaterial == null) _lineMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = _lineMaterial;
            line.startColor = line.endColor = source.IsEnemy ? EnemyLine : OwnLine;

            // Huy hiệu icon ở đầu trái thanh máu thay cho nhãn chữ: chữ trắng không viền đè lên quân, thanh máu và
            // nhãn của quân bên cạnh (phải so le, lật xuống chân...). Ý nghĩa icon có chú giải dưới nút AI.
            var badge = new GameObject("Mode").AddComponent<SpriteRenderer>();
            badge.transform.SetParent(lineObject.transform, false);
            badge.sprite = TftPlaceholderArt.AiMode(mode);
            badge.sortingOrder = 71;
            PixelSharp.Apply(badge);

            var marker = new Marker { Source = source, Target = target, Line = line, Badge = badge, Mode = mode };
            _markers.Add(source.Uid, marker);
            SetMarkerVisible(marker, Visible);
            Position(marker);
        }

        public void UnitDied(int uid)
        {
            var remove = new List<int>();
            foreach (var pair in _markers)
                if (pair.Key == uid || pair.Value.Target == null || pair.Value.Target.Uid == uid) remove.Add(pair.Key);
            foreach (int sourceUid in remove) Remove(sourceUid);
        }

        public void Clear()
        {
            foreach (var marker in _markers.Values) if (marker.Line != null) Destroy(marker.Line.gameObject);
            _markers.Clear();
        }

        private void LateUpdate()
        {
            if (!Visible) return;
            foreach (var marker in _markers.Values) Position(marker);
        }

        /// <summary>Độ dài đoạn chỉ hướng; đủ thấy nhắm ai mà không kéo ngang bàn.</summary>
        private const float StubLength = 1.05f;
        private static readonly Color EnemyLine = new Color(1f, 0.28f, 0.25f, 0.6f), OwnLine = new Color(0.2f, 0.75f, 1f, 0.6f);

        /// <summary>Chỗ huy hiệu trong toạ độ local của quân: sát bên trái khối thanh máu (CombatUnitView BarWidth .88, BarsY .74).</summary>
        private static readonly Vector3 BadgeLocal = new Vector3(-0.58f, 0.77f, 0f);

        private void Position(Marker marker)
        {
            if (marker.Source == null || marker.Target == null) return;
            Vector3 from = marker.Source.transform.position + Vector3.up * 0.15f;
            Vector3 full = marker.Target.transform.position + Vector3.up * 0.15f;
            // Đường nối trọn vẹn tới mục tiêu kéo xuyên cả bàn, rối mắt và che quân. Chỉ vẽ một
            // đoạn ngắn chỉ hướng; nhãn chế độ đặt ngay trên đầu quân của chính nó thay vì ở điểm
            // giữa (điểm giữa làm các nhãn dồn vào nhau giữa sân).
            Vector3 delta = full - from;
            Vector3 to = delta.magnitude > StubLength ? from + delta.normalized * StubLength : full;
            marker.Line.SetPosition(0, from);
            marker.Line.SetPosition(1, to);
            // Gắn theo khối thanh của chính quân đó (cùng tỉ lệ, cùng hàng) nên không bao giờ vượt mép bàn hay
            // chồng lên huy hiệu của quân bên cạnh – không cần so le hay lật như nhãn chữ cũ.
            marker.Badge.transform.position = marker.Source.transform.TransformPoint(BadgeLocal);
        }

        /// <summary>Tên chế độ cho chú giải (CombatPlayer) – trên sân chỉ hiện icon.</summary>
        public static string ModeLabel(int mode)
        {
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            switch ((BrainMode)mode)
            {
                case BrainMode.Retreat: return vi ? "Rút lui" : "Retreat";
                case BrainMode.Support: return vi ? "Hỗ trợ" : "Support";
                default: return vi ? "Giao chiến" : "Engage";
            }
        }

        private static void SetMarkerVisible(Marker marker, bool visible)
        {
            if (marker.Line != null) marker.Line.enabled = visible;
            if (marker.Badge != null) marker.Badge.enabled = visible;
        }

        private void Remove(int sourceUid)
        {
            if (!_markers.TryGetValue(sourceUid, out var marker)) return;
            if (marker.Line != null) Destroy(marker.Line.gameObject);
            _markers.Remove(sourceUid);
        }

        private void OnDestroy() => Clear();
    }
}
