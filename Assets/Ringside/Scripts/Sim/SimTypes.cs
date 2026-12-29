using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    public enum Archetype { Powerhouse, Technician, HighFlyer, Showman }

    /// <summary>A named building that overrides the tier's look (view only; crowd and scoring still use Tier).</summary>
    public enum ArenaVenue { ByTier = 0, Dojo, Overseas }

    public enum Trait
    {
        None,
        ComebackKid, GlassCannon, CrowdFavorite, IronWill, Showman, Veteran, Mentor,
        // Veteran pool: only offered on a comeback climb (Milestone 2 gates this).
        OldLion, RingGeneral,
        // Starting-trait picks (new career screen). APPEND ONLY: saves store these as ints.
        BruteForce, Juggernaut, SubmissionSpecialist, CounterWrestler, Daredevil, SpringboardArtist, MicWorker,
    }

    public enum Stakes { Standard, Title, Grudge, TournamentEarly, TournamentLate }

    public enum FinishType
    {
        Pinfall, Submission,
        /// <summary>Iron man: the time ran out and this side had won more falls. APPEND ONLY: saves store these as ints.</summary>
        TimeLimit,
        /// <summary>Rare (MatchSimulator.Irregular.cs): the loser was still on the floor at ten, or hit the winner with a chair.</summary>
        CountOut, Disqualification,
    }

    /// <summary>The rules of the match. APPEND ONLY: bookings and saves may store these as ints.</summary>
    public enum MatchStipulation
    {
        Standard = 0,
        /// <summary>First to win two falls (pinfall or submission). The match goes on after the first.</summary>
        TwoOutOfThreeFalls = 1,
        /// <summary>No disqualification: chairs, a table and blood.</summary>
        Hardcore = 2,
        /// <summary>A fixed time limit; the most falls wins. Level at the limit, the next fall wins.</summary>
        IronMan = 3,
    }

    public enum TagStrategy { StartStrong, SaveHotTag }
    public enum TagFinishChoice { OwnFinisher, DoubleTeam }
    public enum Tactics { Balanced, Aggressive, Defensive }

    /// <summary>The one choice made before the bell. APPEND ONLY: saves store these as ints.</summary>
    public enum GamePlan { None = 0, WorkLeg, StrikeFirst, WearDown, GoForBroke }

    public enum Phase { Opening, Control, Comeback, NearFallWindow, FinishWindow }

    /// <summary>
    /// The beats of a match (docs/match_structure_research.md): feeling out (lock-up chains), shine, heat
    /// (after the CutOff), comeback (after the FireUp), near-fall stretch (after the comeback's cut-off), finish.
    /// Phase is the coarser view Match Quality and the UI read: Opening = FeelingOut + Shine, Control = Heat,
    /// Comeback = Comeback, FinishWindow = NearFall + Finish (NearFallWindow while a near-fall plays out).
    /// </summary>
    public enum MatchBeat { FeelingOut, Shine, Heat, Comeback, NearFall, Finish }

    /// <summary>
    /// Where the pair stands relative to each other during an exchange (docs/sequential_wrestling_research.md): every
    /// move starts from one position and leaves the pair in another, so the next link is picked from the moves legal
    /// there. The "controller" is the man in charge of the position (holding the headlock, meeting the runner, standing
    /// over the downed man); the other is held, running or down.
    /// </summary>
    public enum RingPosition
    {
        /// <summary>Both standing apart, facing.</summary>
        Neutral = 0,
        /// <summary>Collar-and-elbow tie-up.</summary>
        Tied,
        /// <summary>Controller holds the other's head at his side.</summary>
        Headlock,
        /// <summary>Controller has the other's arm twisted.</summary>
        Wristlock,
        /// <summary>Controller has a rear waistlock on the other.</summary>
        Behind,
        /// <summary>The other is bent over in front of the controller (front facelock).</summary>
        FrontFacelock,
        /// <summary>The other is running off the ropes toward the controller (the hub of fast sequences).</summary>
        RopeRun,
        /// <summary>The other has his back to the turnbuckle, the controller in front.</summary>
        Corner,
        /// <summary>The other is on the mat, the controller standing.</summary>
        Down,
    }

    /// <summary>Card position, inferred from the config (MatchBilling.Infer): rations near-falls.</summary>
    public enum MatchBilling { Opener, Standard, MainEvent }

    /// <summary>The body part the heat controller works (picked at the cut-off).</summary>
    public enum BodyPart { None = 0, Arm, Leg, Back, Neck }

    public static class MatchBillingRules
    {
        /// <summary>
        /// Title, grudge and late-tournament matches, career moments and hot rivalries are main events; the
        /// tutorial and plain backyard matches are openers; everything else is a standard undercard match.
        /// </summary>
        public static MatchBilling Infer(MatchConfig c)
        {
            if (c.Stakes == Stakes.Title || c.Stakes == Stakes.Grudge || c.Stakes == Stakes.TournamentLate
                || c.CareerMomentFlag || c.RivalryMeter >= Balance.MainEventRivalryMeter) return MatchBilling.MainEvent;
            if (c.Tutorial || (c.Tier == 0 && c.Stakes == Stakes.Standard)) return MatchBilling.Opener;
            return MatchBilling.Standard;
        }

        /// <summary>Near-falls this match may have: the tier's cap (+1 for a main event), clamped by the billing's cap.</summary>
        public static int NearFallCap(MatchConfig c)
        {
            var billing = Infer(c);
            int tierCap = Balance.TierStyles[c.Tier].NearFallCap + (billing == MatchBilling.MainEvent ? Balance.MainEventNearFallBonus : 0);
            return Math.Min(tierCap, Balance.BillingNearFallCap[(int)billing]);
        }
    }

    /// <summary>
    /// Where a wrestler is standing (Fire Pro-style outside action). Legal wrestlers start InRing;
    /// tag partners waiting in their corner are on the Apron. Pins and submissions only happen with
    /// both wrestlers InRing.
    /// </summary>
    public enum RingLocation { InRing = 0, Apron = 1, Floor = 2 }

    /// <summary>Immutable per-match view of a wrestler. Built from a WrestlerData template + career state.</summary>
    [Serializable]
    public sealed class WrestlerSnapshot
    {
        public string Name = "Wrestler";
        public Archetype Archetype = Archetype.Powerhouse;
        public int Power = 50, Speed = 50, Toughness = 50, Charisma = 50, Stamina = 50;
        public List<Trait> Traits = new List<Trait>();
        public string FinisherName = "Finisher";
        public FinishType FinisherType = FinishType.Pinfall;
        /// <summary>The wrestler's named signature move (display + animation only; "" = SignatureMoves default).</summary>
        public string SignatureName = "";
        public int Popularity = 50;
        /// <summary>Move names this wrestler favors (the moveset picker). Null or empty = the archetype's usual mix.</summary>
        public List<string> Favorites;
        /// <summary>What he goes for when ahead, hurt and late: an index into Habits.Options per Situation. Null = his own way.</summary>
        public int[] Habits;
        /// <summary>Partner chemistry 0..100 (tag matches).</summary>
        public int Chemistry = 50;
        // Narrative traits: surfaced in commentary, never mechanical.
        public string Hometown = "";
        public string Dream = "";
        public string Taunt = "";

        public bool Has(Trait t) => Traits != null && Traits.Contains(t);
        public double StatAverage => (Power + Speed + Toughness + Charisma + Stamina) / 5.0;

        public static WrestlerSnapshot Uniform(string name, int stat, Archetype a = Archetype.Powerhouse) =>
            new WrestlerSnapshot { Name = name, Archetype = a, Power = stat, Speed = stat, Toughness = stat, Charisma = stat, Stamina = stat };
    }

    /// <summary>Everything the simulator needs. Same config + same seed = identical match.</summary>
    [Serializable]
    public sealed class MatchConfig
    {
        public int Tier;                       // 0..3
        public Stakes Stakes = Stakes.Standard;
        public MatchStipulation Stipulation = MatchStipulation.Standard;
        public int RivalryMeter;               // 0..100
        public bool HasHistory;                // past meetings or rivalry (chemistry bonus)
        /// <summary>Hype of an ordinary booking with something riding on it (0 = a plain show).</summary>
        public double Occasion;
        /// <summary>This wrestler stole a show a few weeks ago: tonight can be as good, but nobody makes a fuss of it again so soon.</summary>
        public bool StoleOneLately;
        public bool CareerMomentFlag;          // first title shot, comeback, final match, tier debut, rival returns
        public string CareerMomentLabel = "";
        /// <summary>The last fight of the story: told as an epic, one trip to the floor at most, filmed closer with the house lights down.</summary>
        public bool Showdown;
        public int Seed;
        public List<WrestlerSnapshot> TeamA = new List<WrestlerSnapshot>();
        public List<WrestlerSnapshot> TeamB = new List<WrestlerSnapshot>();
        public TagStrategy[] Strategy = { TagStrategy.StartStrong, TagStrategy.StartStrong };
        public TagFinishChoice[] FinishChoice = { TagFinishChoice.OwnFinisher, TagFinishChoice.OwnFinisher };
        public string ArenaName = "";
        /// <summary>Each side's game plan, picked before the bell. None changes nothing (and costs no rolls).</summary>
        public GamePlan PlanA, PlanB;
        /// <summary>Which building the match view paints.</summary>
        public ArenaVenue Venue;
        /// <summary>Scripted-ish first match: RNG biased toward a team A comeback, forced near-fall at
        /// Balance.TutorialNearFallTick, forced team A finish at Balance.TutorialFinishTick.</summary>
        public bool Tutorial;
        /// <summary>This match may only end by pinfall or submission: no count-out, no disqualification.</summary>
        public bool CleanFinish;
        /// <summary>How the match is told (MatchStories.cs). Plain = the one fixed layout; Auto = chosen for these two tonight.</summary>
        public MatchStory Story;
        /// <summary>What a rematch remembers: the last meeting's story, its winner (-1 = never met) and what won it.</summary>
        public MatchStory LastStoryBetween;
        public int LastWinnerTeam = -1;
        public string LastFinishName = "";
        /// <summary>The story of the last match the audience saw.</summary>
        public MatchStory LastStorySeen;
        /// <summary>Matches of this career so far: the booth keeps some of its lines for later (commentary only).</summary>
        public int CareerMatches;
        /// <summary>The player's body wear going in. Only the corner reads it (CornerTalk).</summary>
        public int OwnWear;

        public bool IsTag => TeamA.Count == 2 && TeamB.Count == 2;

        public static MatchConfig Singles(WrestlerSnapshot a, WrestlerSnapshot b, int tier, int seed, Stakes stakes = Stakes.Standard)
        {
            var c = new MatchConfig { Tier = tier, Seed = seed, Stakes = stakes };
            c.TeamA.Add(a); c.TeamB.Add(b);
            return c;
        }

        public static MatchConfig Tag(WrestlerSnapshot a1, WrestlerSnapshot a2, WrestlerSnapshot b1, WrestlerSnapshot b2, int tier, int seed)
        {
            var c = new MatchConfig { Tier = tier, Seed = seed };
            c.TeamA.Add(a1); c.TeamA.Add(a2); c.TeamB.Add(b1); c.TeamB.Add(b2);
            return c;
        }

        /// <summary>Shallow copy with a different seed (wrestler snapshots are shared; the sim never mutates them).</summary>
        public MatchConfig WithSeed(int seed)
        {
            var c = (MatchConfig)MemberwiseClone();
            c.Seed = seed;
            c.TeamA = new List<WrestlerSnapshot>(TeamA);
            c.TeamB = new List<WrestlerSnapshot>(TeamB);
            c.Strategy = (TagStrategy[])Strategy.Clone();
            c.FinishChoice = (TagFinishChoice[])FinishChoice.Clone();
            return c;
        }

        public void Validate()
        {
            if (Tier < 0 || Tier > 3) throw new ArgumentOutOfRangeException(nameof(Tier));
            bool singles = TeamA.Count == 1 && TeamB.Count == 1;
            if (!singles && !IsTag) throw new ArgumentException("Matches are singles (1v1) or tag (2v2).");
        }
    }

    public enum MatchEventType
    {
        Tick, Interaction, MomentumChange, NearFall, Finisher, Kickout, Tag, HotTag, Pin, Submission,
        MatchEnd, CrowdIntensity, Move, Counter, Reversal, Comeback, Signature, TraitFired, DoubleTeam,
        PhaseChange, Intervention, StreakBreaker,
        // ---- outside-the-ring action (see MatchSimulator outside section / Balance.Outside.cs)
        /// <summary>A wrestler's RingLocation changed. Actor = slot, Value = (int)RingLocation, Detail = why
        /// ("rollout", "follow", "dive", "apron", "return", "tag").</summary>
        LocationChange,
        /// <summary>Actor (just hit by Target's big move) rolls out to the Floor to recover. Starts an outside sequence.</summary>
        RollOut,
        /// <summary>Plancha/tope onto the floor. Actor dives from InRing onto Target (Floor). Hit = connected; a miss is a crash.</summary>
        Dive,
        /// <summary>Strikes on the floor. Hit = Actor won the exchange; miss = Target blocked and fired back.</summary>
        FloorBrawl,
        /// <summary>Actor whips Target into the barricade (fence/guard rail). Hit = landed; miss = reversed.</summary>
        BarricadeWhip,
        /// <summary>Big move on the ring apron (both on the Apron). Hit = landed; miss = reversed.</summary>
        ApronSpot,
        /// <summary>Actor slides back into the ring. Value = the ref's count when they made it.</summary>
        ReturnToRing,
        /// <summary>The referee's count while a legal wrestler is outside. Value = count (1..Balance.OutsideCountMax).
        /// Emitted once per outside tick, before that tick's spot. It reaches Balance.CountOutLimit only when a man is counted
        /// out; Actor is that man and Detail "alone" while he lies there and the other man waits in the ring.</summary>
        RefCount,
        // ---- match structure (docs/match_structure_research.md)
        /// <summary>Control flips: Actor takes over from Target. Detail = why ("shine", "hope spot", "comeback",
        /// "strike exchange"); the shine cut-off also carries the chosen BodyPart. The match's turning beats.</summary>
        CutOff,
        /// <summary>The heat defender (Actor) gets a brief flash of offense. Value = planned ticks (1-3). A CutOff ends it.</summary>
        HopeSpot,
        /// <summary>The heat defender (Actor) fires up: the comeback starts. BodyPart = what they're selling.</summary>
        FireUp,
        /// <summary>In a match with a tease: the first finisher attempt, always blocked or escaped. Actor tried it, Target escaped.
        /// MoveName = finisher name, Detail = "blocked" / "escaped" / "countered".</summary>
        FinisherTease,
        /// <summary>Tier 3 forearm exchange. Detail "start" (Actor starts it) or "won" (Actor won, Target dropped to a knee; Value = forearms traded).</summary>
        StrikeExchange,
        /// <summary>Tier 3: Actor absorbs Target's big move and rises (once per wrestler per match). MoveName = the move no-sold.</summary>
        FightingSpirit,
        // ---- stipulations (MatchSimulator.Falls.cs)
        /// <summary>A fall that does NOT end the match: Actor pinned or submitted Target. MoveName = the finish,
        /// Value = the fall's number (1, 2), Detail = "pinfall" or "submission". The deciding fall is a normal Pin / Submission.</summary>
        Fall,
        /// <summary>The bell for the next fall. Value = the fall's number (2, 3); Actor won the last one, Target lost it.</summary>
        FallStart,
        /// <summary>Hardcore, or a man getting himself disqualified. Detail "chair" (Actor pulls one out, the Chair Shot Move follows on this tick),
        /// "table" (Actor set the table up) or "table broken" (Actor put Target through it).</summary>
        Weapon,
        /// <summary>Hardcore only. Actor is bleeding (Target drew the blood). Value = level 1..3. Always emitted by the
        /// sim; whether it is shown or mentioned is the presentation's setting.</summary>
        Blood,
        /// <summary>Iron man: the limit is up and Actor's side is ahead on falls (the match ends). Value = the winner's falls.</summary>
        TimeLimit,
        /// <summary>Iron man: the limit is up with the falls level. The next fall wins.</summary>
        Overtime,
        /// <summary>Tag only. Actor, the illegal partner, runs in to break up Target's winning pin or hold on his man.
        /// Value = the slot of Target's partner, who goes to cut him off. MoveName = the finish being saved.
        /// Detail = "pin" or "submission" (saved: the match goes on) or "cutoff" (he is stopped: the finish follows).</summary>
        PinSave,
        /// <summary>Actor's side has a game plan. Value = (int)GamePlan, Detail "start" (announced at the bell),
        /// "pays" or "backfires" (each at most once).</summary>
        GamePlan,
        /// <summary>Tag only. Actor, cut off from his corner, gets close to the tag and Target drags him back.
        /// Value = which near-tag of this heat (1, 2).</summary>
        NearTag,
        /// <summary>Actor's stats are telling: Detail "gas" (fresher late, Stamina) or "crowd" (behind and carried
        /// by the people, Charisma). Each at most once a match.</summary>
        StatEdge,
        /// <summary>Iron man: Actor's side is behind with the clock running out and goes all out. Value = falls behind.</summary>
        Urgency,
        /// <summary>Actor is doing what the player told him to: Detail "ahead", "hurt" or "late". Each at most once a match.</summary>
        Habit,
        /// <summary>The match is over: Target was still outside at ten (Actor wins). Follows that tick's RefCount.</summary>
        CountOut,
        /// <summary>The match is over: Target hit Actor with a chair in front of the referee (Actor wins). Follows the Chair Shot.</summary>
        Disqualification,
        // ---- stories (MatchStories.cs, MatchSimulator.Stories.cs)
        /// <summary>What this match has become, said once: Detail = MatchSimulator.Beat... (Actor is the one doing it, Target the other).
        /// "rematch" and "scouted" carry the finish of their last meeting in MoveName. "limb" carries the BodyPart.</summary>
        StoryBeat,
        /// <summary>The one thing nobody saw coming: Detail = MatchSimulator.Surprise... Actor is the one it happens for (doubledown: both
        /// are down, Value = the count they get up at). At most one a match.</summary>
        Surprise,
    }

    public static class MatchEventTypes
    {
        /// <summary>True for the outside-the-ring exchange events (the ones with a Move before them and a tick winner).</summary>
        public static bool IsOutsideSpot(MatchEventType t) =>
            t == MatchEventType.Dive || t == MatchEventType.FloorBrawl || t == MatchEventType.BarricadeWhip || t == MatchEventType.ApronSpot;

        /// <summary>True for any outside-the-ring event (spots, roll-outs, returns, the count, location changes).</summary>
        public static bool IsOutside(MatchEventType t) =>
            IsOutsideSpot(t) || t == MatchEventType.RollOut || t == MatchEventType.ReturnToRing || t == MatchEventType.RefCount || t == MatchEventType.LocationChange;

        /// <summary>The event that ends a match won this way.</summary>
        public static MatchEventType EndOf(FinishType f)
        {
            switch (f)
            {
                case FinishType.Submission: return MatchEventType.Submission;
                case FinishType.TimeLimit: return MatchEventType.TimeLimit;
                case FinishType.CountOut: return MatchEventType.CountOut;
                case FinishType.Disqualification: return MatchEventType.Disqualification;
                default: return MatchEventType.Pin;
            }
        }

        /// <summary>True for the events that end the match (MatchEnd follows each of them).</summary>
        public static bool IsFinish(MatchEventType t) => t == MatchEventType.Pin || t == MatchEventType.Submission || t == MatchEventType.TimeLimit || IsIrregularFinish(t);
        public static bool IsIrregularFinish(MatchEventType t) => t == MatchEventType.CountOut || t == MatchEventType.Disqualification;

        /// <summary>True for the match-structure beat events (cut-offs, hope spots, fire-ups, teases, strike exchanges, fighting spirit).</summary>
        public static bool IsStructure(MatchEventType t) =>
            t == MatchEventType.CutOff || t == MatchEventType.HopeSpot || t == MatchEventType.FireUp || t == MatchEventType.FinisherTease
            || t == MatchEventType.StrikeExchange || t == MatchEventType.FightingSpirit;
    }

    /// <summary>
    /// One entry of the event log. The log is the single source of truth: Match Quality,
    /// highlights, commentary and replays all read it. Flat struct-like class so it serializes cleanly.
    /// </summary>
    [Serializable]
    public sealed class MatchEvent
    {
        public int Index;
        public int Tick;
        public MatchEventType Type;
        /// <summary>Wrestler slot: 0,1 = team A wrestlers; 2,3 = team B wrestlers. -1 = none.</summary>
        public int Actor = -1;
        public int Target = -1;
        public double Value;
        public string MoveName = "";
        public int HitFrame;
        public bool Hit;
        public string Detail = "";
        /// <summary>Where Actor / Target stood when this event was emitted (InRing if no actor/target).
        /// LocationChange/RollOut/ReturnToRing are stamped AFTER the move (the new location).</summary>
        public RingLocation ActorLocation;
        public RingLocation TargetLocation;
        /// <summary>The referee's outside count when this event was emitted (0 = everyone legal is in the ring).</summary>
        public int RefCount;
        /// <summary>The body part this event is about (the heat's target: set on the CutOff that picks it, on the
        /// controller's hits that work it, on the FireUp that sells it and on a submission finish). None otherwise.</summary>
        public BodyPart BodyPart;

        // ---- sequences (docs/sequential_wrestling_research.md). Set on the Move, Counter and Interaction events of
        // an exchange so the presentation can play its links as one flowing sequence. Exchange 0 = not part of one.
        /// <summary>Exchange id (1, 2, 3... in match order; 0 = none).</summary>
        public int Exchange;
        /// <summary>Link index inside the exchange (0 = the opener).</summary>
        public int Link;
        /// <summary>Position the move starts from, and the position it leaves the pair in.</summary>
        public RingPosition From, To;
        /// <summary>Who controls <see cref="To"/> (slot; -1 = nobody, the pair is apart).</summary>
        public int Controller = -1;
        /// <summary>For a counter: the move it cut off ("" = not a counter).</summary>
        public string CounterOf = "";
        /// <summary>Counter depth: 1 = a counter, 2 = a counter of that counter, 3 = ... (0 = the attempted move).</summary>
        public int Depth;
        /// <summary>Chain recipe being played (1..10, Balance.Recipes; 0 = none).</summary>
        public int Recipe;
        /// <summary>Part of a mirror sequence (both men answer the same move the same way).</summary>
        public bool Mirror;
        /// <summary>The exchange comes to a full stop after this link (standoff, knockdown, cover, roll-out).</summary>
        public bool EndsExchange;

        public override string ToString() =>
            $"[{Index}] t{Tick} {Type} a{Actor} t{Target} v{Value:0.##} {MoveName}{(HitFrame > 0 ? "@" + HitFrame : "")} {Detail}{(BodyPart != BodyPart.None ? " [" + BodyPart + "]" : "")}".TrimEnd();
    }

    [Serializable]
    public sealed class MatchResult
    {
        public int WinningTeam;        // 0 = A, 1 = B
        public int WinnerSlot;         // wrestler who scored the fall
        public int LoserSlot;
        public FinishType FinishType;
        /// <summary>What won it: the finisher's or the hold's name, or the big move of a surprise pin.</summary>
        public string FinishName = "";
        /// <summary>Won with a big move instead of the finisher.</summary>
        public bool SurpriseFinish;
        /// <summary>The story this match told, and the surprise that came up in it.</summary>
        public MatchStory Story;
        public MatchSurprise Surprise;
        public int Ticks;
        /// <summary>Falls won by team A and team B. A one-fall match ends 1-0. Iron man can be any score.</summary>
        public int[] Falls = new int[2];
        public double DurationSeconds;
        public bool ForcedFinish;      // hit the 7:00 ceiling (should be rare; logged for tuning)
        /// <summary>Tutorial match ended by its scripted finish (not a ceiling-forced finish).</summary>
        public bool TutorialScripted;
        /// <summary>The sim's selling debt when the match ended (Match Quality recomputes the same value from the log).</summary>
        public double FinalSellingDebt;
        public int Seed;
        public int MaxConsecutiveTicksBySide;
        /// <summary>Outside-the-ring sequences this match (each starts with a RollOut, ends when both legal wrestlers are back in).</summary>
        public int OutsideSequences;
        /// <summary>Highest referee count reached (above Balance.OutsideCountMax only in a count-out).</summary>
        public int MaxRefCount;
        /// <summary>Card position the sim inferred, and the near-fall cap it implies.</summary>
        public MatchBilling Billing;
        public int NearFallCap;
        /// <summary>Structure counters (for tuning logs).</summary>
        public int Chains, HopeSpots, FinisherTeases, StrikeExchanges;
        /// <summary>Sequence counters (for tuning logs and tests): exchanges, links played in them, named counters
        /// (any depth), counters of counters, the deepest counter chain, recipes started / played whole, mirror
        /// sequences, quick-strike counters, finisher attempts blocked or countered, callbacks landed.</summary>
        public int Exchanges, ExchangeLinks, NamedCounters, CounterChains, MaxCounterDepth, RecipesStarted, RecipesCompleted,
                   MirrorSequences, QuickStrikes, FinisherBlocks, Callbacks;
        public List<MatchEvent> Events = new List<MatchEvent>();
        public List<double> CrowdSeries = new List<double>();
        public List<double>[] MomentumSeries = { new List<double>(), new List<double>(), new List<double>(), new List<double>() };
    }
}
