using System;
using System.Collections.Generic;

namespace Ringside.Sim.Commentary
{
    /// <summary>
    /// Some lines say something about the match beyond the move just seen: that it turned, that it is fast, that it is late.
    /// This file lists those lines and follows the match closely enough to know when each is true. A line whose claim is
    /// false right now is passed over; every pool also has plenty of lines that are always true.
    /// </summary>
    public sealed partial class CommentaryBank
    {
        [Flags]
        internal enum Claim
        {
            None = 0,
            /// <summary>{a} takes over: false for someone already on top, and in a match nobody is turning.</summary>
            Turn = 1,
            /// <summary>The same about {d}.</summary>
            TurnTarget = 2,
            /// <summary>{a} was losing until now.</summary>
            Behind = 4,
            /// <summary>{a} is on top.</summary>
            OnTop = 8,
            /// <summary>The two are going fast.</summary>
            Fast = 16,
            /// <summary>The two are taking their time.</summary>
            Slow = 32,
            /// <summary>The match is in its second half.</summary>
            Late = 64,
            /// <summary>The match is young.</summary>
            Early = 128,
            /// <summary>{d} has taken a beating.</summary>
            Worn = 256,
            /// <summary>{a} has not.</summary>
            Fresh = 512,
            /// <summary>These two have met before.</summary>
            Met = 1024,
            /// <summary>There is a building around the ring, with rows of seats.</summary>
            Indoors = 2048,
            /// <summary>A name and a crowd: the national companies and up.</summary>
            BigTime = 4096,
            /// <summary>Something is riding on this match.</summary>
            BigMatch = 8192,
            /// <summary>Nobody is far ahead.</summary>
            Even = 16384,
        }

