using System.Collections.Generic;

namespace Ringside.Sim.Commentary
{
    /// <summary>Context for match commentary slots. Presentation fills what it knows; unknown slots render empty.</summary>
    public sealed class MatchCommentaryContext
    {
        public MatchConfig Config;
        public double Crowd;
        public bool Tutorial;
        /// <summary>Optional career slots, e.g. formerChampionLine, returningLine, beenThereLine, history, arena.</summary>
        public Dictionary<string, string> ExtraSlots = new Dictionary<string, string>();
        public string NameOf(int slot)
        {
            if (Config == null) return "";
            var team = slot < 2 ? Config.TeamA : Config.TeamB;
            int i = slot % 2;
            return i < team.Count ? team[i].Name : "";
        }
    }

    /// <summary>
    /// Procedural commentary: templates with slots, 5+ variants per event type, no-repeat-recently.
    /// STUB API: implementation pending.
    /// </summary>
    public sealed class CommentaryBank
    {
        readonly TemplateComposer _composer;
        public CommentaryBank(int seed = 1) { _composer = new TemplateComposer(seed); }
        public TemplateComposer Composer => _composer;

        /// <summary>A line for this sim event, or "" if this event shouldn't be called (keeps the feed readable).</summary>
        public string ForEvent(MatchEvent e, MatchCommentaryContext ctx) => "";

        /// <summary>Career/news beat lines: keys like "career.title_win", "career.fall", "career.comeback", "career.rivalry".</summary>
        public string ForCareer(string key, IDictionary<string, string> slots) => _composer.Compose(key, slots);
    }
}
