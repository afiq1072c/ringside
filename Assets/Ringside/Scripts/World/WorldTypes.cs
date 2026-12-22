using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.World
{
    /// <summary>An off-screen wrestler (implied roster, preset, the rival, or a retired legend).</summary>
    [Serializable]
    public sealed class NpcWrestler
    {
        public string Id = "";
        public string TemplateId = "";
        public string Name = "";
        public Archetype Archetype;
        public int Power = 50, Speed = 50, Toughness = 50, Charisma = 50, Stamina = 50;
        public int Age = 28;
        public List<Trait> Traits = new List<Trait>();
        public string Finisher = "Finisher";
        public FinishType FinisherType;
        /// <summary>Named signature move ("" in older saves: filled from the archetype on load).</summary>
        public string Signature = "";
        public string Hometown = "", Dream = "", Fear = "", Taunt = "";
        public int Chemistry = 50;
        public int Tier;
        public string PromotionId = "";
        public int Popularity = 30;
        public int Wins, Losses;
        public int InjuredWeeks;
        public bool Retired;
        /// <summary>A retired player wrestler: appears as a trainer or a one-off rival.</summary>
        public bool IsLegend;
        public bool IsRival;
        public int Legacy;

        public double StatAverage() => (Power + Speed + Toughness + Charisma + Stamina) / 5.0;

        public WrestlerSnapshot ToSnapshot()
        {
            return new WrestlerSnapshot
            {
                Name = Name, Archetype = Archetype, Power = Power, Speed = Speed, Toughness = Toughness, Charisma = Charisma, Stamina = Stamina,
                Traits = new List<Trait>(Traits), FinisherName = Finisher, FinisherType = FinisherType, SignatureName = Signature, Popularity = Popularity,
                Chemistry = Chemistry, Hometown = Hometown, Dream = Dream, Taunt = Taunt,
            };
        }
    }

    [Serializable]
    public sealed class TitleState
    {
        public string Id = "";
        public string Name = "";
        public string PromotionId = "";
        public int Tier;
        public bool IsTag;
        public bool IsTop;
        /// <summary>NPC champion id ("" when vacant or held by the player).</summary>
        public string ChampionId = "";
        public string ChampionName = "";
        public bool ChampionIsPlayer;
        /// <summary>Tag titles: the champion's partner ("" in saves from before it was stored).</summary>
        public string PartnerId = "";
        public int Prestige = Balance.TitlePrestigeStart;
        /// <summary>Set when the last champion lost/relinquished it: next champion starts lower.</summary>
        public bool Vacated;
        public bool Vacant;
        public int ReignStartWeek;
        public int Defenses;
        public int LastTitleMatchWeek;
        public List<string> Contenders = new List<string>();
    }

    [Serializable]
    public sealed class PromotionState
    {
        public string Id = "";
        public string Name = "";
        public int Tier;
        /// <summary>Tier 2 TV ratings 0..100 (sponsors and scrutiny).</summary>
        public int Rating = 50;
        public string LastTournamentWinner = "";
    }

    [Serializable]
    public sealed class NewsItem
    {
        public int Week;
        public int Tier;
        public string Kind = "";
        public string Headline = "";
    }

    public enum MarqueeKind { None, ChampionInjured, TournamentSlotOpens, BigUpset, TitleChange, RivalMoves, Retirement }

    [Serializable]
    public sealed class MarqueeEvent
    {
        public int Week;
        public MarqueeKind Kind;
        public string Headline = "";
        public string PromotionId = "";
        public string TitleId = "";
        public int Tier;
        /// <summary>The marquee event opens something in the player's career (title shot / tournament slot).</summary>
        public bool CrossesIntoCareer;
    }

    /// <summary>The parallel Rival: abstract progression on the same week tick (no full sim).</summary>
    [Serializable]
    public sealed class RivalState
    {
        public string NpcId = "rival";
        public string Name = "";
        public string ManagerName = "";
        public int Tier;
        public double Progress;
        public int Titles;
        public string CurrentTitleId = "";
        public int Climbs;
        public List<int> TierHistory = new List<int>();
    }

    [Serializable]
    public sealed partial class WorldState
    {
        public int Week;
        public List<PromotionState> Promotions = new List<PromotionState>();
        public List<NpcWrestler> Roster = new List<NpcWrestler>();
        public List<TitleState> Titles = new List<TitleState>();
        public List<NewsItem> News = new List<NewsItem>();
        public MarqueeEvent Marquee = new MarqueeEvent();
        public int NextNpcId = 1;
        /// <summary>The player's name, so no generated wrestler shares any part of it.</summary>
        public string PlayerName = "";
    }
}