        /// <summary>What a line claims: the pool it is in ("" = any), words from it, and what must be true.</summary>
        internal static readonly (string Pool, string Words, Claim Needs)[] Claims =
        {
            // ---- it turns
            ("counter", "turns it around", Claim.Turn), ("counter", "momentum shifts", Claim.Turn), ("counter.plain", "takes over", Claim.Turn),
            ("seq.counter", "turns it around", Claim.Turn), ("chain.reversal", "turns it around", Claim.Turn), ("chain.reversal", "takes control", Claim.Turn),
            ("reversal", "takes over", Claim.Turn), ("reversal", "flips the script", Claim.Turn),
            ("reversal.plain", "upper hand", Claim.Turn), ("reversal.plain", "in control", Claim.Turn), ("reversal.plain", "is on top", Claim.Turn), ("reversal.plain", "all belongs to", Claim.Turn),
            ("outside.reversal", "turns it around", Claim.TurnTarget), ("outside.reversal", "Turned around", Claim.TurnTarget), ("outside.apron", "turning point", Claim.Turn),
            ("move.big", "taking over", Claim.Turn), ("move.big", "swings this one", Claim.Turn), ("move.big", "suddenly {d}", Claim.Turn), ("move.big", "change a mood", Claim.Turn),
            ("move.big", "needed that", Claim.Behind), ("move.big", "If this match turns", Claim.Behind),
            ("cutoff", "momentum swings", Claim.Behind), ("cutoff", "where it turns", Claim.Behind), ("cutoff", "fun is over", Claim.Behind), ("cutoff", "good start", Claim.Behind),
            ("cutoff", "easy part", Claim.Behind), ("cutoff", "having fun", Claim.Behind), ("cutoff", "just changed", Claim.Behind), ("cutoff", "changes the mood", Claim.Behind),
            ("cutoff", "just like that", Claim.Turn), ("cutoff", "takes control", Claim.Turn), ("cutoff", "upper hand", Claim.Turn), ("cutoff", "takes the wheel", Claim.Turn),
            ("cutoff.swap", "nearly beaten", Claim.Behind), ("cutoff.swap", "just surviving", Claim.Behind), ("cutoff.swap", "tables have turned", Claim.Behind),
            ("comeback", "deep trouble", Claim.Behind), ("comeback", "tide has turned", Claim.Behind), ("comeback", "turnaround", Claim.Behind), ("comeback", "From the brink", Claim.Behind),
            ("comeback", "had it wrapped up", Claim.Behind), ("comeback", "under control. Had", Claim.Behind), ("comeback", "one-way traffic", Claim.Behind), ("comeback", "out of the hole", Claim.Behind),
            ("comeback", "Momentum shift", Claim.Turn), ("comeback", "on its head", Claim.Turn), ("comeback", "swinging this thing", Claim.Turn), ("comeback", "that turn", Claim.Turn),
            ("comeback", "just leaned", Claim.Turn), ("comeback", "just flipped", Claim.Turn),
            ("comeback", "minutes ago", Claim.Late), ("outside.rollout", "had enough of that", Claim.Behind), ("outside.rollout", "rather face the floor", Claim.Behind),
            // ---- who is on top
            ("move.small", "controlling the pace", Claim.OnTop), ("move.small", "grounded", Claim.OnTop), ("trait.RingGeneral", "controlling the pace", Claim.OnTop),
            ("move.big", "opens up", Claim.OnTop), ("chain.reversal", "for everything so far", Claim.OnTop), ("showoff", "who is in charge", Claim.OnTop), ("showoff", "victory lap", Claim.OnTop),
            ("cutoff.hope", "every time", Claim.OnTop), ("cutoff.hope.later", "has plenty", Claim.OnTop), ("cutoff.hope.latest", "still in charge", Claim.OnTop),
            ("seq.mirror", "upper hand", Claim.Even),
            // ---- the pace
            ("seq.recipe", "pick up the pace", Claim.Fast), ("seq.recipe", "pace quickens", Claim.Fast), ("seq.recipe", "miles an hour", Claim.Fast), ("seq.recipe", "hits the gas", Claim.Fast),
            ("seq.recipe", "get quick", Claim.Fast), ("seq.recipe", "off to the races", Claim.Fast), ("seq.recipe", "tempo", Claim.Fast), ("seq.recipe", "flurry", Claim.Fast),
            ("seq.recipe", "foot race", Claim.Fast), ("seq.recipe", "run this fast", Claim.Fast | Claim.Met), ("seq.recipe", "ropes are singing", Claim.Fast), ("seq.recipe", "keeping up", Claim.Fast),
            ("seq.recipe", "another gear", Claim.Fast), ("seq.recipe", "here is a run", Claim.Fast), ("seq.recipe", "throttle", Claim.Fast), ("seq.recipe", "full speed", Claim.Fast),
            ("seq.recipe", "really moving", Claim.Fast), ("seq.recipe", "to a sprint", Claim.Fast), ("seq.recipe", "You blink", Claim.Fast), ("seq.recipe", "starts the engine", Claim.Fast),
            ("seq.recipe", "Move after move", Claim.Fast), ("land.slam", "spikes the pace", Claim.Fast), ("fireup.latest", "full speed", Claim.Late),
            ("seq.recipe", "no hurry", Claim.Slow), ("seq.recipe", "One hold leads", Claim.Slow), ("seq.recipe", "piece by piece", Claim.Slow), ("seq.recipe", "takes the time", Claim.Slow),
            ("seq.recipe", "grip by grip", Claim.Slow), ("seq.recipe", "Patient work", Claim.Slow),
            // ---- how late it is
            ("signature", "toward the finish", Claim.Late), ("signature", "feel the finish", Claim.Late), ("signature", "finish line", Claim.Late), ("signature", "real danger", Claim.Late | Claim.Worn),
            ("signature", "deep water", Claim.Late), ("trait.RingGeneral", "finish coming", Claim.Late), ("finisher", "all night", Claim.Late), ("finisher", "for last", Claim.Late),
            ("finisher", "All roads", Claim.Late), ("finisher", "out of road", Claim.Late), ("finisher", "said it would come", Claim.Late), ("finisher", "the whole time", Claim.OnTop),
            ("finisher.tease", "too early", Claim.Early), ("nearfall", "needs a miracle", Claim.Late | Claim.Worn), ("nearfall", "everything left", Claim.Late), ("nearfall", "smells the end", Claim.Late),
            ("nearfall", "not moving", Claim.Worn), ("nearfall", "crawls into", Claim.Late), ("move.big", "running on memory", Claim.Worn), ("chain.hold", "pace early", Claim.Early),
            ("hopespot", "every moment counts", Claim.Late), ("fireup.later", "All night", Claim.Late), ("hottag", "all match", Claim.Late), ("hottag", "for minutes", Claim.Late),
            ("cutoff.comeback", "closing stretch", Claim.Late), ("cutoff.comeback.later", "last chapter", Claim.Late), ("cutoff.comeback.latest", "for the ending", Claim.Late),
            ("kickout.one", "not even tired", Claim.Fresh), ("kickout.one", "breathe hard", Claim.Fresh),
            // ---- what these two know of each other
            ("seq.mirror", "know each other", Claim.Met), ("chain.reversal", "each other's game", Claim.Met), ("seq.counter2", "seen this before", Claim.Met),
            ("hopespot.latest", "exact habit", Claim.Met), ("color.rivalry", "last meeting", Claim.Met),
            // ---- where they are, and who they are
            ("land", "cheap seats", Claim.Indoors), ("land.strike", "parking lot", Claim.Indoors), ("move.big", "back row", Claim.Indoors), ("move.big", "whole building", Claim.Indoors),
            ("kickout.close", "this building", Claim.Indoors), ("kickout.close", "cheap seats", Claim.Indoors), ("cutoff.comeback.later", "whole building", Claim.Indoors),
            ("cutoff.comeback.latest", "whole building", Claim.Indoors), ("hopespot", "lift the roof", Claim.Indoors), ("fireup.latest", "ring steps", Claim.Indoors), ("fireup.latest", "every big fight", Claim.BigTime),
            ("move.big", "Big match", Claim.BigMatch), ("trait.Showman", "cameras", Claim.BigTime), ("seq.quick", "camera", Claim.BigTime), ("signature", "on the shirts", Claim.BigTime),
            ("signature", "lot of matches", Claim.BigTime), ("signature", "Vintage", Claim.BigTime), ("signature", "back yard tomorrow", Claim.BigTime), ("finisher", "end a lot of nights", Claim.BigTime),
        };

