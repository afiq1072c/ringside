using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Dynamic match audio, wired even with empty clip slots: every clip field is optional; null slots
    /// get a procedural placeholder (noise for the crowd, short tones for stings) so it's audible now.
    /// Crowd volume/pitch follow the sim's crowd channel. Preferred clips come from
    /// Resources/Ringside/Audio (crowd_murmur_loop, crowd_roar_loop, nearfall_gasp, impact_light, impact_heavy,
    /// finisher_sting, bell); the procedural sounds are the fallback. Entrances get a short procedural theme
    /// sting per wrestler (seeded by name) plus a roar scaled by popularity.
    /// </summary>
    public sealed class MatchAudio : MonoBehaviour
    {
        public AudioClip CrowdLoop, NearFallGasp, FinisherSting, TitleFanfare, ImpactThud, HeavyImpact, Bell, CrowdPop;
        /// <summary>Second crowd loop layered in as the crowd heats up (optional).</summary>
        public AudioClip CrowdRoarLoop;

        AudioSource _crowd, _roar, _sfx;
        float _crowdTarget;
        readonly System.Collections.Generic.Dictionary<string, AudioClip> _themes = new System.Collections.Generic.Dictionary<string, AudioClip>();

        static AudioClip Res(string name)
        {
            try { return Resources.Load<AudioClip>("Ringside/Audio/" + name); }
            catch (System.Exception) { return null; }
        }
        const int Rate = 22050;

        public static MatchAudio Ensure(Transform parent)
        {
            var existing = parent.GetComponentInChildren<MatchAudio>();
            if (existing != null) return existing;
            var go = new GameObject("MatchAudio");
            go.transform.SetParent(parent, false);
            return go.AddComponent<MatchAudio>();
        }

        public AudioClip ChairClang, TableCrack, TimeHorn, ClockTick;

        // Effects that repeat (hits, ticks) rotate over a few sources so each can have its own pitch.
        AudioSource[] _varied;
        int _nextVaried;
        readonly System.Collections.Generic.Dictionary<AudioClip, float> _lastPlayed = new System.Collections.Generic.Dictionary<AudioClip, float>();

        void Awake()
        {
            using var timed = Hitch.Time("match audio");
            _crowd = gameObject.AddComponent<AudioSource>();
            _crowd.loop = true; _crowd.playOnAwake = false; _crowd.spatialBlend = 0f; _crowd.volume = 0f;
            _roar = gameObject.AddComponent<AudioSource>();
            _roar.loop = true; _roar.playOnAwake = false; _roar.spatialBlend = 0f; _roar.volume = 0f;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false; _sfx.spatialBlend = 0f;
            // Preferred: the recorded clips in Resources/Ringside/Audio. Fallback: procedural placeholders.
            if (CrowdLoop == null) CrowdLoop = Res("crowd_murmur_loop");
            if (CrowdRoarLoop == null) CrowdRoarLoop = Res("crowd_roar_loop");
            if (NearFallGasp == null) NearFallGasp = Res("nearfall_gasp");
            if (FinisherSting == null) FinisherSting = Res("finisher_sting");
            if (ImpactThud == null) ImpactThud = Res("impact_light");
            if (HeavyImpact == null) HeavyImpact = Res("impact_heavy");
            if (Bell == null) Bell = Res("bell");
            if (CrowdLoop == null) CrowdLoop = MakeCrowd();
            if (NearFallGasp == null) NearFallGasp = MakeGasp();
            if (FinisherSting == null) FinisherSting = MakeTones("FinisherSting", new[] { 440f, 330f, 220f, 165f }, 0.16f, 0.5f, square: true);
            if (TitleFanfare == null) TitleFanfare = MakeTones("TitleFanfare", new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, 0.18f, 0.45f, square: true);
            if (ImpactThud == null) ImpactThud = MakeThud("Impact", 90f, 0.12f, 0.5f);
            if (HeavyImpact == null) HeavyImpact = MakeThud("HeavyImpact", 60f, 0.28f, 0.8f);
            if (Bell == null) Bell = MakeBell();
            if (CrowdPop == null) CrowdPop = MakePop();
            if (ChairClang == null) ChairClang = MakeClang();
            if (TableCrack == null) TableCrack = MakeCrack();
            if (TimeHorn == null) TimeHorn = MakeHorn();
            if (ClockTick == null) ClockTick = MakeThud("ClockTick", 900f, 0.05f, 0.4f);
            _varied = new AudioSource[4];
            for (int i = 0; i < _varied.Length; i++)
            {
                _varied[i] = gameObject.AddComponent<AudioSource>();
                _varied[i].playOnAwake = false; _varied[i].spatialBlend = 0f;
            }
            // Every sound once, silent, while the game starts: the first real use of one froze the match for a moment.
            foreach (var clip in new[] { NearFallGasp, FinisherSting, TitleFanfare, ImpactThud, HeavyImpact, Bell, CrowdPop, ChairClang, TableCrack, TimeHorn, ClockTick })
                if (clip != null) _sfx.PlayOneShot(clip, 0f);
        }

        public void StartCrowd(float intensity01)
        {
            _crowd.clip = CrowdLoop;
            _crowdTarget = intensity01;
            if (!_crowd.isPlaying) _crowd.Play();
            if (CrowdRoarLoop != null)
            {
                _roar.clip = CrowdRoarLoop;
                if (!_roar.isPlaying) _roar.Play();
            }
        }

        public void StopAll()
        {
            _crowd.Stop(); _roar.Stop(); _sfx.Stop();
            foreach (var s in _varied) s.Stop();
            _roarBoost = 0f;
        }

        /// <summary>Crowd channel 0..100.</summary>
        public void SetCrowd(double crowd) => _crowdTarget = Mathf.Clamp01((float)crowd / 100f);

        void Update()
        {
            if (_crowd == null) return;
            float k = 1f - Mathf.Exp(-Balance.CrowdAudioLerpPerSecond * Time.unscaledDeltaTime);
            _crowd.volume = Mathf.Lerp(_crowd.volume, Mathf.Lerp(Balance.CrowdVolumeMin, Balance.CrowdVolumeMax, _crowdTarget) * AudioLevels.Crowd, k);
            _crowd.pitch = Mathf.Lerp(_crowd.pitch, Mathf.Lerp(Balance.CrowdPitchMin, Balance.CrowdPitchMax, _crowdTarget), k);
            if (_roar != null && _roar.clip != null)
            {
                // The roar layer fades in over the top half of the crowd channel (plus any pop).
                float heat = Mathf.Clamp01((_crowdTarget - 0.45f) / 0.55f + _roarBoost);
                float target = heat * Balance.CrowdRoarVolumeMax * AudioLevels.Crowd;
                // A crowd erupts quickly and settles slowly.
                float rate = target > _roar.volume ? Balance.CrowdSwellAttackPerSecond : Balance.CrowdAudioLerpPerSecond;
                _roar.volume = Mathf.Lerp(_roar.volume, target, 1f - Mathf.Exp(-rate * Time.unscaledDeltaTime));
                _roarBoost = Mathf.MoveTowards(_roarBoost, 0f, Time.unscaledDeltaTime * Balance.CrowdSwellFadePerSecond);
            }
        }

        float _roarBoost;

        /// <summary>Entrance roar: swell the roar layer (0..1) for a moment.</summary>
        public void Roar(float strength) => _roarBoost = Mathf.Max(_roarBoost, Mathf.Clamp01(strength) * Balance.EntranceRoarVolume / Mathf.Max(0.01f, Balance.CrowdRoarVolumeMax));

        /// <summary>A short procedural theme sting, unique per wrestler name (cached).</summary>
        public void Theme(string wrestlerName)
        {
            string key = wrestlerName ?? "";
            if (!_themes.TryGetValue(key, out var clip))
            {
                uint h = 2166136261;
                foreach (char ch in key) { h ^= ch; h *= 16777619; }
                float[] scale = { 220f, 247f, 262f, 294f, 330f, 349f, 392f, 440f };
                var notes = new float[6];
                for (int i = 0; i < notes.Length; i++) notes[i] = scale[(h >> (i * 3)) % (uint)scale.Length] * (i == notes.Length - 1 ? 2f : 1f);
                _themes[key] = clip = MakeTones("Theme " + key, notes, 0.14f + ((h >> 20) % 3) * 0.02f, 0.4f, square: (h & 1) == 0);
            }
            Play(clip, Balance.EntranceThemeVolume);
        }

        public void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null && _sfx != null) _sfx.PlayOneShot(clip, volume * AudioLevels.Sfx);
        }

        public void Gasp() => Play(NearFallGasp, Balance.StingVolume);
        public void Sting() { Play(FinisherSting, Balance.StingVolume); Swell(0.6f); }
        public void Fanfare() => Play(TitleFanfare, Balance.StingVolume);
        public void RingBell() => Play(Bell, Balance.StingVolume);

        /// <summary>A big moment: the roar layer swells with a soft burst on top.</summary>
        public void Pop(float strength = 1f)
        {
            Swell(strength);
            PlayVaried(CrowdPop, Balance.CrowdPopVolume * Mathf.Clamp01(strength), AudioLevels.Crowd);
        }

        void Swell(float strength) => _roarBoost = Mathf.Max(_roarBoost, Mathf.Clamp01(strength) * Balance.CrowdSwellStrength);

        public void Impact(bool heavy) => PlayVaried(heavy ? HeavyImpact : ImpactThud, Balance.ImpactVolume);
        public void Chair() => PlayVaried(ChairClang, Balance.WeaponVolume);
        public void Table() { PlayVaried(TableCrack, Balance.WeaponVolume); PlayVaried(HeavyImpact, Balance.ImpactVolume); }
        public void Horn() => Play(TimeHorn, Balance.StingVolume);
        public void Tick() => PlayVaried(ClockTick, Balance.ClockTickVolume);

        /// <summary>One-shot with a little pitch and level change, so a repeated hit never sounds stamped out.</summary>
        void PlayVaried(AudioClip clip, float volume) => PlayVaried(clip, volume, AudioLevels.Sfx);

        void PlayVaried(AudioClip clip, float volume, float bus)
        {
            if (clip == null || _varied == null) return;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(clip, out var last) && now - last < Balance.SfxRepeatGapSeconds) return;
            _lastPlayed[clip] = now;
            var src = _varied[_nextVaried];
            _nextVaried = (_nextVaried + 1) % _varied.Length;
            src.pitch = Random.Range(1f - Balance.SfxPitchJitter, 1f + Balance.SfxPitchJitter);
            src.PlayOneShot(clip, volume * Random.Range(0.85f, 1f) * bus);
        }

        // ------------------------------------------------------------------ procedural placeholders

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeCrowd()
        {
            // 3 s of brown-ish noise with a slow murmur swell; loops seamlessly enough under a volume lerp.
            int n = Rate * 3;
            var d = new float[n];
            var rng = new System.Random(7);
            float brown = 0, pink = 0;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2 - 1);
                brown = Mathf.Clamp(brown + white * 0.02f, -1f, 1f) * 0.998f;
                pink = pink * 0.9f + white * 0.1f;
                float swell = 0.75f + 0.25f * Mathf.Sin(i / (float)n * Mathf.PI * 2f * 3f);
                d[i] = (brown * 2.2f + pink * 0.6f) * 0.5f * swell;
            }
            int fade = Rate / 10;
            for (int i = 0; i < fade; i++) { float t = i / (float)fade; d[i] *= t; d[n - 1 - i] *= t; }
            return Make("CrowdLoop", d);
        }

        static AudioClip MakeGasp()
        {
            int n = (int)(Rate * 0.7f);
            var d = new float[n];
            var rng = new System.Random(3);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f));
                lp = lp * 0.8f + (float)(rng.NextDouble() * 2 - 1) * 0.2f;
                d[i] = lp * env * 1.6f;
            }
            return Make("Gasp", d);
        }

        static AudioClip MakePop()
        {
            int n = (int)(Rate * 0.9f);
            var d = new float[n];
            var rng = new System.Random(11);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float env = Mathf.Min(1f, t * 6f) * Mathf.Exp(-t * 3f) * (1f - t);
                lp = lp * 0.88f + (float)(rng.NextDouble() * 2 - 1) * 0.12f; // low-passed: a crowd, not static
                d[i] = lp * env * 1.6f;
            }
            return Make("CrowdPop", d);
        }

        static AudioClip MakeTones(string name, float[] freqs, float noteSeconds, float amp, bool square)
        {
            int per = (int)(Rate * noteSeconds);
            var d = new float[per * freqs.Length + Rate / 4];
            for (int k = 0; k < freqs.Length; k++)
            {
                for (int i = 0; i < per + Rate / 4 && k * per + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[k] * t);
                    if (square) s = Mathf.Sign(s) * 0.15f + s * 0.85f; // a little bite without the buzz
                    float env = Mathf.Min(1f, i / 200f) * Mathf.Exp(-t * 5f);
                    d[k * per + i] += s * env * amp;
                }
            }
            return Make(name, d);
        }

        static AudioClip MakeThud(string name, float freq, float seconds, float amp)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            var rng = new System.Random(5);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = freq * (1f + 1.5f * Mathf.Exp(-t * 40f));
                float env = Mathf.Exp(-t * (8f / seconds));
                float click = i < 300 ? (float)(rng.NextDouble() * 2 - 1) * (1f - i / 300f) : 0f;
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * env + click * 0.6f) * amp;
            }
            return Make(name, d);
        }

        /// <summary>A steel chair: inharmonic metal ringing over a sharp smack.</summary>
        static AudioClip MakeClang()
        {
            int n = (int)(Rate * 0.6f);
            var d = new float[n];
            var rng = new System.Random(13);
            float[] f = { 211f, 563f, 874f, 1430f, 2210f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float ring = 0f;
                for (int k = 0; k < f.Length; k++) ring += Mathf.Sin(2f * Mathf.PI * f[k] * t) * Mathf.Exp(-t * (7f + 3f * k)) * 0.22f;
                float smack = (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 90f) * 0.5f;
                d[i] = Mathf.Clamp(ring + smack, -1f, 1f) * 0.7f * Mathf.Clamp01(t * 2000f);
            }
            return Make("ChairClang", d);
        }

        /// <summary>A table giving way: a low crunch and a scatter of splintering cracks.</summary>
        static AudioClip MakeCrack()
        {
            int n = (int)(Rate * 0.7f);
            var d = new float[n];
            var rng = new System.Random(17);
            float[] at = { 0f, 0.035f, 0.08f, 0.17f, 0.26f };
            float[] amp = { 0.7f, 0.5f, 0.45f, 0.25f, 0.18f };
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float white = (float)(rng.NextDouble() * 2 - 1);
                lp = lp * 0.7f + white * 0.3f;
                float s = Mathf.Sin(2f * Mathf.PI * 75f * t) * Mathf.Exp(-t * 14f) * 0.5f;
                for (int k = 0; k < at.Length; k++)
                    if (t >= at[k]) s += lp * Mathf.Exp(-(t - at[k]) * 45f) * amp[k] * 1.6f;
                d[i] = Mathf.Clamp(s, -1f, 1f) * 0.8f;
            }
            return Make("TableCrack", d);
        }

        /// <summary>The time-limit horn: two low notes held, rounded off.</summary>
        static AudioClip MakeHorn()
        {
            const float len = 1.3f;
            int n = (int)(Rate * len);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0f;
                for (int h = 1; h <= 5; h++) s += (Mathf.Sin(2f * Mathf.PI * 233f * h * t) + Mathf.Sin(2f * Mathf.PI * 294f * h * t)) / (h * h);
                d[i] = s * 0.25f * Mathf.Clamp01(t * 30f) * Mathf.Clamp01((len - t) * 5f);
            }
            return Make("TimeHorn", d);
        }

        static AudioClip MakeBell()
        {
            int n = (int)(Rate * 1.4f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 3.5f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1770f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 2950f * t) * 0.15f) * env * 0.6f;
            }
            return Make("Bell", d);
        }
    }
}
