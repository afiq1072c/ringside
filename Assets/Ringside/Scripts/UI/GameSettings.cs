using System;
using Ringside.Career;
using Ringside.Sim;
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
        /// <summary>Match speed: 1, 2 or 3 (the speed bar's last pick). Older settings (0 = Auto, 4x) are normalized on load.</summary>
        public float MatchSpeed = Balance.DefaultMatchSpeed;
        /// <summary>Bumped when the stored match speed is reset to 1x (the speed bar used to persist its last pick).</summary>
        public int SpeedDefaultVersion;
        public float MasterVolume = Balance.UiDefaultMasterVolume;
        public float CrowdVolume = Balance.UiDefaultCrowdVolume;
        public float MusicVolume = Balance.MusicDefaultVolume;
        /// <summary>Sound effects (match impacts, bells, stings and menu clicks).</summary>
        public float SfxVolume = 1f;
        /// <summary>0 = windowed, 1 = fullscreen (borderless), 2 = not chosen yet (leave the player's default).</summary>
        public int WindowMode = 2;
        public string LastSlot = "";
        /// <summary>Accessibility: screen/modal transitions, confetti, shakes and count-ups become instant.</summary>
        public bool ReduceMotion;
        /// <summary>Click / hover / celebration sounds in the menus.</summary>
        public bool UiSounds = true;
        /// <summary>Boot intro before the title (once per launch).</summary>
        public bool PlayIntro = true;
        /// <summary>Career cutscenes play every time; off: each scene plays once per career.</summary>
        public bool RepeatCutscenes = true;
        /// <summary>"slot:scene" for every career cutscene already watched.</summary>
        public System.Collections.Generic.List<string> SeenCutscenes = new System.Collections.Generic.List<string>();
        /// <summary>Blood in hardcore matches.</summary>
        public bool Blood = true;

        public static GameSettings Load()
        {
            try
            {
                var json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var s = JsonUtility.FromJson<GameSettings>(json);
                    if (s != null)
                    {
                        if (s.SpeedDefaultVersion < 1) { s.MatchSpeed = Balance.DefaultMatchSpeed; s.SpeedDefaultVersion = 1; }
                        s.MatchSpeed = MatchSpeeds.Normalize(s.MatchSpeed);
                        Presentation.MatchPresentationOptions.BloodPreference = s.Blood;
                        return s;
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] Settings unreadable, using defaults: " + e.Message); }
            return new GameSettings();
        }

        public void Save()
        {
            Presentation.MatchPresentationOptions.BloodPreference = Blood;
            if (TestRun.Away) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public float? SpeedOverride => MatchSpeeds.Normalize(MatchSpeed);

        public string SpeedLabel => MatchSpeeds.Label(MatchSpeed);
    }
}
