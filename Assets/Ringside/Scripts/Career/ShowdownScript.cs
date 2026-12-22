using System;
using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>Everything the Showdown cutscene needs to know, gathered by CareerManager.ShowdownContextFor.</summary>
    public sealed class ShowdownContext
    {
        public string PlayerName = "";
        public string RivalName = "";
        public string RivalManager = "";
        public string ArenaName = "";
        public string PromotionName = "";
        public string TitleName = "";
        /// <summary>The first career's Showdown is the end of the story (Grant Sterling and Silas Crane); later ones are their own.</summary>
        public bool Story;
        public int Tier;
        public int Seed;
        public bool IsTitleMatch, IsFinalMatch, IsGrudge, PlayerIsChampion;
        /// <summary>Player vs The Rival, before this match.</summary>
        public int H2HWins, H2HLosses;
        public int PlayerWins, PlayerLosses, RivalWins, RivalLosses;
        public int PlayerPopularity, RivalPopularity;
    }

    public enum ShowdownBeatKind { Arena, RivalTaunt, RivalManager, Corner, PlayerReply, FaceOff }

    /// <summary>One beat of the pre-match cutscene: a still with a camera move, plus a card of text.</summary>
    public sealed class ShowdownBeat
    {
        public ShowdownBeatKind Kind;
        /// <summary>Who is speaking (empty for narration / the face-off).</summary>
        public string Speaker = "";
        public string Line = "";
        /// <summary>Small caption above the line (e.g. the venue, or "YOUR CORNER").</summary>
        public string Caption = "";
    }

    public sealed class ShowdownIntro
    {
        public string Title = "THE SHOWDOWN";
        public bool Story;
        public string Subtitle = "";
        public List<ShowdownBeat> Beats = new List<ShowdownBeat>();
        // Face-off card
        public string PlayerName = "", RivalName = "";
        public string PlayerRecord = "", RivalRecord = "";
        public string HeadToHead = "";
        public string Stakes = "";
    }

    public sealed class ShowdownEnding
    {
        public bool Won;
        public string Headline = "";
        public string Speaker = "";
        public string Line = "";
        public string Footer = "";
    }

    /// <summary>
    /// The Showdown's words: a small data-driven bank of lines, one for the end of the story and one for the rivals of
    /// later generations, filled with slots
    /// ({player}, {rival}, {rivalFull}, {manager}, {arena}, {promotion}, {title}). Picks are deterministic from the match seed.
    /// Pure C# (no UnityEngine): the cutscene (UI/ShowdownCutscene.cs) only decides the stills and camera moves.
    /// </summary>
    public static class ShowdownScript
    {
        // ------------------------------------------------------------------ the bank

        static readonly string[] SetupFinal =
        {
            "The farewell run ends here. {arena} is full, and the last name on the card is {rivalFull}.",
            "One last bell. Every seat in {arena} came to see {player} and {rival} settle it.",
        };
        static readonly string[] SetupTitle =
        {
            "The {title} is on the line in {arena}, and so is everything {player} has built.",
            "Years of climbing. One belt. One man in the way: {rivalFull}.",
        };
        static readonly string[] SetupGrudge =
        {
            "{arena}. The heat between {player} and {rival} has been building since the backyard. Tonight it boils over.",
            "No more handshakes. No more near misses. {player} and {rival}, {arena}, finally.",
        };

        static readonly string[] TauntRivalLeads =
        {
            "I've beaten you before, {player}. I'll do it again and you'll thank me for it.",
            "You keep chasing me and I keep winning. That's called a pattern, {player}.",
        };
        static readonly string[] TauntPlayerLeads =
        {
            "You got lucky before, {player}. Luck runs out in a place like this.",
            "Enjoy your record, {player}. Tonight I take it apart one win at a time.",
        };
        static readonly string[] TauntEven =
        {
            "Look at you, {player}. You made it all the way here just to lose to me.",
            "I've waited my whole career for tonight. You were never the plan, {player}. You were the obstacle.",
            "Everybody in {arena} knows how this ends. You're the only one pretending.",
        };

        static readonly string[] ManagerJabs =
        {
            "{manager} straightens a cuff. \"Sign the loss now, {player}. It saves time.\"",
            "{manager} smirks from the aisle. \"{rival} has the contract. You have hope. Hope doesn't pay.\"",
            "\"Nobody climbs without us knowing,\" {manager} says. \"We let you get this far.\"",
        };

        static readonly string[] CornerLines =
        {
            "I'm in the chair, {player}. Same as always.",
            "Look for me when it gets bad. I'll be exactly where I said.",
        };
        static readonly string[] PlayerReplies =
        {
            "I stopped needing anyone's permission a long time ago, {rival}.",
            "You were handed the spotlight, {rival}. I took mine.",
            "Everything I've got, I earned in the ring. Tonight I prove it.",
        };
        static readonly string[] WinLines =
        {
            "{player} looks to ringside before the crowd, before anything. The chair is full.",
            "Every seat in {arena} is empty now. They are all standing.",
        };
        static readonly string[] LossLines =
        {
            "You are at the ropes before the medics are. That's the job.",
            "A loss only means anything if you let it. {player} has been counted out before.",
        };

        // The end of the story: nobody at ringside is here about the match.
        static readonly string[] StorySetupFinal = { "The farewell ends here. Two chairs at ringside, and {rival} across the ring." };
        static readonly string[] StorySetupTitle = { "The {title} is on the line in {arena}. Nobody at ringside is here for the belt." };
        static readonly string[] StorySetupGrudge = { "{arena}. The same kind of night. This time, somebody is in the chair." };
        static readonly string[] StoryTauntRivalLeads = { "I've beaten you before, {player}. I can do it again. I'm fine. I'm fine." };
        static readonly string[] StoryTauntPlayerLeads = { "So you've beaten me before. I'm still standing, aren't I?" };
        static readonly string[] StoryTauntEven = { "Don't go easy on me, {player}. He'll know. He always knows." };
        static readonly string[] StoryManager = { "They have already paid, Grant. One more match, and then you can rest." };
        static readonly string[] StoryCorner = { "I'm in the chair. I'm not going anywhere." };
        static readonly string[] StoryReply = { "I'm not here to beat you, Grant. I'm here to take you home." };

        static readonly string[] WinRivalLines =
        {
            "{rival} stares at the lights. \"This isn't over,\" he mutters, to nobody.",
            "{rival} rolls out of the ring and won't look at anyone. {manager} is already on the phone.",
        };
        static readonly string[] LossRivalLines =
        {
            "{rival} climbs the turnbuckle and soaks it in. \"I told you, {player}. I always win.\"",
            "{rival} stands over {player}, belt-polishing gesture and all. {manager} nods like it was never in doubt.",
        };

        static readonly string[] WinHeadlines = { "THE RIVAL FALLS", "SHOWDOWN WON", "IT'S YOUR NIGHT" };
        static readonly string[] LossHeadlines = { "{RIVAL} STANDS TALL", "SHOWDOWN LOST", "NOT TONIGHT" };

        // ------------------------------------------------------------------ builders

        public static ShowdownIntro BuildIntro(ShowdownContext c)
        {
            var intro = new ShowdownIntro { PlayerName = c.PlayerName, RivalName = c.RivalName, Story = c.Story };
            intro.Subtitle = Stakes(c);
            intro.Stakes = intro.Subtitle;

            bool story = c.Story;
            string[] setup = c.IsFinalMatch ? (story ? StorySetupFinal : SetupFinal) : c.IsTitleMatch ? (story ? StorySetupTitle : SetupTitle) : story ? StorySetupGrudge : SetupGrudge;
            string[] taunt = c.H2HLosses > c.H2HWins ? (story ? StoryTauntRivalLeads : TauntRivalLeads) : c.H2HWins > c.H2HLosses ? (story ? StoryTauntPlayerLeads : TauntPlayerLeads)
                : story ? StoryTauntEven : TauntEven;

            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.Arena,
                Caption = (string.IsNullOrEmpty(c.PromotionName) ? "" : c.PromotionName.ToUpperInvariant() + "  ·  ") + (c.ArenaName ?? "").ToUpperInvariant(),
                Line = Fill(Pick(setup, c.Seed, 1), c),
            });
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.RivalTaunt, Speaker = c.RivalName, Caption = story ? "THE BOY FROM GREENWICH" : "THE RIVAL",
                Line = Fill(Pick(taunt, c.Seed, 2), c),
            });
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.RivalManager, Speaker = c.RivalManager, Caption = story ? "THE MAN IN THE GOOD SUIT" : "THE MANAGER",
                Line = Fill(Pick(story ? StoryManager : ManagerJabs, c.Seed, 3), c),
            });
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.Corner, Speaker = "YOUR CORNER", Caption = story ? "RINGSIDE" : "YOUR CORNER",
                Line = Fill(Pick(story ? StoryCorner : CornerLines, c.Seed, 4), c),
            });
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.PlayerReply, Speaker = c.PlayerName, Caption = c.PlayerIsChampion ? "THE CHAMPION" : "THE CHALLENGER",
                Line = Fill(Pick(story ? StoryReply : PlayerReplies, c.Seed, 5), c),
            });
            intro.PlayerRecord = Record(c.PlayerWins, c.PlayerLosses);
            intro.RivalRecord = Record(c.RivalWins, c.RivalLosses);
            intro.HeadToHead = c.H2HWins + c.H2HLosses == 0 ? "FIRST MEETING" : "HEAD-TO-HEAD  " + c.H2HWins + "-" + c.H2HLosses;
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.FaceOff, Caption = intro.Stakes, Line = intro.HeadToHead,
            });
            return intro;
        }

        public static ShowdownEnding BuildEnding(ShowdownContext c, bool won)
        {
            var e = new ShowdownEnding { Won = won };
            e.Headline = Fill(Pick(won ? WinHeadlines : LossHeadlines, c.Seed, 6), c);
            e.Speaker = won ? c.PlayerName : c.RivalName;
            e.Line = Fill(Pick(won ? WinLines : LossLines, c.Seed, 7), c);
            e.Footer = Fill(Pick(won ? WinRivalLines : LossRivalLines, c.Seed, 8), c);
            return e;
        }

        /// <summary>The stakes line under the title ("TITLE MATCH · THE FINAL MATCH" ...).</summary>
        public static string Stakes(ShowdownContext c)
        {
            if (c.IsFinalMatch) return c.IsTitleMatch ? "THE FINAL MATCH  ·  " + TitleOrTitle(c) : "THE FINAL MATCH";
            if (c.IsTitleMatch) return c.PlayerIsChampion ? TitleOrTitle(c) + "  ·  DEFENSE" : TitleOrTitle(c);
            return c.IsGrudge ? "GRUDGE MATCH" : "THE SHOWDOWN";
        }

        static string TitleOrTitle(ShowdownContext c) => string.IsNullOrEmpty(c.TitleName) ? "TITLE MATCH" : c.TitleName.ToUpperInvariant();

        // ------------------------------------------------------------------ helpers

        public static string Record(int w, int l) => w + "-" + l;

        /// <summary>The Rival's surname for banter ("\"Golden Boy\" Grant Sterling" becomes "Sterling").</summary>
        public static string ShortName(string full)
        {
            if (string.IsNullOrEmpty(full)) return "";
            int i = full.LastIndexOf(' ');
            return i >= 0 && i < full.Length - 1 ? full.Substring(i + 1) : full;
        }

        /// <summary>Deterministic pick: the same match seed always gives the same cutscene.</summary>
        public static string Pick(string[] bank, int seed, int salt)
        {
            if (bank == null || bank.Length == 0) return "";
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)(salt * 40503 + 17);
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return bank[(int)(h % (uint)bank.Length)];
            }
        }

        public static string Fill(string line, ShowdownContext c)
        {
            if (string.IsNullOrEmpty(line)) return "";
            return line
                .Replace("{rivalFull}", c.RivalName ?? "")
                .Replace("{rival}", ShortName(c.RivalName))
                .Replace("{RIVAL}", ShortName(c.RivalName).ToUpperInvariant())
                .Replace("{player}", c.PlayerName ?? "")
                .Replace("{manager}", c.RivalManager ?? "")
                .Replace("{arena}", string.IsNullOrEmpty(c.ArenaName) ? "the arena" : c.ArenaName)
                .Replace("{promotion}", c.PromotionName ?? "")
                .Replace("{title}", string.IsNullOrEmpty(c.TitleName) ? "title" : c.TitleName);
        }

        // Exposed for tests: every line in the bank (to assert no unfilled slots).
        public static IEnumerable<string> AllLines()
        {
            foreach (var b in new[] { SetupFinal, SetupTitle, SetupGrudge, TauntRivalLeads, TauntPlayerLeads, TauntEven, ManagerJabs, CornerLines, PlayerReplies, WinLines, LossLines,
                WinRivalLines, LossRivalLines, WinHeadlines, LossHeadlines, StorySetupFinal, StorySetupTitle, StorySetupGrudge, StoryTauntRivalLeads, StoryTauntPlayerLeads,
                StoryTauntEven, StoryManager, StoryCorner, StoryReply })
                foreach (var s in b) yield return s;
        }
    }
}
