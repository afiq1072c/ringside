using System;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// The player's volume levels as the match layer sees them (the manager UI owns the saved settings and mirrors
    /// them in here; the in-match pause menu edits them through <see cref="Changed"/>). Sfx scales every one-shot
    /// effect: match impacts, bells, stings and the menu clicks.
    /// </summary>
    public static class AudioLevels
    {
        public static float Master = 1f, Music = 1f, Sfx = 1f, Crowd = 1f, Voice = 1f;

        /// <summary>Raised by the pause menu after it changed a level (channel name: Master, Music, Sfx, Crowd, Voice).</summary>
        public static event Action<string> Changed;

        public static float Get(string channel)
        {
            switch (channel)
            {
                case "Master": return Master;
                case "Music": return Music;
                case "Sfx": return Sfx;
                case "Crowd": return Crowd;
                default: return Voice;
            }
        }

        public static void Set(string channel, float v)
        {
            v = Mathf.Clamp01(v);
            switch (channel)
            {
                case "Master": Master = v; break;
                case "Music": Music = v; break;
                case "Sfx": Sfx = v; break;
                case "Crowd": Crowd = v; break;
                default: Voice = v; break;
            }
            Changed?.Invoke(channel);
        }
    }
}
