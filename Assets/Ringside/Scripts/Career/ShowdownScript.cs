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
        public ManagerFraming Framing;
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
    /// The Showdown's words: a small data-driven bank of lines per manager framing and per result, filled with slots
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

        static readonly Dictionary<ManagerFraming, string[]> CornerLines = new Dictionary<ManagerFraming, string[]>
        {
            { ManagerFraming.NeverGoodEnough, new[]
                {
                    "You were never good enough. He might be. Tonight we find out.",
                    "Everyone said you'd never make it here. {player} is the proof they were wrong about at least one thing.",
                } },
            { ManagerFraming.LittleBrother, new[]
                {
                    "That's your little brother in there. Stay loud in his corner and don't you dare look away.",
                    "He's your little brother. You'd take every bump for him if you could. You can't. So shout.",
                } },
            { ManagerFraming.PromotersKid, new[]
                {
                    "A promoter's kid with something to prove. Every seat in this building is a vote, and they came for {player}.",
                    "You grew up counting the gate. Tonight {player} is the gate, and the whole house is counting.",
                } },
        };

        static readonly Dictionary<ManagerFraming, string[]> PlayerReplies = new Dictionary<ManagerFraming, string[]>
        {
            { ManagerFraming.NeverGoodEnough, new[]
                {
                    "Good enough? Watch me.",
                    "I stopped needing anyone's permission a long time ago, {rival}.",
                } },
            { ManagerFraming.LittleBrother, new[]
                {
                    "I'm not doing this for the belt. I'm doing it so they see who I am.",
                    "Hear that? That's my family out there. I'm not losing in front of them.",
                } },
            { ManagerFraming.PromotersKid, new[]
                {
                    "Everything I've got, I earned in the ring. Tonight I prove it.",
                    "You were handed the spotlight, {rival}. I took mine.",
                } },
        };

        static readonly Dictionary<ManagerFraming, string[]> WinLines = new Dictionary<ManagerFraming, string[]>
        {
            { ManagerFraming.NeverGoodEnough, new[]
                {
                    "Good enough? {player} was better than that. You knew it before he did.",
                    "Never good enough. Tonight, in front of everyone, {player} was.",
                } },
            { ManagerFraming.LittleBrother, new[]
                {
                    "Your little brother stands in the middle of the ring with the crowd on its feet. You'll remember this forever.",
                    "He looks for you at ringside and finds you. Little brother, big night.",
                } },
            { ManagerFraming.PromotersKid, new[]
                {
                    "The promoter's kid just sold out the building, and won it too. Nobody calls it nepotism now.",
                    "Every doubter who counted the gate has to count this: {player} owns the house.",
                } },
        };

        static readonly Dictionary<ManagerFraming, string[]> LossLines = new Dictionary<ManagerFraming, string[]>
        {
            { ManagerFraming.NeverGoodEnough, new[]
                {
                    "Maybe you weren't good enough. Maybe he wasn't either. Either way, the road doesn't end here.",
                    "A loss only means anything if you let it. {player} has been counted out before.",
                } },
            { ManagerFraming.LittleBrother, new[]
                {
                    "You get to the ring before the medics do. He's still your little brother. That never changes.",
                    "He lost the match, not the family. You help him up the ramp, together.",
                } },
            { ManagerFraming.PromotersKid, new[]
                {
                    "Tonight the house belongs to someone else. The promoter's kid knows how to build a comeback, too.",
                    "Even a sold-out loss pays the bills. More importantly, it teaches what a win never could.",
                } },
        };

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
            var intro = new ShowdownIntro { PlayerName = c.PlayerName, RivalName = c.RivalName };
            intro.Subtitle = Stakes(c);
            intro.Stakes = intro.Subtitle;

            string[] setup = c.IsFinalMatch ? SetupFinal : c.IsTitleMatch ? SetupTitle : SetupGrudge;
            string[] taunt = c.H2HLosses > c.H2HWins ? TauntRivalLeads : c.H2HWins > c.H2HLosses ? TauntPlayerLeads : TauntEven;

            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.Arena,
                Caption = (string.IsNullOrEmpty(c.PromotionName) ? "" : c.PromotionName.ToUpperInvariant() + "  ·  ") + (c.ArenaName ?? "").ToUpperInvariant(),
                Line = Fill(Pick(setup, c.Seed, 1), c),
            });
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.RivalTaunt, Speaker = c.RivalName, Caption = "THE RIVAL",
                Line = Fill(Pick(taunt, c.Seed, 2), c),
            });
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.RivalManager, Speaker = c.RivalManager, Caption = "HIS MANAGER",
                Line = Fill(Pick(ManagerJabs, c.Seed, 3), c),
            });
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.Corner, Speaker = "YOUR CORNER", Caption = "YOUR CORNER",
                Line = Fill(Pick(Lines(CornerLines, c.Framing), c.Seed, 4), c),
            });
            intro.Beats.Add(new ShowdownBeat
            {
                Kind = ShowdownBeatKind.PlayerReply, Speaker = c.PlayerName, Caption = "THE CHALLENGER",
                Line = Fill(Pick(Lines(PlayerReplies, c.Framing), c.Seed, 5), c),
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
            e.Line = Fill(Pick(Lines(won ? WinLines : LossLines, c.Framing), c.Seed, 7), c);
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

        static string[] Lines(Dictionary<ManagerFraming, string[]> bank, ManagerFraming f)
        {
            if (bank.TryGetValue(f, out var l) && l != null && l.Length > 0) return l;
            return bank[ManagerFraming.NeverGoodEnough];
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
            foreach (var b in new[] { SetupFinal, SetupTitle, SetupGrudge, TauntRivalLeads, TauntPlayerLeads, TauntEven, ManagerJabs, WinRivalLines, LossRivalLines, WinHeadlines, LossHeadlines })
                foreach (var s in b) yield return s;
            foreach (var d in new[] { CornerLines, PlayerReplies, WinLines, LossLines })
                foreach (var kv in d) foreach (var s in kv.Value) yield return s;
        }
    }
}
