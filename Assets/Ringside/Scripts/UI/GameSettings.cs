using System;
using Ringside.Career;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>Player settings (not part of a career save): stored as JSON in PlayerPrefs.</summary>
    [Serializable]
    public sealed class GameSettings
    {
        const string Key = "Ringside.Settings.v1";

        /// <summary>Default difficulty for new careers (the current career's difficulty lives in its save).</summary>
        public Difficulty DefaultDifficulty = Difficulty.Standard;
        /// <summary>Default for new careers; the current career's flag lives in its save.</summary>
        public bool DefaultSimpleMode;
        /// <summary>0 = Auto (the director's rules: 2x standard, 1x big matches), else 1, 2 or 4.</summary>
        public float MatchSpeed;
        public float MasterVolume = Balance.UiDefaultMasterVolume;
        public float CrowdVolume = Balance.UiDefaultCrowdVolume;
        public string LastSlot = "";
        /// <summary>Accessibility: screen/modal transitions, confetti, shakes and count-ups become instant.</summary>
        public bool ReduceMotion;
        /// <summary>Click / hover / celebration sounds in the menus.</summary>
        public bool UiSounds = true;
        /// <summary>Boot intro before the title (once per launch).</summary>
        public bool PlayIntro = true;

        public static GameSettings Load()
        {
            try
            {
                var json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var s = JsonUtility.FromJson<GameSettings>(json);
                    if (s != null) return s;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] Settings unreadable, using defaults: " + e.Message); }
            return new GameSettings();
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public float? SpeedOverride => MatchSpeed > 0 ? MatchSpeed : (float?)null;

        public string SpeedLabel => MatchSpeed > 0 ? MatchSpeed.ToString("0") + "x" : "Auto (2x, big matches 1x)";
    }
}