        static readonly Dictionary<string, Claim> ClaimOf = new Dictionary<string, Claim>();

        /// <summary>Everything this line claims.</summary>
        internal static Claim ClaimsOf(string pool, string line)
        {
            string id = pool + "\n" + line;
            lock (ClaimOf)
            {
                if (ClaimOf.TryGetValue(id, out var known)) return known;
                var needs = Claim.None;
                foreach (var c in Claims)
                    if (c.Pool == pool && line.IndexOf(c.Words, StringComparison.Ordinal) >= 0) needs |= c.Needs;
                return ClaimOf[id] = needs;
            }
        }

        // ---- what the booth has seen

        double _edge, _edgeBefore;      // who has had the better of it lately: above 0 = team A. Before = until this tick
        int _edgeTick = -1;
        bool _late, _hurried, _patient, _oneSided;
        int _holdsLately, _movesLately;

        /// <summary>Follows the match for the claims. Sees every event, before any line of its tick is chosen.</summary>
        void Watch(MatchEvent e)
        {
            if (e.Tick != _edgeTick)
            {
                if (_edgeTick >= 0) _edge *= Math.Pow(Balance.BoothEdgeFade, Math.Max(0, e.Tick - _edgeTick));
                _edgeBefore = _edge; _edgeTick = e.Tick;
            }
            int side = e.Actor < 0 ? 0 : MatchSimulator.TeamOf(e.Actor) == 0 ? 1 : -1;
            switch (e.Type)
            {
                case MatchEventType.Move:
                    var mv = MoveCatalog.ByName(e.MoveName);
                    if (mv == null) break;
                    bool hold = mv.Kind == MoveKind.RestHold || mv.Kind == MoveKind.Chain && e.Recipe == 0;
                    if (_movesLately >= Balance.BoothPaceMoves) { _holdsLately /= 2; _movesLately /= 2; }
                    _movesLately++; if (hold) _holdsLately++;
                    if (e.Hit) _edge += side * (mv.IsBig ? Balance.BoothEdgeBig : Balance.BoothEdgeSmall);
                    break;
                case MatchEventType.Dive: case MatchEventType.BarricadeWhip: case MatchEventType.ApronSpot:
                    _edge += (e.Hit ? side : -side) * Balance.BoothEdgeBig;
                    break;
                case MatchEventType.FireUp: case MatchEventType.Comeback:
                    _late = true; _oneSided = false; Lead(side);
                    break;
                case MatchEventType.CutOff:
                    Lead(side);
                    break;
                case MatchEventType.PhaseChange:
                    if (e.Detail == nameof(Phase.FinishWindow) || e.Detail == nameof(Phase.NearFallWindow)) _late = true;
                    break;
                case MatchEventType.FallStart:
                    _edge = 0;
                    break;
                case MatchEventType.StoryBeat:
                    if (e.Detail == MatchSimulator.BeatSprint) _hurried = true;
                    if (e.Detail == MatchSimulator.BeatClinic) _patient = true;
                    if (e.Detail == MatchSimulator.BeatSquash || e.Detail == MatchSimulator.BeatDomination) _oneSided = true;
                    break;
            }
        }

