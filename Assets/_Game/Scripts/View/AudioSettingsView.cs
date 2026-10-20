using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    public sealed class AudioSettingsView : MonoBehaviour
    {
        public Slider SfxSlider { get; private set; }
        public Slider MusicSlider { get; private set; }
        public event System.Action HelpRequested;
        private GameObject _overlay;
        private Text _sfxValue, _musicValue;
        private Button _sfxMute, _musicMute;
        private float _lastSfx = 0.75f, _lastMusic = 0.4f;

        public static AudioSettingsView Create(RectTransform parent, UiSkin skin)
        {
            var root = Ui.Rect("AudioSettings", parent).Stretch();
            var view = root.gameObject.AddComponent<AudioSettingsView>();
            var open = Ui.Button("Settings", root, "", Ui.Secondary, view.Show, skin != null ? skin.button : null);
            Ui.Localize(open, () => Localization.Get("settings"));
            if (ScreenLayout.Portrait) ((RectTransform)open.transform).Place(1, 1, new Vector2(-232, -94), new Vector2(150, 52));
            else if (ScreenLayout.Compact) ((RectTransform)open.transform).Place(1, 1, new Vector2(-232, -16), new Vector2(150, 56));
            else ((RectTransform)open.transform).Place(1, 1, new Vector2(-386, -74), new Vector2(168, 48));
            var overlay = Ui.Image("SettingsOverlay", root, new Color(0.05f, 0.09f, 0.12f, 0.76f));
            overlay.rectTransform.Stretch();
            FullBleed.Apply(overlay.rectTransform);
            view._overlay = overlay.gameObject;
            var panel = Ui.Surface("SettingsPanel", overlay.transform, Ui.Paper);
            Ui.Elevate(panel, 8);
            panel.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(820, 660));
            FitInParent.Apply(panel.rectTransform);
            var title = Ui.LocalizedText("Title", panel.transform, "settings", 38, Ui.Dark);
            title.rectTransform.Place(0.5f, 1, new Vector2(0, -32), new Vector2(640, 64));
            Ui.Emphasize(title);
            var hint = Ui.LocalizedText("AudioHint", panel.transform, "audio_hint", 21, Ui.Muted);
            hint.rectTransform.Place(0.5f, 1, new Vector2(0, -98), new Vector2(720, 38));
            view.SfxSlider = VolumeSlider(panel.rectTransform, "SfxVolume", "sfx_volume", 110);
            view.MusicSlider = VolumeSlider(panel.rectTransform, "MusicVolume", "music_volume", -34);
            view._sfxValue = Percentage(panel.transform, "SfxPercentage", 148);
            view._musicValue = Percentage(panel.transform, "MusicPercentage", 4);
            view._sfxMute = Ui.Button("MuteSfx", panel.transform, "", Ui.Secondary,
                () => view.SfxSlider.value = view.SfxSlider.value > 0 ? 0 : view._lastSfx, skin != null ? skin.button : null);
            ((RectTransform)view._sfxMute.transform).Place(1, 0.5f, new Vector2(-38, 96), new Vector2(144, 56));
            view._musicMute = Ui.Button("MuteMusic", panel.transform, "", Ui.Secondary,
                () => view.MusicSlider.value = view.MusicSlider.value > 0 ? 0 : view._lastMusic, skin != null ? skin.button : null);
            ((RectTransform)view._musicMute.transform).Place(1, 0.5f, new Vector2(-38, -48), new Vector2(144, 56));
            view.SfxSlider.onValueChanged.AddListener(value => { if (value > 0) view._lastSfx = value; AudioService.Instance.SetSfxVolume(value); view.RefreshLabels(); });
            view.MusicSlider.onValueChanged.AddListener(value => { if (value > 0) view._lastMusic = value; AudioService.Instance.SetMusicVolume(value); view.RefreshLabels(); });
            var test = Ui.Button("TestSound", panel.transform, "", Ui.Secondary, null, skin != null ? skin.button : null);
            Ui.Localize(test, () => Localization.Get("sound_check"));
            ((RectTransform)test.transform).Place(0.5f, 0, new Vector2(0, 146), new Vector2(280, 56));
            var close = Ui.Button("CloseSettings", panel.transform, "", Ui.Accent, view.Hide, skin != null ? skin.button : null);
            Ui.Localize(close, () => Localization.Get("close"));
            ((RectTransform)close.transform).Place(0.5f, 0, new Vector2(190, 28), new Vector2(300, 68));
            var help = Ui.Button("SettingsHelp", panel.transform, "", Ui.Secondary, () => view.HelpRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(help, () => Localization.Get("how_to_play"));
            ((RectTransform)help.transform).Place(0.5f, 0, new Vector2(-190, 28), new Vector2(300, 68));
            UiEntrance.Apply(overlay.gameObject, view.Hide);
            view.Hide();
            return view;
        }

        private static Slider VolumeSlider(RectTransform parent, string name, string key, float y)
        {
            var card = Ui.Surface(name + "Card", parent, Color.white);
            card.rectTransform.Place(0.5f, 0.5f, new Vector2(0, y + 5), new Vector2(740, 126));
            card.raycastTarget = false;
            var label = Ui.LocalizedText(name + "Caption", parent, key, 26, Ui.Dark, TextAnchor.MiddleLeft);
            label.rectTransform.Place(0.5f, 0.5f, new Vector2(0, y + 38), new Vector2(704, 40));
            // Taller hit area on phones so the handle is easy to grab.
            bool compact = ScreenLayout.Compact;
            var root = Ui.Rect(name, parent).Place(0.5f, 0.5f, new Vector2(-80, y - 14), new Vector2(560, 60));
            Ui.Image("SliderHitArea", root, Color.clear).rectTransform.Stretch();
            var track = Ui.Surface("Track", root, new Color(0.77f, 0.82f, 0.79f));
            track.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(536, 12));
            var fillArea = Ui.Rect("FillArea", root).Stretch();
            fillArea.offsetMin = new Vector2(12, 24); fillArea.offsetMax = new Vector2(-12, -24);
            var fill = Ui.Surface("Fill", fillArea, Ui.Accent); fill.rectTransform.Stretch(); fill.raycastTarget = false;
            var handleArea = Ui.Rect("HandleArea", root).Stretch();
            handleArea.offsetMin = new Vector2(12, 8); handleArea.offsetMax = new Vector2(-12, -8);
            var handle = Ui.Surface("Handle", handleArea, Ui.Accent);
            Ui.Elevate(handle, 2);
            // Slider stretches the handle along the other axis; keep its height in the handle area.
            handle.rectTransform.sizeDelta = new Vector2(compact ? 44 : 36, 0);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = 0; slider.maxValue = 1; slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            return slider;
        }

        public void Show()
        {
            SfxSlider.SetValueWithoutNotify(AudioService.Instance.SfxVolume);
            MusicSlider.SetValueWithoutNotify(AudioService.Instance.MusicVolume);
            if (SfxSlider.value > 0) _lastSfx = SfxSlider.value;
            if (MusicSlider.value > 0) _lastMusic = MusicSlider.value;
            RefreshLabels();
            transform.SetAsLastSibling(); _overlay.SetActive(true);
        }

        public void Hide() => _overlay.SetActive(false);
        private static Text Percentage(Transform parent, string name, float y)
        {
            var value = Ui.Text(name, parent, "", 24, Ui.Accent, TextAnchor.MiddleRight);
            value.rectTransform.Place(1, 0.5f, new Vector2(-52, y), new Vector2(110, 40));
            Ui.Emphasize(value);
            return value;
        }
        private void OnEnable() => Localization.Changed += RefreshLabels;
        private void OnDisable() => Localization.Changed -= RefreshLabels;
        private void RefreshLabels()
        {
            if (_sfxValue == null || _sfxMute == null) return;
            _sfxValue.text = Mathf.RoundToInt(SfxSlider.value * 100) + "%";
            _musicValue.text = Mathf.RoundToInt(MusicSlider.value * 100) + "%";
            _sfxMute.SetLabel(Localization.Get(SfxSlider.value > 0 ? "mute" : "unmute"));
            _musicMute.SetLabel(Localization.Get(MusicSlider.value > 0 ? "mute" : "unmute"));
        }
    }
}
