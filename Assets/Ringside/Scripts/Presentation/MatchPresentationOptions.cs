using System;
using System.Collections.Generic;
using Ringside.Data;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Presentation
{
    /// <summary>A player intervention recorded at the sim tick it applies on, so "Replay" reproduces the match exactly.</summary>
    [Serializable]
    public sealed class RecordedIntervention
    {
        public int Tick;
        public int Team;
        /// <summary>"PepTalk", "CallFinish" or "Tactics" (same strings the simulator uses).</summary>
        public string Kind = "";
        public int Arg;
    }

    /// <summary>How to present one match. Everything is optional.</summary>
    public sealed class MatchPresentationOptions
    {
        /// <summary>Career slots for commentary (formerChampionLine, returningLine, beenThereLine, history, arena...).</summary>
        public Dictionary<string, string> CommentarySlots = new Dictionary<string, string>();
        /// <summary>What the booth has said in this career (CareerSave.BoothHeard). Null = one shared memory until the game closes.</summary>
        public List<string> BoothHeard;
        public bool Tutorial;
        /// <summary>Average popularity of the wrestlers (0..100) for Match Quality crowd investment.</summary>
        public double AvgPopularity = 50;
        /// <summary>Null = derived from MatchConfig.Stakes (Title).</summary>
        public bool? IsTitle;
        /// <summary>Null = default (Balance.DefaultSpeedStandard / DefaultSpeedBigMatch, both 1x). The career passes the remembered speed bar pick.</summary>
        public float? Speed;
        /// <summary>Which team the player manages (interventions apply to it).</summary>
        public int PlayerTeam = 0;
        /// <summary>Show the results panel at the end (Watch Highlights / Replay / Continue). Continue calls onFinished.</summary>
        public bool ShowResultsPanel = true;
        /// <summary>Looks by slot (0,1 team A; 2,3 team B). Null entries = derived from the name.</summary>
        public WrestlerLook[] Looks = new WrestlerLook[4];
        /// <summary>Interventions to re-apply (Replay). When set, the live intervention buttons are disabled.</summary>
        public List<RecordedIntervention> ReplayInterventions;
        public string ArenaName = "";
        /// <summary>Optional title like "REGIONAL TITLE MATCH" shown at the bell.</summary>
        public string MatchTitle = "";
        /// <summary>Fire Pro-style 480x270 pixel presentation (false = the old box-rig view).</summary>
        public bool PixelArt = true;
        /// <summary>Entrances + walk to the ring before the bell (skippable; highlights never show them).</summary>
        public bool Entrances = true;
        /// <summary>The player's wrestler comes out in the gold robe (bought in the career) and takes it off for the bell.</summary>
        public bool Robe;
        /// <summary>Blood in hardcore matches (the settings screen's switch). Off hides it and its commentary.</summary>
        public bool ShowBlood = BloodPreference;
        /// <summary>The player's blood setting, for screens that build their own options (highlight replays).</summary>
        public static bool BloodPreference = true;
        /// <summary>Optional extra name-card line per slot (e.g. "Record 12-3"). Null entries = popularity line.</summary>
        public string[] EntranceTaglines = new string[4];
        /// <summary>THE SHOWDOWN: the cutscene's song keeps playing through the entrances instead of each wrestler's theme.</summary>
        public bool KeepMusicThroughEntrances;
        /// <summary>The team The Rival walks out for (-1 = none): they get their own song, a cut of afiq's "Before It Has Begun".</summary>
        public int RivalTeam = -1;

        /// <summary>The story at ringside (the chair, the boots, kites in the crowd) and what the booth may say about it. Null = none.</summary>
        public Ringside.Career.StoryCorner StoryCorner;
        public List<string> StoryLines = new List<string>();

        public bool ResolveIsTitle(MatchConfig cfg) => IsTitle ?? cfg.Stakes == Stakes.Title;

        /// <summary>A big match: title, grudge or tournament (about 5:00 to watch instead of 3:00).</summary>
        public bool ResolveIsBig(MatchConfig cfg) => ResolveIsTitle(cfg) || cfg.Stakes == Stakes.Title || cfg.Stakes == Stakes.Grudge ||
                       cfg.Stakes == Stakes.TournamentEarly || cfg.Stakes == Stakes.TournamentLate;

        public float ResolveSpeed(MatchConfig cfg)
        {
            if (Speed.HasValue) return Speed.Value;
            return ResolveIsBig(cfg) ? Balance.DefaultSpeedBigMatch : Balance.DefaultSpeedStandard;
        }

        public MatchPresentationOptions CloneForReplay(List<RecordedIntervention> interventions)
        {
            var o = (MatchPresentationOptions)MemberwiseClone();
            o.ReplayInterventions = interventions != null ? new List<RecordedIntervention>(interventions) : new List<RecordedIntervention>();
            return o;
        }
    }

    /// <summary>What the last presented match produced (save it in the career: seed is in the config, highlights are event indices).</summary>
    public sealed class MatchSummary
    {
        public MatchConfig Config;
        public MatchResult Result;
        public QualityReport Quality;
        public List<int> HighlightIndices = new List<int>();
        public List<RecordedIntervention> Interventions = new List<RecordedIntervention>();
        public MatchPresentationOptions Options;
    }
}
