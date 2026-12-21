using System.Collections.Generic;
using UnityEngine;

namespace Ringside.UI
{
    public enum UiSfx { Click, Hover, Whoosh, Open, Close, Train, Coin, Fanfare, Rumble, Tick }

    /// <summary>
    /// Manager-UI sounds, generated in code (ProceduralAudio-style placeholders). AUDIO SWAP POINT:
    /// drop authored clips in and map them here. One AudioSource, PlayOneShot, volume Balance.UiSfxVolume.
    /// </summary>
    public static class UiSound
    {
        static AudioSource _src;
        static readonly Dictionary<UiSfx, AudioClip> _clips = new Dictionary<UiSfx, AudioClip>();
        static float _lastHover;

        public static void Play(UiSfx s, float volume = 1f)
        {
            var g = GameRoot.Instance;
            if (g != null && g.Settings != null && !g.Settings.UiSounds) return;
            if (s == UiSfx.Hover)
            {
                if (Time.realtimeSinceStartup - _lastHover < 0.06f) return;
                _lastHover = Time.realtimeSinceStartup;
            }
            var src = Source();
            if (src == null) return;
            var clip = Clip(s);
            if (clip != null) src.PlayOneShot(clip, Balance.UiSfxVolume * volume * Ringside.Presentation.AudioLevels.Sfx);
        }

        static AudioSource Source()
        {
            if (_src != null) return _src;
            var root = GameRoot.Instance;
            if (root == null) return null;
            var go = new GameObject("UiSound");
            go.transform.SetParent(root.transform, false);
            _src = go.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.ignoreListenerPause = true;
            return _src;
        }

        static AudioClip Clip(UiSfx s)
        {
            if (_clips.TryGetValue(s, out var c) && c != null) return c;
            switch (s)
            {
                case UiSfx.Click: c = ProceduralAudio.Blip(720f, 0.06f); break;
                case UiSfx.Hover: c = Tone("Hover", new[] { 1320f }, 0.035f, 60f, 0.12f); break;
                case UiSfx.Tick: c = Tone("Tick", new[] { 1760f }, 0.03f, 80f, 0.2f); break;
                case UiSfx.Whoosh: c = Noise("Whoosh", 0.16f, true); break;
                case UiSfx.Open: c = Arp("Open", new[] { 523.25f, 783.99f }, 0.05f, 0.18f); break;
                case UiSfx.Close: c = Arp("Close", new[] { 659.25f, 440f }, 0.05f, 0.16f); break;
                case UiSfx.Train: c = Arp("Train", new[] { 392f, 523.25f, 659.25f, 1046.5f }, 0.06f, 0.42f); break;
                case UiSfx.Coin: c = Arp("Coin", new[] { 987.77f, 1318.5f }, 0.07f, 0.25f); break;
                case UiSfx.Fanfare: c = Arp("Fanfare", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f }, 0.11f, 1.4f); break;
                case UiSfx.Rumble: c = Noise("Rumble", 1.4f, false); break;
            }
            _clips[s] = c;
            return c;
        }

        const int Rate = 44100;

        static AudioClip Tone(string name, float[] freqs, float len, float decay, float gain)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0;
                foreach (var f in freqs) s += Mathf.Sin(2 * Mathf.PI * f * t);
                d[i] = s * Mathf.Exp(-t * decay) * gain;
            }
            return Make(name, d);
        }

        /// <summary>Notes one after another (step seconds apart), each a soft square-ish pluck.</summary>
        static AudioClip Arp(string name, float[] notes, float step, float len)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int from = (int)(k * step * Rate);
                for (int i = from; i < n; i++)
                {
                    float t = (i - from) / (float)Rate;
                    float env = Mathf.Exp(-t * 9f) * Mathf.Clamp01(t * 300f);
                    float ph = 2 * Mathf.PI * notes[k] * t;
                    d[i] += (Mathf.Sin(ph) * 0.6f + Mathf.Sin(ph * 2f) * 0.18f + Mathf.Sin(ph * 3f) * 0.08f) * env * 0.32f;
                }
            }
            return Make(name, d);
        }

        static AudioClip Noise(string name, float len, bool rising)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            var rng = new System.Random(3);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float cutoff = rising ? Mathf.Lerp(0.05f, 0.35f, t) : 0.02f;
                lp += cutoff * ((float)(rng.NextDouble() * 2 - 1) - lp);
                float env = rising ? Mathf.Sin(Mathf.PI * t) : Mathf.Clamp01(t * 8f) * (1f - t);
                float s = lp * env * (rising ? 0.9f : 2.4f);
                if (!rising) s += Mathf.Sin(2 * Mathf.PI * 46f * i / Rate) * env * 0.25f;
                d[i] = s;
            }
            return Make(name, d);
        }

        static AudioClip Make(string name, float[] d)
        {
            var clip = AudioClip.Create("Ui" + name, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
