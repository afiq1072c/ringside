using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Background music: menus, training, the fight intro, entrance themes, a low bed under the match and the
    /// result sting. The Ringside score (theme, hub, match beds, comeback, stings) was made in Treblo and is owned
    /// by afiq; the entrance songs are Pixabay (free for commercial use). See Resources/Ringside/Music/SOURCES.md. Tracks are
    /// loaded from Resources/Ringside/Music. Two sources crossfade; asking for the track that is already
    /// playing does nothing, so the menu music runs on across screens. Volume = GameSettings.MusicVolume
    /// (master volume is applied by AudioListener). Never throws: a missing clip is just silence.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        public const string MenuTitle = "ringside_theme", MenuHub = "hub_training_days", Training = MenuHub;
        public const string FightIntro = "fight_intro_energetic", FightBed = "match_bed_brawl", Sting = "sting_victory", Defeat = "sting_defeat";
        public const string Comeback = "match_comeback", TierUp = "sting_tier_up";
        /// <summary>The hub's song per venue tier (backyard, indie, regional, big league): same key, tempo and instruments,
        /// bigger as the career grows. A tier without its own song uses the one below it.</summary>
        static readonly string[] HubByTier = { "hub_training_days", "hub_tier1", "hub_tier2", "hub_tier3" };
        /// <summary>The player's venue tier; GameRoot sets it before asking for the hub music.</summary>
        public static int HubTier;
        static string HubTrack => HubByTier[Mathf.Clamp(HubTier, 0, HubByTier.Length - 1)];
        /// <summary>Two beds, taken in turn, so back-to-back matches never repeat the same loop (loop fatigue).</summary>
        static readonly string[] FightBeds = { "match_bed_brawl", "match_bed_rumble" };
        static int _bedTurn;
        static readonly string[] EntranceThemes = { "entrance_powerhouse", "entrance_technician", "entrance_highflyer", "entrance_showman" };

        static Music _i;
        // Three sources so a track change that lands during a crossfade never cuts the one still fading out.
        AudioSource[] _src;
        int _active = -1;             // index of the source holding the current track (-1 = silence)
        float[] _gain;                // each source's fade gain 0..1 (moves toward 1 for the active one, 0 for the rest)
        float[] _rate;                // gain change per second for each source
        readonly float[] _trim = { 1f, 1f, 1f }; // per-track loudness trim (Balance.MusicTrackTrim)
        float[] _lvl;                 // the level each source was last playing at, kept while it fades out
        float[] _mul;                 // each source's match-shape multiplier (quiet start, heat, drop-outs), kept while it fades out
        // The match bed follows the match without changing track (MatchMusicMix): _shape = heat, _hold = near-fall drop-outs.
        bool _shaping;
        float _shape = 1f, _shapeGoal = 1f, _hold = 1f, _holdGoal = 1f, _holdRate = 1f, _holdTimer;
        string _current;
        float _level = 1f;            // current track's level (bed under the match is quieter)
        static float _volume = Balance.MusicDefaultVolume;
        /// <summary>Where each looping background track was when it faded out, so coming back resumes instead of restarting.</summary>
        readonly System.Collections.Generic.Dictionary<string, float> _resume = new System.Collections.Generic.Dictionary<string, float>();

        static Music I
        {
            get
            {
                if (_i == null)
                {
                    var go = new GameObject("Music");
                    DontDestroyOnLoad(go);
                    _i = go.AddComponent<Music>();
                    _i._src = new AudioSource[3];
                    _i._gain = new float[3];
                    _i._rate = new float[3];
                    _i._lvl = new float[3];
                    _i._mul = new float[] { 1f, 1f, 1f };
                    for (int k = 0; k < 3; k++) _i._src[k] = _i.MakeSource();
                    _i.StartCoroutine(_i.Fetch());
                }
                return _i;
            }
        }

        /// <summary>Songs already in memory, kept for the session (about 1.5 MB each, still compressed).</summary>
        readonly System.Collections.Generic.Dictionary<string, AudioClip> _ready = new System.Collections.Generic.Dictionary<string, AudioClip>();

        /// <summary>Reads the songs in the background while the title is up. A song first asked for in the middle of a match
        /// froze the picture for up to a quarter of a second while the disk was read.</summary>
        System.Collections.IEnumerator Fetch()
        {
            var want = new System.Collections.Generic.List<string>(FightBeds);
            want.AddRange(EntranceThemes);
            want.AddRange(new[] { Comeback, Sting, Defeat });
            want.AddRange(HubByTier);
            want.AddRange(new[] { TierUp, FightIntro, RivalEntrance, Balance.ShowdownTrack });
            yield return new WaitForSecondsRealtime(1f);
            foreach (var track in want)
            {
                if (_ready.ContainsKey(track)) continue;
                var r = Resources.LoadAsync<AudioClip>("Ringside/Music/" + track);
                yield return r;
                if (r.asset is AudioClip clip) _ready[track] = clip;
            }
        }

        static AudioClip Clip(string track)
        {
            if (_i != null && _i._ready.TryGetValue(track, out var clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Ringside/Music/" + track);
            if (_i != null && clip != null) _i._ready[track] = clip;
            return clip;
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
        }

        public static void PlayMenu() => Play(MenuTitle);
        // One song across the hub and every tab (afiq found the music changed too often); the theme is the title's.
        public static void PlayHub() => Play(HubTrack);
        public static void PlayTraining() => Play(HubTrack);
        /// <summary>Promotion to a new tier: the fanfare once, then the caller goes back to the hub (PlayHub).</summary>
        public static void PlayTierUp() => Play(TierUp, 1f, 0.3f, loop: false);
        public static void PlayFightIntro() => Play(FightIntro);

        /// <summary>The entrance song for an archetype: every Powerhouse walks out to the same song, and so on.</summary>
        public static string EntranceThemeFor(Ringside.Sim.Archetype a)
        {
            switch (a)
            {
                case Ringside.Sim.Archetype.Powerhouse: return "entrance_powerhouse";
                case Ringside.Sim.Archetype.Technician: return "entrance_technician";
                case Ringside.Sim.Archetype.HighFlyer: return "entrance_highflyer";
                default: return "entrance_showman";
            }
        }

        public static void PlayEntrance(Ringside.Sim.Archetype archetype) =>
            Play(EntranceThemeFor(archetype), 1f, Balance.MusicCrossfadeSeconds * 0.5f);

        /// <summary>The Rival's entrance: the climax of afiq's "Before It Has Begun" (the Showdown song), so the final cutscene pays it off.</summary>
        public static void PlayRivalEntrance()
        {
            string track = Clip(RivalEntrance) != null ? RivalEntrance : EntranceThemes[0];
            Play(track, 1f, Balance.MusicCrossfadeSeconds * 0.5f);
        }
        public const string RivalEntrance = "entrance_rival";

        /// <summary>Older call: a song picked by name (kept for callers without an archetype).</summary>
        public static void PlayEntrance(string wrestlerName)
        {
            uint h = 2166136261;
            foreach (char ch in wrestlerName ?? "") { h ^= ch; h *= 16777619; }
            Play(EntranceThemes[h % (uint)EntranceThemes.Length], 1f, Balance.MusicCrossfadeSeconds * 0.5f);
        }
        /// <summary>THE SHOWDOWN's song (final_showdown.mp3; falls back to an existing dramatic track if the file is missing). Loops through the entrances.</summary>
        public static void PlayShowdown(float level = 1f)
        {
            string track = Clip(Balance.ShowdownTrack) != null ? Balance.ShowdownTrack : Balance.ShowdownFallbackTrack;
            Play(track, level, Balance.MusicCrossfadeSeconds);
        }
        /// <summary>The bell: a quiet bed under the crowd for the match itself.</summary>
        public static void PlayFightBed() => Play(FightBeds[_bedTurn++ % FightBeds.Length], Balance.MusicMatchBedLevel);
        public static void PlaySting() => Play(Sting, 1f, 0.3f, loop: false);
        /// <summary>A loss: a short, quiet phrase instead of silence.</summary>
        public static void PlayDefeat() => Play(Defeat, 1f, 0.6f, loop: false);

        /// <summary>The comeback: the bed crossfades to the full-power comeback song once per match. The match shaping
        /// (heat, near-fall drop-outs) carries on over the new song. Does nothing if the bed isn't playing or is the Showdown.</summary>
        public static void PlayComeback()
        {
            if (_i == null || !_i._shaping || System.Array.IndexOf(FightBeds, _i._current) < 0) return;
            if (Clip(Comeback) == null) return;
            var m = _i;
            float shape = m._shape, shapeGoal = m._shapeGoal, hold = m._hold, holdGoal = m._holdGoal, holdRate = m._holdRate, holdTimer = m._holdTimer;
            m.FadeTo(Comeback, Balance.MusicComebackCrossfadeSeconds, m._level, true);
            m._shaping = true; m._shape = shape; m._shapeGoal = shapeGoal; m._hold = hold; m._holdGoal = holdGoal; m._holdRate = holdRate; m._holdTimer = holdTimer;
        }
        /// <summary>Quiet crowd murmur under the boot intro, before the music's first hit (level 0..1, fade in seconds).</summary>
        public static void PlayCrowdBed(float level = 0.5f, float fadeSeconds = 1.5f)
        {
            try { I.StartBed(level, fadeSeconds); }
            catch (System.Exception e) { Debug.LogWarning("[Ringside] music: " + e.Message); }
        }

        public static void StopCrowdBed(float fadeSeconds = 0.8f)
        {
            if (_i == null) return;
            _i._bedGoal = 0f; _i._bedRate = 1f / Mathf.Max(0.05f, fadeSeconds);
        }

        /// <summary>Turn the current track down (or back to 1) for a dramatic screen, without restarting it.</summary>
        public static void Duck(float level)
        {
            if (_i != null) _i._level = Mathf.Clamp01(level);
        }

        // ---- the match bed follows the match (MatchDirector drives these; any track works, so a new bed is a name change) ----

        /// <summary>Start shaping the track that is playing now. quietStart = silent until SetMatchShape raises it.</summary>
        public static void BeginMatchShaping(bool quietStart)
        {
            var m = I;
            m._shaping = true;
            m._shape = m._shapeGoal = quietStart ? 0f : 1f;
            m._hold = m._holdGoal = 1f;
        }

        /// <summary>Where the bed should sit now (0..1, MatchMusicMix.Level); it moves there gently.</summary>
        public static void SetMatchShape(float goal)
        {
            if (_i != null && _i._shaping) _i._shapeGoal = Mathf.Clamp01(goal);
        }

        /// <summary>A cover: the music cuts out fast so the referee's count is heard. Lifts itself if nobody calls SlamBack.</summary>
        public static void DropOut()
        {
            if (_i == null || !_i._shaping) return;
            _i._holdGoal = 0f; _i._holdRate = 1f / Balance.MusicDropOutSeconds; _i._holdTimer = Balance.MusicDropOutMaxSeconds;
        }

        /// <summary>A kick-out: the music slams straight back in (same track, same place).</summary>
        public static void SlamBack()
        {
            if (_i == null) return;
            _i._holdGoal = 1f; _i._holdRate = 1f / Balance.MusicSlamBackSeconds;
        }

        public static void Stop(float fade = -1f) { if (_i != null) _i.FadeTo(null, fade < 0 ? Balance.MusicCrossfadeSeconds : fade, 1f, true); }

        static bool Resumable(string track) => track == MenuTitle || System.Array.IndexOf(HubByTier, track) >= 0;

        /// <summary>True while this track is the current one and audible.</summary>
        public static bool Playing(string track) => _i != null && _i._current == track && _i._active >= 0 && _i._src[_i._active].isPlaying;

        /// <summary>For the playtest hook: every source that is sounding, with its place in the song and its volume.</summary>
        public static string DebugState()
        {
            if (_i == null) return "silent";
            var t = "";
            foreach (var a in _i._src)
                if (a.isPlaying && a.clip != null) t += a.clip.name + "@" + a.time.ToString("0.00") + " v" + a.volume.ToString("0.00") + " ";
            return t.Length == 0 ? "silent" : t.TrimEnd();
        }

        public static void Play(string track, float level = 1f, float fade = -1f, bool loop = true)
        {
            try
            {
                var m = I;
                if (track == m._current && m._active >= 0 && m._src[m._active].isPlaying) { m._level = level; return; }
                m.FadeTo(track, fade < 0 ? Balance.MusicCrossfadeSeconds : fade, level, loop);
            }
            catch (System.Exception e) { Debug.LogWarning("[Ringside] music: " + e.Message); }
        }

        void FadeTo(string track, float seconds, float level, bool loop)
        {
            seconds = Mathf.Max(0.05f, seconds);
            // Remember where a background loop was, then fade the outgoing source out over the same time.
            if (_active >= 0)
            {
                var old = _src[_active];
                if (_current != null && Resumable(_current) && old.clip != null && old.isPlaying) _resume[_current] = old.time;
                _rate[_active] = 1f / seconds;
            }
            _current = track;
            _level = level;
            _shaping = false; _shape = _shapeGoal = 1f; _hold = _holdGoal = 1f; // a new track is never shaped until asked
            if (track == null) { _active = -1; return; }
            using var timed = Hitch.Time("music " + track);
            var clip = Clip(track);
            if (clip == null) { Debug.LogWarning("[Ringside] music missing: " + track); _active = -1; return; }
            // The new track takes the quietest source so nothing audible is cut.
            int pick = 0; float best = float.MaxValue;
            for (int k = 0; k < _src.Length; k++)
            {
                if (k == _active) continue;
                float g = _src[k].isPlaying ? _gain[k] : -1f;
                if (g < best) { best = g; pick = k; }
            }
            var a = _src[pick];
            a.Stop();
            a.clip = clip; a.loop = loop; a.volume = 0f;
            float t = 0f;
            if (Resumable(track) && _resume.TryGetValue(track, out var pos) && pos > 0f && pos < clip.length - 2f) t = pos;
            a.time = t;
            a.Play();
            _gain[pick] = 0f; _rate[pick] = 1f / seconds;
            _trim[pick] = Balance.MusicTrackTrim(track); _lvl[pick] = level; _mul[pick] = 1f;
            _active = pick;
        }

        AudioSource _bed; float _bedGain, _bedGoal, _bedRate = 1f, _bedLevel = 0.5f;

        void StartBed(float level, float fadeSeconds)
        {
            if (_bed == null)
            {
                _bed = gameObject.AddComponent<AudioSource>();
                _bed.playOnAwake = false; _bed.loop = true; _bed.volume = 0f; _bed.spatialBlend = 0f;
                _bed.clip = Resources.Load<AudioClip>("Ringside/Audio/crowd_murmur_loop");
            }
            if (_bed.clip == null) return;
            _bedLevel = level; _bedGoal = 1f; _bedRate = 1f / Mathf.Max(0.05f, fadeSeconds);
            if (!_bed.isPlaying) { _bedGain = 0f; _bed.Play(); }
        }

        void Update()
        {
            if (_bed != null && _bed.isPlaying)
            {
                _bedGain = Mathf.MoveTowards(_bedGain, _bedGoal, _bedRate * Time.unscaledDeltaTime);
                _bed.volume = AudioLevels.Crowd * Balance.MusicDefaultVolume * _bedLevel * _bedGain; // crowd noise: the Crowd slider
                if (_bedGoal <= 0f && _bedGain <= 0f) _bed.Stop();
            }
            if (_shaping)
            {
                float dt = Time.unscaledDeltaTime;
                _shape = Mathf.MoveTowards(_shape, _shapeGoal, Balance.MusicMatchShapePerSecond * dt);
                if (_holdGoal <= 0f && (_holdTimer -= dt) <= 0f) { _holdGoal = 1f; _holdRate = 1f; } // a skip mid-count: come back
                _hold = Mathf.MoveTowards(_hold, _holdGoal, _holdRate * dt);
            }
            for (int k = 0; k < _src.Length; k++)
            {
                var a = _src[k];
                if (!a.isPlaying) continue;
                float goal = k == _active ? 1f : 0f;
                _gain[k] = Mathf.MoveTowards(_gain[k], goal, _rate[k] * Time.unscaledDeltaTime);
                if (k == _active) { _lvl[k] = _level; _mul[k] = _shaping ? _shape * _hold : 1f; }
                a.volume = _volume * _lvl[k] * _gain[k] * _trim[k] * _mul[k];
                if (k != _active && _gain[k] <= 0f) a.Stop();
            }
        }
    }
}
