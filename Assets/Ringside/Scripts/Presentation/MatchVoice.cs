using System.Collections.Generic;
using Ringside.Sim;
using Ringside.Sim.Commentary;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// The voiced play-by-play announcer: short generic callouts ("Here we go!", "One! Two! NO!", "NEW CHAMPION!")
    /// over the text feed. VoiceCaller (Ringside.Core) decides when and what; this plays it: one clip at a time,
    /// follow-ups queued behind it, the music bed ducked while it speaks. Clips are Kokoro-82M (Apache-2.0) lines in
    /// Resources/Ringside/Voice (see SOURCES.md). Volume = GameSettings.VoiceVolume (0 = off). Never throws and
    /// never blocks the match loop: a missing clip is just silence.
    /// </summary>
    public sealed class MatchVoice : MonoBehaviour
    {
        const string Folder = "Ringside/Voice/";

        static MatchVoice _i;
        static float _volume = Balance.VoiceDefaultVolume;

        AudioSource _src;
        VoiceCaller _caller;
        bool _active;
        bool _ducked;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly List<(float at, string clip)> _queue = new List<(float, string)>();

        static MatchVoice I
        {
            get
            {
                if (_i == null)
                {
                    var go = new GameObject("MatchVoice");
                    DontDestroyOnLoad(go);
                    _i = go.AddComponent<MatchVoice>();
                    _i._src = go.AddComponent<AudioSource>();
                    _i._src.playOnAwake = false; _i._src.loop = false; _i._src.spatialBlend = 0f;
                    _i._src.volume = _volume;
                }
                return _i;
            }
        }

        static float Now => Time.unscaledTime;

        /// <summary>Settings slider (0..1). 0 turns the voice off.</summary>
        public static void SetVolume(float v)
        {
            _volume = Mathf.Clamp01(v);
            if (_i != null && _i._src != null)
            {
                _i._src.volume = _volume;
                if (_volume <= 0f) _i.Silence();
            }
        }

        public static bool Enabled => _volume > 0.001f;

        /// <summary>A new live match (not highlights). championTeam: 0/1 holds the title going in, -1 vacant or unknown.</summary>
        public static void Begin(int seed, bool isTitle, int championTeam)
        {
            try
            {
                var m = I;
                m.Silence();
                m._caller = new VoiceCaller(seed ^ 0x701ce, m.ClipSeconds) { IsTitle = isTitle, ChampionTeam = championTeam };
                m._active = true;
            }
            catch (System.Exception e) { Debug.LogWarning("[Ringside] voice: " + e.Message); }
        }

        /// <summary>The opening bell.</summary>
        public static void Bell()
        {
            if (!Ready()) return;
            try { _i.Schedule(_i._caller.Bell(Now, MatchTime.Speed), false); }
            catch (System.Exception e) { Debug.LogWarning("[Ringside] voice: " + e.Message); }
        }

        /// <summary>One tick's events as the director presents them.</summary>
        public static void OnTick(IList<MatchEvent> events, double crowd)
        {
            if (!Ready()) return;
            try
            {
                bool busy = _i._caller.IsBusy(Now);
                var call = _i._caller.OnEvents(events, crowd, Now, MatchTime.Speed);
                if (call != null) _i.Schedule(call, busy);
            }
            catch (System.Exception e) { Debug.LogWarning("[Ringside] voice: " + e.Message); }
        }

        /// <summary>Skip / teardown: cut the voice and anything queued.</summary>
        public static void Stop()
        {
            if (_i == null) return;
            _i._active = false;
            _i.Silence();
            _i._caller?.Stop();
        }

        static bool Ready() => _i != null && _i._active && _i._caller != null && Enabled;

        void Silence()
        {
            _queue.Clear();
            if (_src != null && _src.isPlaying) _src.Stop();
        }

        /// <summary>Queues a call and its follow-ups; a pre-empting call cuts whatever was on the air first.</summary>
        void Schedule(VoiceCall call, bool preempt)
        {
            if (call == null) return;
            if (preempt) Silence();
            float now = Now;
            for (var c = call; c != null; c = c.Next)
                if (!string.IsNullOrEmpty(c.Clip)) _queue.Add((now + (float)c.Delay, c.Clip));
            _queue.Sort((a, b) => a.at.CompareTo(b.at));
        }

        AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>(Folder + name);
            if (c == null) Debug.LogWarning("[Ringside] voice clip missing: " + name);
            _clips[name] = c;
            return c;
        }

        double ClipSeconds(string name)
        {
            var c = Clip(name);
            return c != null ? c.length : 0;
        }

        void Update()
        {
            if (_src == null) return;
            if (_queue.Count > 0 && !_src.isPlaying && _queue[0].at <= Now)
            {
                var clip = Clip(_queue[0].clip);
                _queue.RemoveAt(0);
                if (clip != null && Enabled) { _src.clip = clip; _src.volume = _volume; _src.Play(); }
            }
            bool speaking = _src.isPlaying;
            if (speaking != _ducked)
            {
                _ducked = speaking;
                Music.Duck(speaking ? Balance.VoiceMusicDuck : 1f);
            }
        }
    }
}
