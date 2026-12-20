using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Background music: menus, training, the fight intro, entrance themes, a low bed under the match and the
    /// result sting. Tracks are Pixabay (free for commercial use, see Resources/Ringside/Music/SOURCES.md),
    /// loaded from Resources/Ringside/Music. Two sources crossfade; asking for the track that is already
    /// playing does nothing, so the menu music runs on across screens. Volume = GameSettings.MusicVolume
    /// (master volume is applied by AudioListener). Never throws: a missing clip is just silence.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        public const string MenuTitle = "menu_hiphop_sport", MenuHub = "menu_hiphop_power", Training = "training_oldschool_workout";
        public const string FightIntro = "fight_intro_energetic", FightBed = "fight_action_rock_trailer", Sting = "sting_rock_power";
        static readonly string[] EntranceThemes = { "entrance_hard_rock_fireman", "entrance_heavy_hard_rock", "entrance_motivation_epic_rock" };

        static Music _i;
        AudioSource _a, _b;
        string _current;
        float _level = 1f;      // this track's level (bed under the match is quieter)
        float _target = 1f;     // fade target for the active source (0..1 of _level)
        static float _volume = Balance.MusicDefaultVolume;
        float _duck = 1f, _duckTarget = 1f; // MatchVoice ducks the bed while the announcer speaks

        static Music I
        {
            get
            {
                if (_i == null)
                {
                    var go = new GameObject("Music");
                    DontDestroyOnLoad(go);
                    _i = go.AddComponent<Music>();
                    _i._a = _i.MakeSource();
                    _i._b = _i.MakeSource();
                }
                return _i;
            }
        }

        AudioSource MakeSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = true; s.volume = 0f; s.spatialBlend = 0f;
            return s;
        }

        /// <summary>Settings slider (0..1).</summary>
        public static void SetVolume(float v)
        {
            _volume = Mathf.Clamp01(v);
            if (_i != null && _i._a != null && _i._a.isPlaying) _i._a.volume = _volume * _i._level * _i._target * _i._duck;
        }

        /// <summary>Duck the music to a fraction of its level (1 = normal); fades over Balance.VoiceDuckFadeSeconds.</summary>
        public static void Duck(float level)
        {
            if (_i != null) _i._duckTarget = Mathf.Clamp01(level);
        }

        public static void PlayMenu() => Play(MenuTitle);
        public static void PlayHub() => Play(MenuHub);
        public static void PlayTraining() => Play(Training);
        public static void PlayFightIntro() => Play(FightIntro);
        /// <summary>A wrestler's entrance theme: picked by name, so everyone keeps the same song.</summary>
        public static void PlayEntrance(string wrestlerName)
        {
            uint h = 2166136261;
            foreach (char ch in wrestlerName ?? "") { h ^= ch; h *= 16777619; }
            Play(EntranceThemes[h % (uint)EntranceThemes.Length], 1f, Balance.MusicCrossfadeSeconds * 0.5f);
        }
        /// <summary>THE SHOWDOWN's song (final_showdown.mp3; falls back to an existing dramatic track if the file is missing). Loops through the entrances.</summary>
        public static void PlayShowdown()
        {
            string track = Resources.Load<AudioClip>("Ringside/Music/" + Balance.ShowdownTrack) != null ? Balance.ShowdownTrack : Balance.ShowdownFallbackTrack;
            Play(track, 1f, Balance.MusicCrossfadeSeconds);
        }
        /// <summary>The bell: a quiet bed under the crowd for the match itself.</summary>
        public static void PlayFightBed() => Play(FightBed, Balance.MusicMatchBedLevel);
        public static void PlaySting() => Play(Sting, 1f, 0.3f, loop: false);
        public static void Stop(float fade = -1f) { if (_i != null) _i.FadeTo(null, fade < 0 ? Balance.MusicCrossfadeSeconds : fade); }

        public static void Play(string track, float level = 1f, float fade = -1f, bool loop = true)
        {
            try
            {
                var m = I;
                if (track == m._current && m._a.isPlaying) { m._level = level; return; }
                m._level = level;
                m.FadeTo(track, fade < 0 ? Balance.MusicCrossfadeSeconds : fade, loop);
            }
            catch (System.Exception e) { Debug.LogWarning("[Ringside] music: " + e.Message); }
        }

        float _fade = 1f, _fadeT = 1f;

        void FadeTo(string track, float seconds, bool loop = true)
        {
            // The old track moves to B and fades out; the new one starts on A and fades in.
            var t = _a; _a = _b; _b = t;
            _current = track;
            _fade = Mathf.Max(0.01f, seconds); _fadeT = 0f;
            _a.Stop();
            if (track == null) return;
            var clip = Resources.Load<AudioClip>("Ringside/Music/" + track);
            if (clip == null) { Debug.LogWarning("[Ringside] music missing: " + track); return; }
            _a.clip = clip; _a.loop = loop; _a.volume = 0f; _a.time = 0f;
            _a.Play();
        }

        void Update()
        {
            if (_fadeT < 1f) _fadeT = Mathf.Min(1f, _fadeT + Time.unscaledDeltaTime / _fade);
            _target = _fadeT;
            _duck = Mathf.MoveTowards(_duck, _duckTarget, Time.unscaledDeltaTime / Mathf.Max(0.01f, Balance.VoiceDuckFadeSeconds));
            if (_a != null && _a.isPlaying) _a.volume = _volume * _level * _target * _duck;
            if (_b != null && _b.isPlaying)
            {
                _b.volume = Mathf.Min(_b.volume, _volume * (1f - _fadeT));
                if (_fadeT >= 1f) _b.Stop();
            }
        }
    }
}
