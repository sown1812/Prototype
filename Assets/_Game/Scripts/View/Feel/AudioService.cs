using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Phát SFX (pool AudioSource, lệch cao độ nhẹ, chống chồng tiếng) và nhạc nền (cross-fade).
    /// Âm lượng lưu PlayerPrefs. Dùng clip tổng hợp, có thể thay bằng file thật qua Override().
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        private const string SfxPref = "Audio.Sfx";
        private const string MusicPref = "Audio.Music";
        private const int Voices = 14;

        private static AudioService _instance;
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private readonly Dictionary<SfxId, float> _lastPlayed = new Dictionary<SfxId, float>();
        private readonly Dictionary<SfxId, AudioClip> _overrides = new Dictionary<SfxId, AudioClip>();
        private readonly Dictionary<MusicId, AudioClip> _music = new Dictionary<MusicId, AudioClip>();
        private AudioSource _musicA, _musicB;
        private MusicId _currentMusic = MusicId.None;
        private int _nextVoice;

        public static AudioService Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("AudioService");
                    if (Application.isPlaying) DontDestroyOnLoad(go);
                    _instance = go.AddComponent<AudioService>();
                }
                return _instance;
            }
        }

        public float SfxVolume { get; private set; } = 0.8f;
        public float MusicVolume { get; private set; } = 0.45f;

        private void Awake()
        {
            SfxVolume = SafeGet(SfxPref, 0.8f);
            MusicVolume = SafeGet(MusicPref, 0.45f);
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            for (int i = 0; i < Voices; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                _voices.Add(s);
            }
            _musicA = NewMusicSource();
            _musicB = NewMusicSource();
        }

        private AudioSource NewMusicSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.volume = 0f;
            return s;
        }

        /// <summary>Thay âm thanh tổng hợp bằng AudioClip thật.</summary>
        public void Override(SfxId id, AudioClip clip) => _overrides[id] = clip;

        public void Play(SfxId id, float volume = 1f, float pitchVariance = 0.06f)
        {
            if (SfxVolume <= 0f) return;
            // Cùng một âm trong 40ms chỉ phát 1 lần (nhiều sát thương cùng lúc).
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out var last) && now - last < 0.04f) return;
            _lastPlayed[id] = now;

            var clip = _overrides.TryGetValue(id, out var o) && o != null ? o : SfxSynth.Get(id);
            var src = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Count;
            src.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
            src.PlayOneShot(clip, volume * SfxVolume);
        }

        public void PlayMusic(MusicId id)
        {
            if (id == _currentMusic) return;
            _currentMusic = id;
            StopAllCoroutines();
            var from = _musicA.isPlaying ? _musicA : _musicB;
            var to = from == _musicA ? _musicB : _musicA;
            if (id != MusicId.None)
            {
                if (!_music.TryGetValue(id, out var clip) || clip == null)
                {
                    clip = MusicSynth.Build(id);
                    _music[id] = clip;
                }
                to.clip = clip;
                to.volume = 0f;
                to.Play();
            }
            StartCoroutine(CrossFade(from, id != MusicId.None ? to : null));
        }

        private System.Collections.IEnumerator CrossFade(AudioSource from, AudioSource to)
        {
            float startFrom = from.volume;
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.8f;
                from.volume = startFrom * (1f - k);
                if (to != null) to.volume = MusicVolume * k;
                yield return null;
            }
            from.Stop();
            from.volume = 0f;
            if (to != null) to.volume = MusicVolume;
        }

        public void SetSfxVolume(float v)
        {
            SfxVolume = Mathf.Clamp01(v);
            SafeSet(SfxPref, SfxVolume);
        }

        public void SetMusicVolume(float v)
        {
            MusicVolume = Mathf.Clamp01(v);
            if (_musicA.isPlaying) _musicA.volume = MusicVolume;
            if (_musicB.isPlaying) _musicB.volume = MusicVolume;
            SafeSet(MusicPref, MusicVolume);
        }

        private static float SafeGet(string key, float fallback)
        {
            try { return PlayerPrefs.GetFloat(key, fallback); }
            catch { return fallback; }
        }

        private static void SafeSet(string key, float v)
        {
            try { PlayerPrefs.SetFloat(key, v); }
            catch { /* bỏ qua */ }
        }
    }
}
