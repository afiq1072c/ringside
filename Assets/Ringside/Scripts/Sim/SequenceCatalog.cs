using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// A link of the position graph: <see cref="Move"/> is legal from <see cref="From"/> for the man in control of it
    /// (anyone in Neutral) and leaves the pair in <see cref="Leaves"/>, the actor in control (nobody in Neutral).
    /// </summary>
    public sealed class LinkDef
    {
        public MoveDef Move;
        public RingPosition From, Leaves;
        /// <summary>Pick weight per archetype (index = Archetype: Powerhouse, Technician, HighFlyer, Showman).</summary>
        public int[] W;
        /// <summary>Legal in the feeling-out chain (never a big move).</summary>
        public bool Chain;
        /// <summary>Earliest beat it is used in (the forearm and the quick strike only come in the near-fall stretch).</summary>
        public MatchBeat MinBeat;
        public bool Ender => Leaves == RingPosition.Neutral || Leaves == RingPosition.Down;
    }

    /// <summary>
    /// A row of the counter table: the defender cuts <see cref="Against"/> off with <see cref="Counter"/> (a real move with
    /// its own animation), rolled on <see cref="Stat"/>, leaving the pair in <see cref="Leaves"/>.
    /// </summary>
    public sealed class CounterDef
    {
        public MoveDef Against, Counter;
        public MoveStat Stat;
        public RingPosition Leaves;
        /// <summary>The counterer controls <see cref="Leaves"/> (false: the man he countered still does, e.g. a duck under a lariat).</summary>
        public bool CountererControls = true;
        public int[] W;
        public bool Chain;
        public MatchBeat MinBeat;
    }

    /// <summary>One step of a chain recipe: A (or B) attempts <see cref="Move"/>; if <see cref="Counter"/> is set the other man cuts it
    /// off with it, and if <see cref="Counter2"/> is set the first man counters the counter.</summary>
    public sealed class RecipeStep
    {
        public bool AActs;
        public MoveDef Move, Counter, Counter2;
    }

    /// <summary>A named sequence the sim can play whole (docs/sequential_wrestling_research.md, chain recipes).</summary>
    public sealed class RecipeDef
    {
        public int Id;
        public string Name;
        public RingPosition Start;
        /// <summary>Played inside the feeling-out chain (after the lock-up) instead of a regular exchange.</summary>
        public bool Chain;
        public bool Mirror;
        /// <summary>True: A ends the recipe on top (the roll that orients the recipe gives its winner this role).</summary>
        public bool WinnerIsA;
        public MatchBeat[] Beats;
        public RecipeStep[] Steps;
        public bool AllowedIn(MatchBeat b) { foreach (var x in Beats) if (x == b) return true; return false; }
    }

    /// <summary>
    /// The sequence tables: the position graph (which move is legal where and where it leaves the pair), the counter
    /// table, the chain recipes and each wrestler's quick strike. Pure data; MatchSimulator.Sequences.cs plays them.
    /// </summary>
    public static class SequenceCatalog
    {
        const RingPosition N = RingPosition.Neutral, T = RingPosition.Tied, H = RingPosition.Headlock, Wl = RingPosition.Wristlock,
            Bh = RingPosition.Behind, F = RingPosition.FrontFacelock, R = RingPosition.RopeRun, C = RingPosition.Corner, D = RingPosition.Down;

        static LinkDef L(MoveDef m, RingPosition from, RingPosition leaves, int pw, int te, int hf, int sh, bool chain = false, MatchBeat min = MatchBeat.FeelingOut) =>
            new LinkDef { Move = m, From = from, Leaves = leaves, W = new[] { pw, te, hf, sh }, Chain = chain, MinBeat = min };

        static CounterDef K(MoveDef against, MoveDef counter, MoveStat stat, RingPosition leaves, int pw, int te, int hf, int sh,
                            bool chain = false, bool countererControls = true, MatchBeat min = MatchBeat.FeelingOut) =>
            new CounterDef { Against = against, Counter = counter, Stat = stat, Leaves = leaves, W = new[] { pw, te, hf, sh }, Chain = chain,
                             CountererControls = countererControls, MinBeat = min };

        static readonly MoveDef M_Punch = MoveCatalog.Punch, M_Kick = MoveCatalog.Kick, M_Cl = MoveCatalog.Clothesline, M_Gr = MoveCatalog.Grapple,
            M_Slam = MoveCatalog.Slam, M_Dk = MoveCatalog.Dropkick, M_Taunt = MoveCatalog.Taunt, M_Fa = MoveCatalog.Forearm;

        /// <summary>The position graph (move-chain table).</summary>
        public static readonly LinkDef[] Links =
        {
            // ---- Neutral: openers
            L(MoveCatalog.SideHeadlock, N, H, 10, 12, 6, 10),
            L(MoveCatalog.IrishWhip, N, R, 14, 10, 12, 12),
            L(MoveCatalog.CornerWhip, N, C, 9, 5, 5, 9),
            L(MoveCatalog.GutKick, N, F, 8, 10, 8, 10),
            L(MoveCatalog.Waistlock, N, Bh, 4, 10, 6, 4),
            L(M_Punch, N, N, 20, 12, 10, 20),
            L(M_Kick, N, N, 8, 14, 20, 10),
            L(M_Cl, N, D, 18, 8, 6, 16),
            L(M_Dk, N, D, 4, 8, 26, 8),
            L(M_Slam, N, D, 18, 12, 6, 8),
            L(M_Gr, N, N, 10, 20, 8, 8),
            L(M_Taunt, N, N, 5, 3, 5, 16),
            L(M_Fa, N, N, 10, 8, 6, 10, min: MatchBeat.NearFall),
            // ---- Tied (lock-up): the chain
            L(MoveCatalog.SideHeadlock, T, H, 30, 18, 8, 22, chain: true),
            L(MoveCatalog.Wristlock, T, Wl, 8, 34, 16, 8, chain: true),
            L(MoveCatalog.Waistlock, T, Bh, 8, 18, 10, 6, chain: true),
            L(MoveCatalog.IrishWhip, T, R, 16, 8, 10, 14, chain: true),
            L(MoveCatalog.ArmDrag, T, D, 4, 10, 26, 12, chain: true),
            L(MoveCatalog.HipToss, T, D, 8, 12, 20, 14, chain: true),
            // ---- Headlock
            L(MoveCatalog.HeadlockTakeover, H, D, 12, 16, 8, 10, chain: true),
            L(MoveCatalog.Snapmare, H, D, 6, 14, 12, 8, chain: true),
            L(MoveCatalog.IrishWhip, H, R, 18, 12, 14, 16, chain: true),
            L(MoveCatalog.Ddt, H, D, 4, 6, 8, 8),
            // ---- Wristlock
            L(MoveCatalog.ArmWringer, Wl, Wl, 8, 22, 10, 8, chain: true),
            L(MoveCatalog.IrishWhip, Wl, R, 16, 12, 14, 14, chain: true),
            L(MoveCatalog.ArmDrag, Wl, D, 4, 12, 16, 8, chain: true),
            // ---- Behind (rear waistlock)
            L(MoveCatalog.GermanSuplex, Bh, D, 14, 16, 8, 8),
            L(MoveCatalog.Snapmare, Bh, D, 6, 12, 12, 8, chain: true),
            L(M_Slam, Bh, D, 8, 6, 2, 4),
            // ---- Front facelock
            L(MoveCatalog.Ddt, F, D, 8, 14, 14, 14),
            L(M_Slam, F, D, 18, 16, 6, 10),
            L(MoveCatalog.IrishWhip, F, R, 8, 8, 8, 8),
            // ---- Rope run: the hub (the man in control meets the runner)
            L(MoveCatalog.Lariat, R, D, 26, 8, 6, 18, chain: true),
            L(MoveCatalog.HipToss, R, D, 8, 12, 16, 12, chain: true),
            L(MoveCatalog.ArmDrag, R, D, 4, 12, 22, 10, chain: true),
            L(MoveCatalog.Leapfrog, R, R, 2, 8, 16, 8, chain: true),
            L(MoveCatalog.DropDown, R, R, 4, 8, 12, 8, chain: true),
            L(MoveCatalog.DropToeHold, R, D, 4, 16, 10, 6, chain: true),
            L(MoveCatalog.ShoulderBlock, R, D, 18, 6, 4, 10, chain: true),
            L(M_Dk, R, D, 4, 10, 22, 10),
            L(MoveCatalog.Spinebuster, R, D, 18, 4, 2, 6),
            L(MoveCatalog.BackBodyDrop, R, D, 12, 8, 4, 8),
            // ---- Corner
            L(MoveCatalog.CornerChops, C, C, 10, 10, 8, 16),
            L(MoveCatalog.CornerSplash, C, D, 16, 8, 10, 12),
            L(M_Punch, C, C, 8, 4, 4, 8),
            L(MoveCatalog.Superplex, C, D, 5, 4, 3, 6, min: MatchBeat.NearFall),
            // ---- Down (the other man on the mat)
            L(MoveCatalog.Stomp, D, D, 14, 8, 8, 14),
            L(MoveCatalog.ElbowDrop, D, D, 10, 8, 6, 10),
            L(MoveCatalog.Moonsault, D, D, 0, 2, 14, 2),
            L(M_Dk, D, D, 0, 0, 0, 0), // only scripted: he pops up off an arm drag straight into it (recipe 4)
            L(M_Taunt, D, D, 4, 2, 4, 12),
            // ---- the quick strike as an opener (near-fall stretch)
            L(MoveCatalog.Superkick, N, D, 0, 4, 6, 8, min: MatchBeat.NearFall),
        };

        /// <summary>The counter table (attacker's move, the defender's counter, the stat that decides it, where it leaves them).</summary>
        public static readonly CounterDef[] Counters =
        {
            K(MoveCatalog.SideHeadlock, MoveCatalog.PushOff, MoveStat.Power, R, 20, 14, 12, 16, chain: true),
            K(MoveCatalog.SideHeadlock, MoveCatalog.BackSuplex, MoveStat.Power, D, 14, 4, 0, 4),
            K(MoveCatalog.SideHeadlock, MoveCatalog.Headscissors, MoveStat.Speed, N, 0, 8, 18, 4, chain: true),
            K(MoveCatalog.HeadlockTakeover, MoveCatalog.Headscissors, MoveStat.Speed, N, 2, 12, 18, 6, chain: true),
            K(MoveCatalog.HeadlockTakeover, MoveCatalog.PushOff, MoveStat.Power, R, 18, 12, 10, 14, chain: true),
            K(MoveCatalog.Snapmare, MoveCatalog.PushOff, MoveStat.Power, R, 14, 10, 8, 12, chain: true),
            K(MoveCatalog.Snapmare, M_Fa, MoveStat.Toughness, N, 12, 6, 6, 10, chain: true),
            K(MoveCatalog.Wristlock, MoveCatalog.Wristlock, MoveStat.Speed, Wl, 4, 20, 18, 6, chain: true),
            K(MoveCatalog.Wristlock, M_Fa, MoveStat.Toughness, N, 16, 6, 4, 12, chain: true),
            K(MoveCatalog.ArmWringer, MoveCatalog.Wristlock, MoveStat.Speed, Wl, 4, 20, 18, 6, chain: true),
            K(MoveCatalog.ArmWringer, M_Fa, MoveStat.Toughness, N, 16, 6, 4, 12, chain: true),
            K(MoveCatalog.Waistlock, MoveCatalog.Waistlock, MoveStat.Speed, Bh, 4, 20, 10, 6, chain: true),
            K(MoveCatalog.Waistlock, M_Fa, MoveStat.Toughness, N, 14, 8, 8, 12, chain: true),
            K(MoveCatalog.IrishWhip, MoveCatalog.IrishWhip, MoveStat.Power, R, 14, 12, 12, 12, chain: true),
            K(MoveCatalog.CornerWhip, MoveCatalog.CornerWhip, MoveStat.Power, C, 14, 12, 10, 12),
            K(MoveCatalog.CornerSplash, MoveCatalog.BigBoot, MoveStat.Toughness, N, 16, 6, 4, 12),
            K(MoveCatalog.CornerSplash, MoveCatalog.Sidestep, MoveStat.Speed, C, 4, 12, 14, 8),
            K(MoveCatalog.CornerChops, M_Fa, MoveStat.Toughness, N, 12, 8, 6, 12),
            K(MoveCatalog.ShoulderBlock, MoveCatalog.ShoulderBlock, MoveStat.Power, D, 20, 4, 2, 8, chain: true),
            K(MoveCatalog.ShoulderBlock, MoveCatalog.Leapfrog, MoveStat.Speed, R, 2, 10, 16, 8, chain: true, countererControls: false),
            K(MoveCatalog.Lariat, MoveCatalog.Duck, MoveStat.Speed, R, 8, 12, 14, 12, chain: true, countererControls: false),
            K(MoveCatalog.Lariat, MoveCatalog.DropToeHold, MoveStat.Speed, D, 6, 18, 12, 10, chain: true),
            K(MoveCatalog.Lariat, MoveCatalog.Lariat, MoveStat.Power, D, 18, 4, 2, 10, min: MatchBeat.NearFall),
            K(M_Cl, MoveCatalog.Duck, MoveStat.Speed, Bh, 6, 14, 14, 10),
            K(M_Cl, M_Cl, MoveStat.Power, D, 14, 4, 2, 8, min: MatchBeat.NearFall),
            K(MoveCatalog.HipToss, MoveCatalog.ArmDrag, MoveStat.Speed, D, 4, 14, 18, 8, chain: true),
            K(MoveCatalog.HipToss, MoveCatalog.Waistlock, MoveStat.Stamina, Bh, 6, 16, 6, 6, chain: true),
            K(MoveCatalog.ArmDrag, MoveCatalog.ArmDrag, MoveStat.Speed, D, 2, 12, 20, 8, chain: true),
            K(MoveCatalog.ArmDrag, MoveCatalog.Headscissors, MoveStat.Speed, N, 0, 6, 14, 4, chain: true),
            K(MoveCatalog.Leapfrog, MoveCatalog.ArmDrag, MoveStat.Speed, D, 4, 12, 14, 8, chain: true),
            K(MoveCatalog.Leapfrog, MoveCatalog.HipToss, MoveStat.Speed, D, 8, 10, 10, 10, chain: true),
            K(MoveCatalog.DropDown, MoveCatalog.Stomp, MoveStat.Power, D, 12, 8, 6, 12),
            K(MoveCatalog.DropDown, MoveCatalog.Leapfrog, MoveStat.Speed, R, 4, 10, 14, 8, chain: true, countererControls: false),
            K(MoveCatalog.DropToeHold, MoveCatalog.Leapfrog, MoveStat.Speed, D, 4, 12, 18, 10, chain: true),
            K(MoveCatalog.Dropkick, MoveCatalog.Sidestep, MoveStat.Speed, D, 8, 12, 12, 12),
            K(MoveCatalog.Dropkick, MoveCatalog.Spinebuster, MoveStat.Power, D, 14, 2, 0, 4, min: MatchBeat.Heat),
            K(MoveCatalog.Spinebuster, M_Dk, MoveStat.Speed, D, 4, 10, 18, 10),
            K(MoveCatalog.Spinebuster, MoveCatalog.ShoulderBlock, MoveStat.Power, D, 14, 6, 4, 10),
            K(MoveCatalog.BackBodyDrop, MoveCatalog.GutKick, MoveStat.Speed, F, 12, 14, 12, 14),
            K(MoveCatalog.BackBodyDrop, MoveCatalog.DropToeHold, MoveStat.Speed, D, 4, 12, 8, 6, chain: true),
            K(M_Slam, M_Slam, MoveStat.Power, D, 16, 6, 2, 6),
            K(M_Slam, MoveCatalog.Waistlock, MoveStat.Speed, Bh, 4, 12, 16, 8),
            K(M_Slam, MoveCatalog.Cutter, MoveStat.Speed, D, 2, 6, 14, 6, min: MatchBeat.NearFall),
            K(MoveCatalog.Ddt, MoveCatalog.BackBodyDrop, MoveStat.Power, D, 16, 8, 4, 8),
            K(MoveCatalog.Ddt, MoveCatalog.Waistlock, MoveStat.Speed, Bh, 4, 12, 10, 6),
            K(MoveCatalog.GermanSuplex, M_Fa, MoveStat.Toughness, N, 14, 8, 8, 12),
            K(MoveCatalog.GermanSuplex, MoveCatalog.Waistlock, MoveStat.Speed, Bh, 4, 16, 10, 6),
            K(MoveCatalog.BackSuplex, MoveCatalog.Waistlock, MoveStat.Speed, Bh, 4, 14, 12, 6),
            K(MoveCatalog.ElbowDrop, MoveCatalog.Sidestep, MoveStat.Speed, D, 10, 12, 14, 12),
            K(MoveCatalog.Moonsault, MoveCatalog.Sidestep, MoveStat.Speed, D, 12, 12, 12, 12),
            K(MoveCatalog.Stomp, M_Kick, MoveStat.Speed, N, 8, 10, 12, 10),
            K(M_Gr, M_Fa, MoveStat.Toughness, N, 12, 8, 8, 12),
            K(M_Gr, MoveCatalog.Headscissors, MoveStat.Speed, N, 0, 8, 12, 4),
            K(M_Punch, M_Fa, MoveStat.Toughness, N, 14, 8, 6, 14),
            K(M_Punch, MoveCatalog.Waistlock, MoveStat.Speed, Bh, 2, 10, 8, 4),
            K(M_Kick, M_Fa, MoveStat.Toughness, N, 12, 8, 6, 12),
            K(M_Kick, MoveCatalog.DropToeHold, MoveStat.Speed, D, 2, 10, 6, 4),
            K(MoveCatalog.GutKick, M_Fa, MoveStat.Toughness, N, 12, 8, 6, 12),
            K(M_Taunt, M_Cl, MoveStat.Power, D, 14, 8, 6, 10),
            K(M_Taunt, M_Dk, MoveStat.Speed, D, 4, 8, 14, 8),
            K(M_Fa, M_Fa, MoveStat.Toughness, N, 12, 10, 8, 12),
            K(MoveCatalog.Superkick, MoveCatalog.Duck, MoveStat.Speed, Bh, 6, 12, 14, 10),
            K(MoveCatalog.KneeStrike, MoveCatalog.Duck, MoveStat.Speed, Bh, 6, 12, 14, 10),
            K(MoveCatalog.Enzuigiri, MoveCatalog.Duck, MoveStat.Speed, Bh, 6, 12, 14, 10),
            K(MoveCatalog.BigBoot, MoveCatalog.Duck, MoveStat.Speed, Bh, 6, 12, 14, 10),
            K(MoveCatalog.Cutter, MoveCatalog.Sidestep, MoveStat.Speed, N, 8, 10, 10, 10),
            K(MoveCatalog.Headscissors, MoveCatalog.Sidestep, MoveStat.Speed, N, 6, 12, 14, 8, chain: true),
        };

        static RecipeStep A(MoveDef m, MoveDef counter = null, MoveDef counter2 = null) => new RecipeStep { AActs = true, Move = m, Counter = counter, Counter2 = counter2 };
        static RecipeStep B(MoveDef m, MoveDef counter = null, MoveDef counter2 = null) => new RecipeStep { AActs = false, Move = m, Counter = counter, Counter2 = counter2 };

        static readonly MatchBeat[] Early = { MatchBeat.Shine, MatchBeat.Heat }, Mid = { MatchBeat.Shine, MatchBeat.Heat, MatchBeat.NearFall },
            Late = { MatchBeat.NearFall, MatchBeat.Finish }, ChainOnly = { MatchBeat.FeelingOut };

        /// <summary>The chain recipes (ids 1..10 follow the research doc's table; 11 and 12 are their feeling-out versions).</summary>
        public static readonly RecipeDef[] Recipes =
        {
            new RecipeDef { Id = 1, Name = "Headlock, whip, lariat, drop toe hold, dropkick", Start = N, Beats = Mid, WinnerIsA = false, Steps = new[]
                { A(MoveCatalog.SideHeadlock), A(MoveCatalog.IrishWhip), A(MoveCatalog.Lariat, MoveCatalog.DropToeHold), B(MoveCatalog.ElbowDrop) } },
            new RecipeDef { Id = 2, Name = "Headlock, push off, drop-down, leapfrog, arm drag", Start = T, Chain = true, Beats = ChainOnly, WinnerIsA = true, Steps = new[]
                { A(MoveCatalog.SideHeadlock), A(MoveCatalog.HeadlockTakeover, MoveCatalog.PushOff), B(MoveCatalog.DropDown), B(MoveCatalog.Leapfrog), B(MoveCatalog.HipToss, MoveCatalog.ArmDrag) } },
            new RecipeDef { Id = 3, Name = "Wristlock reversals (mirror)", Start = T, Chain = true, Mirror = true, Beats = ChainOnly, WinnerIsA = false, Steps = new[]
                { A(MoveCatalog.Wristlock), A(MoveCatalog.ArmWringer, MoveCatalog.Wristlock), B(MoveCatalog.ArmWringer, MoveCatalog.Wristlock), A(MoveCatalog.ArmWringer, MoveCatalog.Wristlock) } },
            new RecipeDef { Id = 4, Name = "Whip, arm drag, dropkick", Start = N, Beats = Early, WinnerIsA = true, Steps = new[]
                { A(MoveCatalog.IrishWhip), A(MoveCatalog.ArmDrag), A(M_Dk) } },
            new RecipeDef { Id = 5, Name = "Back body drop telegraphed, gut kick, DDT", Start = N, Beats = Mid, WinnerIsA = false, Steps = new[]
                { A(MoveCatalog.IrishWhip), A(MoveCatalog.BackBodyDrop, MoveCatalog.GutKick), B(MoveCatalog.Ddt) } },
            new RecipeDef { Id = 6, Name = "Snapmare into a rest hold", Start = N, Beats = new[] { MatchBeat.Heat }, WinnerIsA = true, Steps = new[]
                { A(MoveCatalog.SideHeadlock), A(MoveCatalog.Snapmare), A(MoveCatalog.ElbowDrop) } },
            new RecipeDef { Id = 7, Name = "Corner chops, corner splash", Start = N, Beats = new[] { MatchBeat.Heat, MatchBeat.NearFall }, WinnerIsA = true, Steps = new[]
                { A(MoveCatalog.CornerWhip), A(MoveCatalog.CornerChops), A(MoveCatalog.CornerChops), A(MoveCatalog.CornerSplash) } },
            new RecipeDef { Id = 8, Name = "German blocked, switch, elbows out, quick strike", Start = N, Beats = Late, WinnerIsA = true, Steps = new[]
                { A(MoveCatalog.Waistlock), A(MoveCatalog.GermanSuplex, MoveCatalog.Waistlock, M_Fa), A(MoveCatalog.Superkick) } },
            new RecipeDef { Id = 9, Name = "Forearm exchange, double lariat (mirror)", Start = N, Mirror = true, Beats = Late, WinnerIsA = false, Steps = new[]
                { A(M_Fa), B(M_Fa), A(M_Fa), B(M_Fa), A(M_Cl, M_Cl) } },
            new RecipeDef { Id = 10, Name = "Ducks the clothesline, German", Start = N, Beats = new[] { MatchBeat.Heat, MatchBeat.NearFall, MatchBeat.Finish }, WinnerIsA = false, Steps = new[]
                { A(M_Cl, MoveCatalog.Duck), B(MoveCatalog.GermanSuplex) } },
            new RecipeDef { Id = 11, Name = "Headlock, whip, lariat, drop toe hold (feeling out)", Start = T, Chain = true, Beats = ChainOnly, WinnerIsA = false, Steps = new[]
                { A(MoveCatalog.SideHeadlock), A(MoveCatalog.IrishWhip), A(MoveCatalog.Lariat, MoveCatalog.DropToeHold) } },
            new RecipeDef { Id = 12, Name = "Whip reversal, leapfrog, hip toss", Start = T, Chain = true, Beats = ChainOnly, WinnerIsA = true, Steps = new[]
                { B(MoveCatalog.IrishWhip, MoveCatalog.IrishWhip), A(MoveCatalog.Leapfrog), A(MoveCatalog.HipToss) } },
        };

        static readonly Dictionary<RingPosition, List<LinkDef>> ByFrom = new Dictionary<RingPosition, List<LinkDef>>();
        static readonly Dictionary<string, List<CounterDef>> ByAgainst = new Dictionary<string, List<CounterDef>>();

        static SequenceCatalog()
        {
            foreach (RingPosition p in Enum.GetValues(typeof(RingPosition))) ByFrom[p] = new List<LinkDef>();
            foreach (var l in Links) ByFrom[l.From].Add(l);
            foreach (var c in Counters)
            {
                if (!ByAgainst.TryGetValue(c.Against.Name, out var list)) ByAgainst[c.Against.Name] = list = new List<CounterDef>();
                list.Add(c);
            }
        }

        /// <summary>Links legal from <paramref name="p"/>.</summary>
        public static List<LinkDef> From(RingPosition p) => ByFrom[p];

        /// <summary>The link for <paramref name="move"/> from <paramref name="p"/> (null = not legal there).</summary>
        public static LinkDef Link(MoveDef move, RingPosition p)
        {
            foreach (var l in ByFrom[p]) if (l.Move == move) return l;
            return null;
        }

        /// <summary>Counter rows for <paramref name="move"/> (empty list when it has none).</summary>
        public static List<CounterDef> CountersFor(MoveDef move) =>
            move != null && ByAgainst.TryGetValue(move.Name, out var l) ? l : Empty;
        static readonly List<CounterDef> Empty = new List<CounterDef>();

        public static CounterDef Counter(MoveDef against, MoveDef counter)
        {
            foreach (var c in CountersFor(against)) if (c.Counter == counter) return c;
            return null;
        }

        public static RecipeDef Recipe(int id)
        {
            foreach (var r in Recipes) if (r.Id == id) return r;
            return null;
        }

        /// <summary>Each wrestler's quick strike (Omega's V-Trigger knee, the superkick): by style, varied by name.</summary>
        public static MoveDef QuickStrikeFor(WrestlerSnapshot w)
        {
            if (w == null) return MoveCatalog.Superkick;
            int h = 0;
            foreach (char ch in w.Name ?? "") h = h * 31 + ch;
            bool alt = (h & 4) != 0;
            switch (w.Archetype)
            {
                case Archetype.Powerhouse: return alt ? MoveCatalog.KneeStrike : MoveCatalog.BigBoot;
                case Archetype.Technician: return alt ? MoveCatalog.KneeStrike : MoveCatalog.Superkick;
                case Archetype.HighFlyer: return alt ? MoveCatalog.Superkick : MoveCatalog.Enzuigiri;
                default: return alt ? MoveCatalog.KneeStrike : MoveCatalog.Superkick;
            }
        }

        /// <summary>True when <paramref name="m"/> is one of the quick strikes.</summary>
        public static bool IsQuickStrike(MoveDef m) =>
            m == MoveCatalog.Superkick || m == MoveCatalog.KneeStrike || m == MoveCatalog.Enzuigiri || m == MoveCatalog.BigBoot;
    }
}
