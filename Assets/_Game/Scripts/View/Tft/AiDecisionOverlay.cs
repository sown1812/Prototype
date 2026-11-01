using System.Collections.Generic;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>Presentation-only view of explainable brain decisions recorded in the combat log.</summary>
    public sealed class AiDecisionOverlay : MonoBehaviour
    {
        private sealed class Marker { public CombatUnitView Source; public CombatUnitView Target; public LineRenderer Line; public TextMesh Label; public int Mode; }
        private readonly Dictionary<int, Marker> _markers = new Dictionary<int, Marker>();
        public bool Visible { get; private set; }

        private void Awake() => Localization.Changed += RefreshLanguage;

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
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = line.endColor = source.IsEnemy ? new Color(1f, 0.28f, 0.25f, 0.6f) : new Color(0.2f, 0.75f, 1f, 0.6f);

            var labelObject = new GameObject("Mode");
            labelObject.transform.SetParent(lineObject.transform, false);
            var label = labelObject.AddComponent<TextMesh>();
            label.text = ModeLabel(mode);
            label.fontSize = 32;
            label.characterSize = 0.052f;
            label.anchor = TextAnchor.LowerCenter;
            label.color = Color.white;
            label.GetComponent<MeshRenderer>().sortingOrder = 71;

            var marker = new Marker { Source = source, Target = target, Line = line, Label = label, Mode = mode };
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

        private static void Position(Marker marker)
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
            marker.Label.transform.position = from + Vector3.up * 0.58f;
        }

        private static string ModeLabel(int mode)
        {
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            switch ((BrainMode)mode)
            {
                case BrainMode.Retreat: return vi ? "Rút lui" : "Retreat";
                case BrainMode.Support: return vi ? "Hỗ trợ" : "Support";
                default: return vi ? "Giao chiến" : "Engage";
            }
        }

        private void RefreshLanguage() { foreach (var marker in _markers.Values) if (marker.Label != null) marker.Label.text=ModeLabel(marker.Mode); }

        private static void SetMarkerVisible(Marker marker, bool visible)
        {
            if (marker.Line != null) marker.Line.enabled = visible;
            if (marker.Label != null) marker.Label.gameObject.SetActive(visible);
        }

        private void Remove(int sourceUid)
        {
            if (!_markers.TryGetValue(sourceUid, out var marker)) return;
            if (marker.Line != null) Destroy(marker.Line.gameObject);
            _markers.Remove(sourceUid);
        }

        private void OnDestroy() { Localization.Changed -= RefreshLanguage; Clear(); }
    }
}
