using System;
using Ringside.Presentation;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>
    /// Crowd volume setting without touching the presentation code: MatchAudio plays its public CrowdLoop clip
    /// at a volume driven by the crowd channel, so we swap in a copy of that clip with its samples scaled.
    /// Takes effect from the next match. AUDIO SWAP POINT: with an AudioMixer asset this becomes a mixer group.
    /// </summary>
    public sealed class CrowdVolume
    {
        AudioClip _original, _scaled;
        float _scaledFor = -1f;

        public void Apply(MatchAudio audio, float volume)
        {
            if (audio == null) return;
            volume = Mathf.Clamp01(volume);
            if (_original == null || (audio.CrowdLoop != _original && audio.CrowdLoop != _scaled)) _original = audio.CrowdLoop;
            if (_original == null) return;
            if (Mathf.Approximately(volume, 1f)) { audio.CrowdLoop = _original; return; }
            if (_scaled != null && Mathf.Approximately(_scaledFor, volume)) { audio.CrowdLoop = _scaled; return; }
            try
            {
                var data = new float[_original.samples * _original.channels];
                if (!_original.GetData(data, 0)) return;
                for (int i = 0; i < data.Length; i++) data[i] *= volume;
                if (_scaled != null) UnityEngine.Object.Destroy(_scaled);
                _scaled = AudioClip.Create(_original.name + "_scaled", _original.samples, _original.channels, _original.frequency, false);
                _scaled.SetData(data, 0);
                _scaledFor = volume;
                audio.CrowdLoop = _scaled;
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] Crowd volume not applied: " + e.Message); }
        }
    }
}