        void Lead(int side) { if (_edge * side < Balance.BoothEdgeLead) _edge = side * Balance.BoothEdgeLead; }

        /// <summary>What is true at this event, so a line that claims anything else is passed over.</summary>
        internal Claim TrueNow(MatchEvent e, MatchCommentaryContext ctx)
        {
            var cfg = ctx.Config;
            var t = Claim.None;
            int tier = cfg?.Tier ?? 1;
            if (cfg == null || cfg.HasHistory || cfg.RivalryMeter > 0 || cfg.LastWinnerTeam >= 0) t |= Claim.Met;
            if (tier >= 1 && cfg?.Venue != ArenaVenue.Dojo) t |= Claim.Indoors;
            if (tier >= 2) t |= Claim.BigTime;
            if (cfg != null && cfg.Stakes != Stakes.Standard || tier >= 3) t |= Claim.BigMatch;
            if (_edgeTick < 0) return t | (Claim)(-1) & ~(Claim.Met | Claim.Indoors | Claim.BigTime | Claim.BigMatch); // nothing watched: only the place is known

            bool oneSided = _oneSided || ctx.Story == MatchStory.Squash, patient = _patient || ctx.Story == MatchStory.Clinic, hurried = _hurried || ctx.Story == MatchStory.Sprint;
            double edge = e.Actor < 0 ? 0 : MatchSimulator.TeamOf(e.Actor) == 0 ? _edgeBefore : -_edgeBefore;
            if (!oneSided && edge <= Balance.BoothEdgeEven) t |= Claim.Turn;
            if (!oneSided && -edge <= Balance.BoothEdgeEven) t |= Claim.TurnTarget;
            if (edge <= -Balance.BoothEdgeEven) t |= Claim.Behind;
            if (edge >= Balance.BoothEdgeOnTop) t |= Claim.OnTop;
            if (!oneSided && Math.Abs(edge) < Balance.BoothEdgeLead) t |= Claim.Even;
            bool holds = _movesLately > 0 && _holdsLately >= _movesLately * Balance.BoothSlowHoldShare;
            if (hurried || !patient && !holds && e.Tick > Balance.BoothFastFromTick) t |= Claim.Fast; else if (!_late) t |= Claim.Slow;
            t |= _late ? Claim.Late : Claim.Early;
            if (e.Target < 0 || _bigHitsTaken[e.Target] >= Balance.BoothWornHits) t |= Claim.Worn;
            if (e.Actor < 0 || _bigHitsTaken[e.Actor] < Balance.BoothWornHits) t |= Claim.Fresh;
            return t;
        }
    }
}
