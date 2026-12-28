using System;
using System.Collections.Generic;

namespace Ringside.Sim.Commentary
{
    /// <summary>Context for match commentary slots. Presentation fills what it knows; unknown slots render empty.</summary>
    public sealed class MatchCommentaryContext
    {
        public MatchConfig Config;
        public double Crowd;
        public bool Tutorial;
        /// <summary>How this match is told, when the caller knows: no line may say the opposite of it.</summary>
        public MatchStory Story;
        /// <summary>
        /// Optional career slots, e.g. formerChampionLine, returningLine, beenThereLine, history, arena.
        /// A value may hold variants separated by '|'. Flags "beenThere", "formerChampion" (title name) and
        /// "returning" = "true" make the bank supply its own lines for the matching *Line slot.
        /// </summary>
        public Dictionary<string, string> ExtraSlots = new Dictionary<string, string>();
        /// <summary>This tick's sim move names and the animation each is shown as (a sim "Slam" can be a German suplex on
        /// screen). Set by the presentation so the booth names what is seen; null = the bank's own looser wording.</summary>
        public IDictionary<string, string> ShownAs;

        /// <summary>The sim move that landed this tick and who landed it (null = none did).</summary>
        public string LandedMove;
        public int LandedBy = -1;

        /// <summary>How to say a move ("a German suplex"): the shown animation's label with its article, else the bank's wording.</summary>
        public string WordsFor(string move)
        {
            if (ShownAs == null || string.IsNullOrEmpty(move)) return CommentaryBank.MoveDescription(move);
            string seq = ShownAs.TryGetValue(move, out var s) ? s : move;
            string label = Ringside.Animation.MoveCaptions.Words(seq);
            return label ?? CommentaryBank.MoveDescription(move); // holds, taunts and lock-ups have no label to disagree with
        }

        public string NameOf(int slot)
        {
            if (Config == null) return "";
            var team = slot < 2 ? Config.TeamA : Config.TeamB;
            int i = slot % 2;
            return i < team.Count ? team[i].Name : "";
        }
        public WrestlerSnapshot WrestlerOf(int slot)
        {
            if (Config == null || slot < 0 || slot > 3) return null;
            var team = slot < 2 ? Config.TeamA : Config.TeamB;
            int i = slot % 2;
            return i < team.Count ? team[i] : null;
        }
    }

    /// <summary>
    /// Procedural commentary: templates with slots (composed by TemplateComposer), 5+ variants per
    /// commentated event type, no-repeat-recently, slot variation (crowd nouns by tier, move descriptions,
    /// crowd reactions by intensity). ForEvent is selective (routine small moves are mostly silent);
    /// TickColor always returns a line for quiet ticks, so the feed never goes dead.
    /// One bank per match (it remembers what it has already said). Deterministic for a given seed.
    /// Pure C#.
    /// </summary>
    public sealed partial class CommentaryBank
    {
        readonly TemplateComposer _composer;
        readonly Random _rng;

        // Per-match memory (explicable losses, tutorial beats, crowd cooldown).
        readonly int[] _bigHitsTaken = new int[4];
        readonly int[] _kickouts = new int[4];
        readonly HashSet<long> _finisherKickouts = new HashSet<long>();
        readonly string[] _lastBigMove = { "", "", "", "" };
        int _lastCrowdLineTick = -999;
        double _lastCrowd;
        bool _saidNearFallHelp, _saidFinisherHelp, _saidComebackHelp;
        int _lastComebackSlot = -1, _lastComebackTick = -999;
        string _pendingTag;
        bool _matchOver;
        int _lastReturnLineTick = -999;
        string _surprise; int _surpriseTick = -1;

        /// <summary>This event is part of that surprise (same tick).</summary>
        bool Surprising(string what, MatchEvent e) => _surprise == what && _surpriseTick == e.Tick;

        public CommentaryBank(int seed = 1)
        {
            _composer = new TemplateComposer(seed);
            _rng = new Random(seed * 7919 + 17);
            RegisterMatchTemplates(_composer);
            RegisterFreshLines(_composer);
            RegisterCareerTemplates(_composer);
        }

        public TemplateComposer Composer => _composer;

        /// <summary>Every match-commentary key (event types + color + tutorial). Each has 5+ variants except tutorial beats.</summary>
        public static readonly string[] EventKeys =
        {
            "move.shot", "counter.plain", "reversal.plain", "land", "land.strike", "land.slam", "land.air", "land.chain", "hold", "showoff", "fact.hits", "fact.kickouts", "fact.tally", "fact.even", "fact.streak", "fact.again", "fact.milestone",
            "pin.surprise",
            "move.big", "move.small", "counter", "reversal", "reversal.finisher", "nearfall", "kickout", "kickout.finisher",
            "finisher", "finisher.hold", "pin", "pin.callback", "submission", "fall.pin", "fall.submission", "fall.second", "fall.decider", "fall.iron.pin", "fall.iron.submission", "fall.iron.next", "weapon.chair", "weapon.table", "weapon.tablebreak", "weapon.fetch", "weapon.disarm", "weapon.ontochair", "weapon.finishchair", "weapon.finishtable", "neartag", "neartag.apron", "neartag.referee", "neartag.hold", "blood", "pinsave", "pinsave.cutoff", "timelimit", "overtime", "countout", "disqualified", "weapon.illegal", "outside.alone", "outside.lonereturn", "tag", "hottag", "comeback", "signature", "trait",
            "phase.finish", "crowd.hot", "doubleteam", "intervention.PepTalk", "intervention.CallFinish", "intervention.Tactics", "intervention.Brace", "intervention.WorkPart",
            "color.control", "color.even", "color.behind", "urgency", "fall.iron.next.ahead", "color.crowd", "color.rivalry", "color.narrative", "color.late",
            "outside.rollout", "outside.dive", "outside.dive.miss", "outside.brawl", "outside.barricade", "outside.apron",
            "outside.reversal", "outside.count", "outside.return", "outside.beatcount",
            "chain.lockup", "chain.hold", "chain.takedown", "chain.reversal", "chain.break", "chain.standoff",
            "cutoff", "cutoff.hope", "cutoff.comeback", "cutoff.hottag", "cutoff.falsedawn", "cutoff.swap", "hopespot", "fireup", "finisher.tease",
            "exchange.start", "exchange.forearm", "exchange.won", "fightingspirit", "plan.start", "plan.pays", "plan.backfires", "stat.gas", "stat.crowd", "habit.ahead", "habit.hurt", "habit.late",
            "hopespot.later", "hopespot.latest", "cutoff.hope.later", "cutoff.hope.latest", "fireup.later", "fireup.latest", "cutoff.comeback.later", "cutoff.comeback.latest", "story.holds", "finisher.stolen", "kickout.defiant", "surprise.doubledown", "surprise.stolen", "surprise.limb", "surprise.nine", "surprise.early", "surprise.flash", "story.ambush", "story.rematch", "story.scouted", "story.squash", "story.clinic", "story.sprint", "story.limb", "story.domination", "story.war",
            "nearfall.rollup", "nearfall.one", "kickout.one", "kickout.close",
            "seq.counter", "seq.counter2", "seq.droptoe", "seq.duck", "seq.leapfrog", "seq.pushoff", "seq.headscissors",
            "seq.sidestep", "seq.quick", "seq.callback", "seq.recipe", "seq.mirror",
        };

        /// <summary>
        /// How much the booth wants to call each event type (higher first; 0 = never on its own). MatchCommentator
        /// asks this for any event type it doesn't rank itself, so new sim events get a voice without a renderer change.
        /// </summary>
        public static int Priority(MatchEventType t)
        {
            switch (t)
            {
                case MatchEventType.Fall: return 98;
                case MatchEventType.FallStart: return 72;
                case MatchEventType.TimeLimit: case MatchEventType.CountOut: case MatchEventType.Disqualification: return 100;
                case MatchEventType.Overtime: return 97;
                case MatchEventType.Blood: return 74;
                case MatchEventType.Weapon: return 73;
                case MatchEventType.NearTag: return 72;
                case MatchEventType.Urgency: return 84;
                case MatchEventType.FinisherTease: return 88;
                case MatchEventType.FightingSpirit: return 78;
                case MatchEventType.Surprise: return 95;
                case MatchEventType.StoryBeat: return 79;
                case MatchEventType.FireUp: return 76;
                case MatchEventType.StrikeExchange: return 62;
                case MatchEventType.CutOff: return 58;
                case MatchEventType.HopeSpot: return 52;
                case MatchEventType.GamePlan: return 66;
                case MatchEventType.StatEdge: return 64;
                case MatchEventType.Habit: return 55;
                default: return 0;
            }
        }

        static string PlanPhrase(GamePlan p)
        {
            switch (p)
            {
                case GamePlan.WorkLeg: return "work the leg";
                case GamePlan.StrikeFirst: return "strike early and often";
                case GamePlan.WearDown: return "wear this down";
                case GamePlan.GoForBroke: return "go for broke";
                default: return "wrestle";
            }
        }

        static string WeaponKey(string detail)
        {
            switch (detail)
            {
                case "chair": return "weapon.chair";
                case "table": return "weapon.table";
                case "fetch": return "weapon.fetch";
                case "disarm": return "weapon.disarm";
                case "onto chair": return "weapon.ontochair";
                case "finish chair": return "weapon.finishchair";
                case "finish table": return "weapon.finishtable";
                default: return "weapon.tablebreak";
            }
        }

        static bool IsIronMan(MatchCommentaryContext ctx) => ctx.Config != null && ctx.Config.Stipulation == MatchStipulation.IronMan;

        public static readonly string[] TutorialKeys =
        {
            "tutorial.momentum", "tutorial.nearfall", "tutorial.finisher", "tutorial.comeback", "tutorial.finish",
        };

        public static readonly string[] CareerKeys =
        {
            "career.title_win", "career.title_loss", "career.fall", "career.comeback", "career.rivalry",
            "career.grudge", "career.release", "career.debut",
        };

        // ================================================================== match events

        readonly HashSet<int> _notedHits = new HashSet<int>();

        readonly Dictionary<int, int> _scored = new Dictionary<int, int>(); // tick of each fall -> who scored it

        /// <summary>The team ahead on falls by <paramref name="tick"/> (-1 = level), and the score, leader's first.</summary>
        int Ahead(int tick, out string score)
        {
            int a = 0, b = 0;
            foreach (var f in _scored)
                if (f.Key <= tick) { if (MatchSimulator.TeamOf(f.Value) == 0) a++; else b++; }
            score = Math.Max(a, b) + "-" + Math.Min(a, b);
            return a > b ? 0 : b > a ? 1 : -1;
        }

        /// <summary>Counts a big move that landed, whether or not it gets a line (the loss reason reads these).</summary>
        public void NoteHit(MatchEvent e)
        {
            if (e != null) Watch(e);
            if (e != null && e.Type == MatchEventType.Surprise) { _surprise = e.Detail; _surpriseTick = e.Tick; } // before any line: the other events of that tick are called differently
            if (e != null && e.Type == MatchEventType.Fall && e.Actor >= 0) _scored[e.Tick] = e.Actor;
            if (e == null || e.Type != MatchEventType.Move || !e.Hit || e.Depth > 0 || e.Target < 0) return;
            var mv = MoveCatalog.ByName(e.MoveName);
            if (mv == null || !_notedHits.Add(e.Index)) return;
            CountHit(e, mv);
            if (!mv.IsBig) return;
            if (e.Actor >= 0) _bigHitsBy[e.Actor]++;
            _bigHitsTaken[e.Target]++; _lastBigMove[e.Target] = mv.Name;
        }

        /// <summary>A line for this sim event, or "" if this event shouldn't be called (keeps the feed readable).</summary>
        public string ForEvent(MatchEvent e, MatchCommentaryContext ctx)
        {
            if (e == null || ctx == null) return "";
            // Location bookkeeping is silent and must not flush a held tag line (tags move partners to/from the apron).
            if (e.Type == MatchEventType.LocationChange) return "";
            bool tutorial = ctx.Tutorial || (ctx.Config != null && ctx.Config.Tutorial);
            string line = "";
            switch (e.Type)
            {
                case MatchEventType.Tick:
                    if (tutorial && e.Tick == Balance.TutorialMomentumHintTick) line = Say("tutorial.momentum", e, ctx);
                    break;

                case MatchEventType.Move:
                    if (!e.Hit || e.MoveName == MoveCatalog.FinisherMoveId) break; // misses are called by Counter/Reversal, finishers by Finisher
                    var mv = MoveCatalog.ByName(e.MoveName);
                    if (mv == null) break;
                    if (e.Depth == 0 && (e.Detail == "callback" || (e.Recipe > 0 && e.Exchange != _lastRecipeExchange))) { line = SequenceLine(mv, e, ctx); break; }
                    if (e.Depth > 0) break; // named counters are called on their Counter event
                    if (mv.Kind == MoveKind.Chain) { line = ChainLine(mv, e, ctx); break; }
                    if (mv == MoveCatalog.Forearm) { if (Chance(Balance.CommentaryForearmChance)) line = Say(ctx.ShownAs == null ? "exchange.forearm" : "move.shot", e, ctx); break; }
                    if (mv.IsBig)
                    {
                        NoteHit(e);
                        if (Chance(Balance.CommentaryBigMoveChance)) line = Say("move.big", e, ctx);
                    }
                    else if (Chance(Balance.CommentarySmallMoveChance)) line = Say("move.small", e, ctx);
                    break;

                case MatchEventType.Counter:
                    if (!string.IsNullOrEmpty(e.CounterOf)) { line = NamedCounterLine(e, ctx); break; }
                    if (e.Detail == "chain") { if (Chance(Balance.CommentaryChainReversalChance)) line = Say("chain.reversal", e, ctx); }
                    else if (Chance(Balance.CommentaryCounterChance)) line = Say("counter", e, ctx);
                    break;

                // ---- match structure: cut-offs, hope spots, the fire-up, the tease, Strong Style beats
                case MatchEventType.CutOff:
                    line = Say(e.Detail == "hope spot" ? "cutoff.hope" : e.Detail == "comeback" ? "cutoff.comeback" : e.Detail == "hot tag" ? "cutoff.hottag" : e.Detail == MatchSimulator.CutFalseDawn ? "cutoff.falsedawn" : e.Detail == MatchSimulator.CutTakesOver ? "cutoff.swap" : "cutoff", e, ctx);
                    break;

                // ---- stories and surprises (MatchStories.cs)
                case MatchEventType.StoryBeat:
                    line = Say("story." + e.Detail, e, ctx);
                    break;

                case MatchEventType.Surprise:
                    _surprise = e.Detail; _surpriseTick = e.Tick;
                    if (e.Detail != MatchSimulator.SurpriseAtOne) line = Say("surprise." + e.Detail, e, ctx); // that one is said on the kickout
                    break;

                case MatchEventType.HopeSpot:
                    line = Say("hopespot", e, ctx);
                    break;

                case MatchEventType.FireUp:
                    _lastComebackSlot = e.Actor; _lastComebackTick = e.Tick;
                    line = Say("fireup", e, ctx);
                    break;

                case MatchEventType.FinisherTease:
                    line = Say("finisher.tease", e, ctx);
                    break;

                case MatchEventType.StrikeExchange:
                    line = Say(e.Detail == "won" ? "exchange.won" : "exchange.start", e, ctx);
                    break;

                case MatchEventType.GamePlan:
                    line = Say("plan." + e.Detail, e, ctx);
                    break;

                case MatchEventType.StatEdge:
                    line = Say("stat." + e.Detail, e, ctx);
                    break;

                case MatchEventType.Habit:
                    line = Say("habit." + e.Detail, e, ctx);
                    break;

                case MatchEventType.FightingSpirit:
                    line = Say("fightingspirit", e, ctx);
                    break;

                case MatchEventType.Reversal:
                    if (!string.IsNullOrEmpty(e.CounterOf) && e.Detail != "finisher countered") { line = NamedCounterLine(e, ctx); break; }
                    line = Say(e.Detail == "finisher countered" ? "reversal.finisher" : "reversal", e, ctx);
                    break;

                case MatchEventType.PinSave:
                    line = Say(e.Detail == MatchSimulator.PinSaveCutOff ? "pinsave.cutoff" : "pinsave", e, ctx);
                    break;

                case MatchEventType.NearFall:
                    if (e.Value >= 1) _finisherKickouts.Add(e.Actor * 10L + e.Target);
                    line = Say(e.Detail == Balance.CountOne && !Surprising(MatchSimulator.SurpriseAtOne, e) ? "nearfall.rollup" : e.Detail == Balance.CountOne ? "nearfall.one" : "nearfall", e, ctx);
                    if (tutorial && !_saidNearFallHelp) { _saidNearFallHelp = true; line += " " + Say("tutorial.nearfall", e, ctx); }
                    break;

                case MatchEventType.Kickout:
                    if (e.Actor >= 0) _kickouts[e.Actor]++;
                    line = Say(Surprising(MatchSimulator.SurpriseAtOne, e) ? "kickout.defiant" : e.Value >= 1 ? "kickout.finisher" : e.Detail == Balance.CountOne ? "kickout.one" : e.Detail == Balance.CountClose ? "kickout.close" : "kickout", e, ctx);
                    break;

                case MatchEventType.Finisher:
                    var fw = ctx.WrestlerOf(e.Actor); // any finish that isn't his own is a hold on the part he has worked
                    line = Say(Surprising(MatchSimulator.SurpriseStolen, e) ? "finisher.stolen" : fw != null && (fw.FinisherType == FinishType.Submission || e.MoveName != fw.FinisherName) ? "finisher.hold" : "finisher", e, ctx);
                    if (tutorial && !_saidFinisherHelp) { _saidFinisherHelp = true; line += " " + Say("tutorial.finisher", e, ctx); }
                    break;

                case MatchEventType.Pin:
                case MatchEventType.Submission:
                {
                    bool callback = e.Detail == "callback" || _finisherKickouts.Contains(e.Actor * 10L + e.Target);
                    _matchOver = true;
                    string key = e.Type == MatchEventType.Submission ? "submission" : e.Detail == MatchSimulator.SurprisePin ? "pin.surprise" : callback ? "pin.callback" : "pin";
                    line = Say(key, e, ctx);
                    if (tutorial) line += " " + Say("tutorial.finish", e, ctx);
                    break;
                }

                case MatchEventType.Fall:
                    line = Say((IsIronMan(ctx) ? "fall.iron." : "fall.") + (e.Detail == "submission" ? "submission" : "pin"), e, ctx);
                    break;

                case MatchEventType.FallStart:
                    if (IsIronMan(ctx) && Ahead(e.Tick, out _) >= 0) line = Say("fall.iron.next.ahead", e, ctx);
                    else line = Say(IsIronMan(ctx) ? "fall.iron.next" : (int)e.Value >= 3 ? "fall.decider" : "fall.second", e, ctx);
                    break;

                case MatchEventType.Urgency:
                    line = Say("urgency", e, ctx);
                    break;

                case MatchEventType.TimeLimit:
                    _matchOver = true;
                    line = Say("timelimit", e, ctx);
                    break;

                case MatchEventType.CountOut:
                    _matchOver = true;
                    line = Say("countout", e, ctx);
                    break;

                case MatchEventType.Disqualification:
                    _matchOver = true;
                    line = Say("disqualified", e, ctx);
                    break;

                case MatchEventType.Overtime:
                    line = Say("overtime", e, ctx);
                    break;

                case MatchEventType.NearTag:
                    line = Say(e.Detail == "drag" ? "neartag" : "neartag." + e.Detail, e, ctx);
                    break;

                case MatchEventType.Weapon:
                    line = Say(e.Detail == "chair" && ctx.Config != null && ctx.Config.Stipulation != MatchStipulation.Hardcore ? "weapon.illegal" : WeaponKey(e.Detail), e, ctx);
                    break;

                case MatchEventType.Blood:
                    line = Say("blood", e, ctx);
                    break;

                case MatchEventType.Tag:
                    // Held until the next event of the tick: if it turns out to be a HOT tag, the hot-tag line replaces it.
                    if (Chance(Balance.CommentaryTagChance)) _pendingTag = Say("tag", e, ctx);
                    return "";

                case MatchEventType.HotTag:
                    _pendingTag = null;
                    line = Say("hottag", e, ctx);
                    break;

                case MatchEventType.Comeback:
                    _lastComebackSlot = e.Actor; _lastComebackTick = e.Tick;
                    line = Say("comeback", e, ctx);
                    if (tutorial && !_saidComebackHelp && e.Actor >= 0 && e.Actor < 2) { _saidComebackHelp = true; line += " " + Say("tutorial.comeback", e, ctx); }
                    break;

                case MatchEventType.Signature:
                    line = Say("signature", e, ctx);
                    break;

                case MatchEventType.TraitFired:
                    line = Say(_composer.Has("trait." + e.Detail) && Chance(0.6) ? "trait." + e.Detail : "trait", e, ctx);
                    break;

                case MatchEventType.DoubleTeam:
                    line = Say("doubleteam", e, ctx);
                    break;

                case MatchEventType.PhaseChange:
                    if (e.Detail == nameof(Phase.FinishWindow)) line = Say("phase.finish", e, ctx);
                    break;

                case MatchEventType.Intervention:
                    if (_composer.Has("intervention." + e.Detail)) line = Say("intervention." + e.Detail, e, ctx);
                    break;

                // ---- outside the ring
                case MatchEventType.RollOut:
                    line = Say("outside.rollout", e, ctx);
                    break;

                case MatchEventType.Dive:
                    line = Say(e.Hit ? "outside.dive" : "outside.dive.miss", e, ctx);
                    break;

                case MatchEventType.FloorBrawl:
                    if (e.Hit && Chance(Balance.CommentaryFloorBrawlChance)) line = Say("outside.brawl", e, ctx);
                    break;

                case MatchEventType.BarricadeWhip:
                    line = Say(e.Hit ? "outside.barricade" : "outside.reversal", e, ctx);
                    break;

                case MatchEventType.ApronSpot:
                    line = Say(e.Hit ? "outside.apron" : "outside.reversal", e, ctx);
                    break;

                case MatchEventType.RefCount:
                    if (e.Detail == MatchSimulator.CountedAlone)
                    {
                        if ((int)e.Value == Balance.CommentaryCountCallSecond || (int)e.Value == Balance.OutsideCountMax) line = Say("outside.alone", e, ctx);
                    }
                    else if ((int)e.Value == Balance.CommentaryCountCallFirst || (int)e.Value == Balance.CommentaryCountCallSecond) line = Say("outside.count", e, ctx);
                    break;

                case MatchEventType.ReturnToRing:
                    // Both slide in on the same tick: one line for the pair.
                    if (e.Tick == _lastReturnLineTick) break;
                    _lastReturnLineTick = e.Tick;
                    line = Say(e.Detail == MatchSimulator.CountedAlone ? "outside.lonereturn" : (int)e.Value >= Balance.CommentaryBeatCountFrom ? "outside.beatcount" : "outside.return", e, ctx);
                    break;

                case MatchEventType.CrowdIntensity:
                {
                    double crowd = ctx.Crowd > 0 ? Math.Max(ctx.Crowd, e.Value) : e.Value;
                    bool crossed = crowd >= Balance.CrowdHotThreshold && _lastCrowd < Balance.CrowdHotThreshold;
                    _lastCrowd = crowd;
                    if (crossed && !_matchOver && e.Tick - _lastCrowdLineTick >= Balance.CommentaryCrowdCooldownTicks)
                    {
                        _lastCrowdLineTick = e.Tick;
                        line = Say("crowd.hot", e, ctx, crowd);
                    }
                    break;
                }
            }
            if (!string.IsNullOrEmpty(_pendingTag))
            {
                line = string.IsNullOrEmpty(line) ? _pendingTag : _pendingTag + " " + line;
                _pendingTag = null;
            }
            return line ?? "";
        }

        /// <summary>
        /// A color line for a quiet tick (nothing else was called). Never empty: reads the momentum state,
        /// phase, crowd channel, rivalry and narrative traits.
        /// </summary>
        public string TickColor(MatchSimulator sim, MatchCommentaryContext ctx)
        {
            if (sim == null) return "The action continues.";
            if (ctx == null) ctx = new MatchCommentaryContext { Config = sim.Config, Crowd = sim.CurrentCrowd };
            if (ctx.Config == null) ctx.Config = sim.Config;
            int a = sim.LegalSlot(0), b = sim.LegalSlot(1);
            double ma = sim.Momentum(a), mb = sim.Momentum(b);
            int leader = ma >= mb ? a : b, trailer = leader == a ? b : a;
            var slots = BaseSlots(ctx, ctx.Crowd > 0 ? ctx.Crowd : sim.CurrentCrowd);
            slots["leader"] = ctx.NameOf(leader);
            slots["trailer"] = ctx.NameOf(trailer);
            slots["a"] = ctx.NameOf(a); slots["d"] = ctx.NameOf(b);

            string key;
            var lw = ctx.WrestlerOf(leader);
            if (ctx.Config != null && ctx.Config.RivalryMeter > 0 && Chance(Balance.CommentaryRivalryColorChance)) key = "color.rivalry";
            else if (lw != null && NarrativeSlot(lw, slots) && Chance(Balance.CommentaryNarrativeColorChance)) key = "color.narrative";
            else if (sim.CurrentPhase == Phase.FinishWindow || sim.CurrentTick >= sim.TargetTicks * Balance.FinishWindowStartFraction) key = "color.late";
            else if ((ctx.Crowd > 0 ? ctx.Crowd : sim.CurrentCrowd) >= Balance.CrowdWarmThreshold && Chance(0.35)) key = "color.crowd";
            else if (Math.Abs(ma - mb) >= Balance.ControlLeadThreshold) key = "color.control";
            else key = "color.even";
            // never call it even when the scoreboard says otherwise
            if (key == "color.even" && sim.FallsWon(0) != sim.FallsWon(1))
            {
                int ahead = sim.FallsWon(0) > sim.FallsWon(1) ? 0 : 1;
                slots["leader"] = ctx.NameOf(sim.LegalSlot(ahead)); slots["trailer"] = ctx.NameOf(sim.LegalSlot(1 - ahead));
                slots["score"] = sim.FallsWon(ahead) + "-" + sim.FallsWon(1 - ahead);
                key = "color.behind";
            }
            string line = _composer.Compose(key, slots);
            return string.IsNullOrEmpty(line) ? "The action continues." : line;
        }

        /// <summary>Career/news beat lines: keys like "career.title_win", "career.fall", "career.comeback", "career.rivalry".</summary>
        public string ForCareer(string key, IDictionary<string, string> slots) => _composer.Compose(key, slots);

        // ================================================================== slot filling

        string Say(string key, MatchEvent e, MatchCommentaryContext ctx, double crowdOverride = -1)
        {
            _composer.Opened = (ctx.Config?.CareerMatches ?? 0) / (double)Balance.CommentaryAllOpenMatches;
            return CapitalizeSentences(SayRaw(Later(key, ctx), e, ctx, crowdOverride));
        }

        /// <summary>The lines heard most often have two more pools, opened as a career goes on: half the calls come from the newest one.</summary>
        string Later(string key, MatchCommentaryContext ctx)
        {
            int open = (ctx.Config?.CareerMatches ?? 0) / Balance.CommentaryLaterMatches;
            for (int wave = Math.Min(open, 2); wave > 0; wave--)
                if (_composer.Has(key + LaterKeys[wave - 1]) && _rng.NextDouble() < Balance.CommentaryLaterShare) return key + LaterKeys[wave - 1];
            return key;
        }
        static readonly string[] LaterKeys = { ".later", ".latest" };


        /// <summary>Slot values like "a scoop slam" can open a sentence: capitalize after . ! ? and at the start.</summary>
        public static string CapitalizeSentences(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var chars = s.ToCharArray();
            bool start = true;
            for (int i = 0; i < chars.Length; i++)
            {
                char ch = chars[i];
                if (start && char.IsLetter(ch)) { chars[i] = char.ToUpperInvariant(ch); start = false; }
                else if (ch == '.' && ((i > 0 && chars[i - 1] == '.') || (i + 1 < chars.Length && chars[i + 1] == '.'))) start = false; // an ellipsis
                else if (ch == '.' || ch == '!' || ch == '?') start = i + 1 < chars.Length && chars[i + 1] == ' ';
                else if (ch != ' ' && ch != '"') start = false;
            }
            return new string(chars);
        }

        string SayRaw(string key, MatchEvent e, MatchCommentaryContext ctx, double crowdOverride)
        {
            var slots = BaseSlots(ctx, crowdOverride >= 0 ? crowdOverride : ctx.Crowd);
            int actor = e.Actor, target = e.Target;
            slots["a"] = ctx.NameOf(actor >= 0 ? actor : 0);
            slots["d"] = ctx.NameOf(target >= 0 ? target : actor >= 2 ? 0 : 2); // nobody named: the other side, never himself
            slots["move"] = ctx.WordsFor(e.MoveName);
            slots["moveName"] = BareName(e.MoveName, ctx);
            var aw = ctx.WrestlerOf(actor);
            if (e.Type == MatchEventType.Signature)
            {
                // The wrestler's own named signature ("Mulli-Slam"), not the archetype's base move.
                string sig = !string.IsNullOrEmpty(e.Detail) ? e.Detail : SignatureMoves.NameFor(aw);
                slots["move"] = sig;
                slots["moveName"] = "the " + sig;
            }
            slots["finisher"] = !string.IsNullOrEmpty(e.MoveName) && e.MoveName != MoveCatalog.FinisherMoveId && MoveCatalog.ByName(e.MoveName) == null
                ? e.MoveName : aw?.FinisherName ?? "the finisher";
            if (e.Type == MatchEventType.Reversal && e.Detail == "finisher countered") slots["finisher"] = e.MoveName;
            if (e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission)
            {
                slots["winner"] = ctx.NameOf(actor);
                slots["loser"] = ctx.NameOf(target);
                slots["why"] = Capitalize(LossReason(e, ctx, slots, skipCallback: key == "pin.callback" || key == "pin.surprise"));
            }
            if (e.Type == MatchEventType.Fall || e.Type == MatchEventType.FallStart || e.Type == MatchEventType.Weapon || e.Type == MatchEventType.Blood || e.Type == MatchEventType.TimeLimit || MatchEventTypes.IsIrregularFinish(e.Type) || e.Type == MatchEventType.NearTag || e.Type == MatchEventType.Urgency)
            {
                slots["winner"] = ctx.NameOf(actor);
                slots["loser"] = ctx.NameOf(target);
            }
            int front = Ahead(e.Tick, out string score);
            slots["score"] = score;
            if (front >= 0)
                foreach (var f in _scored)
                    if (MatchSimulator.TeamOf(f.Value) == front) { slots["leader"] = ctx.NameOf(f.Value); break; }
            if (e.Type == MatchEventType.GamePlan) slots["plan"] = PlanPhrase((GamePlan)(int)e.Value);
            if (e.Type == MatchEventType.TraitFired) slots["traitLine"] = TraitLine(e.Detail, slots["a"]);
            if (e.Type == MatchEventType.Tag || e.Type == MatchEventType.HotTag) { slots["in"] = ctx.NameOf(e.Type == MatchEventType.Tag ? target : actor); slots["out"] = ctx.NameOf(e.Type == MatchEventType.Tag ? actor : target); }
            if (e.Type == MatchEventType.Intervention && e.Detail == "Tactics") slots["tactic"] = ((Tactics)(int)e.Value).ToString().ToLowerInvariant();
            slots["kickouts"] = target >= 0 ? CountWord(_kickouts[target]) : "zero";
            if (key.StartsWith("fact.", StringComparison.Ordinal)) FactSlots(slots, key, e, ctx);
            if (e.Type == MatchEventType.RefCount || e.Type == MatchEventType.ReturnToRing) slots["count"] = CountWord((int)e.Value);
            if (e.Type == MatchEventType.StrikeExchange) slots["count"] = CountWord((int)e.Value);
            if (e.Type == MatchEventType.StoryBeat || e.Type == MatchEventType.Surprise) { slots["finisher"] = e.MoveName; slots["last"] = MoveCatalog.ByName(e.MoveName) != null || e.MoveName == MatchSimulator.FlashPinMove ? MoveDescription(e.MoveName) : "the " + e.MoveName; }
            slots["part"] = PartWord(e.BodyPart);
            slots["cutoffMove"] = ctx.ShownAs == null ? CutOffMove(ctx.WrestlerOf(actor)) : ctx.LandedMove != null && ctx.LandedBy == actor ? ctx.WordsFor(ctx.LandedMove) : "one big shot";
            slots["partLine"] = e.BodyPart != BodyPart.None ? FreshPartLine(e.BodyPart) : "";
            slots["sellLine"] = e.BodyPart != BodyPart.None ? $"Look how that {PartWord(e.BodyPart)} is being favored." + "|" + $"That {PartWord(e.BodyPart)} has taken a beating, and the fight goes on." : "";
            // The career's "remember, a former champion" lines are about the player, who is always slot 0.
            if (actor != 0) { slots.Remove("formerChampionLine"); slots.Remove("returningLine"); slots.Remove("beenThereLine"); }
            var now = TrueNow(e, ctx);
            _composer.Allowed = line => (ClaimsOf(key, line) & ~now) == 0;
            string said = _composer.Compose(key, slots);
            _composer.Allowed = null;
            return NotePartLine(said, e.BodyPart);
        }

        /// <summary>Why the loser lost, in one clause (design constraint 4: losses explicable from commentary).</summary>
        string LossReason(MatchEvent e, MatchCommentaryContext ctx, Dictionary<string, string> slots, bool skipCallback)
        {
            int w = e.Actor, l = e.Target;
            if (w < 0 || l < 0) return "";
            if (!skipCallback && (e.Detail == "callback" || _finisherKickouts.Contains(w * 10L + l)))
                return $"{slots["winner"]} went back to the {slots["finisher"]} and this time there was nothing left";
            if (_lastComebackSlot == w && e.Tick - _lastComebackTick <= 25)
                return $"{slots["winner"]} was in real trouble a few minutes ago and fought all the way back";
            if (_bigHitsTaken[l] >= Balance.CommentaryWornDownHits)
                return $"{slots["loser"]} absorbed {_bigHitsTaken[l]} big shots tonight and the body finally gave out";
            if (_kickouts[l] >= 2)
                return $"{slots["loser"]} kicked out {(_kickouts[l] == 2 ? "twice" : CountWord(_kickouts[l]) + " times")}, but you can only dig so deep";
            if (!string.IsNullOrEmpty(_lastBigMove[l]))
                return $"that {MoveCatalog.ByName(_lastBigMove[l])?.Name.ToLowerInvariant() ?? "big move"} earlier took everything out of {slots["loser"]}";
            switch (e.Tick % 5)
            {
                case 0: return "there was just nothing left to answer with";
                case 1: return $"{slots["winner"]} had another gear tonight";
                case 2: return "it came down to who had more left";
                case 3: return $"{slots["winner"]} still had gas, and {slots["loser"]} did not";
                default: return $"{slots["winner"]} simply had more left in the tank";
            }
        }

        Dictionary<string, string> BaseSlots(MatchCommentaryContext ctx, double crowd)
        {
            var slots = new Dictionary<string, string>();
            int tier = ctx.Config != null ? Math.Max(0, Math.Min(3, ctx.Config.Tier)) : 1;
            slots["crowdNoun"] = CrowdNouns[tier];
            slots["crowdReaction"] = crowd >= Balance.CrowdHotThreshold ? CrowdReactionHot : crowd >= Balance.CrowdWarmThreshold ? CrowdReactionWarm : CrowdReactionCold;
            slots["tierName"] = TierNames[tier];
            slots["barricade"] = Barricades[tier];
            slots["arena"] = ctx.Config != null && !string.IsNullOrEmpty(ctx.Config.ArenaName) ? ctx.Config.ArenaName : TierArenas[tier];
            slots["rivalryLine"] = ctx.Config != null && ctx.Config.RivalryMeter > 0 ? RivalryLines(ctx.Config.RivalryMeter) : "";
            slots["stakesLine"] = ctx.Config != null ? StakesLine(ctx.Config.Stakes) : "";
            string arena = slots["arena"];
            int at = arena.IndexOf(" at ", StringComparison.Ordinal);
            if (at >= 0) slots["arena"] = arena.Substring(at + 4); // "Summer Splash at Civic Center": the building
            bool dojo = ctx.Config != null && ctx.Config.Venue == ArenaVenue.Dojo;
            if (dojo)
            {
                slots["crowdNoun"] = "young lions|seniors along the wall|other rookies";
                slots["barricade"] = "the heavy bag|the dumbbell rack|the barbell";
            }
            if (ctx.ExtraSlots != null)
            {
                foreach (var kv in ctx.ExtraSlots) slots[kv.Key] = kv.Value;
                if (dojo) slots["arena"] = "the dojo";
                else if (ctx.ExtraSlots.ContainsKey("arena") && slots["arena"].IndexOf(" at ", StringComparison.Ordinal) is int k && k >= 0) slots["arena"] = slots["arena"].Substring(k + 4);
                if (!ctx.ExtraSlots.ContainsKey("beenThereLine") && IsTrue(ctx.ExtraSlots, "beenThere"))
                    slots["beenThereLine"] = "Been here before, and knows how to climb back.|The bottom is familiar ground. So is the way up.|Veteran's resolve: there have been worse nights than this.|You don't climb back once without learning how to do it twice.";
                if (!ctx.ExtraSlots.ContainsKey("formerChampionLine") && ctx.ExtraSlots.TryGetValue("formerChampion", out var title) && !string.IsNullOrEmpty(title))
                    slots["formerChampionLine"] = $"Remember, that is a former {title} in there.|The {title} has been held before, and it is wanted back.|A former {title}, and wrestling like it.";
                if (!ctx.ExtraSlots.ContainsKey("returningLine") && IsTrue(ctx.ExtraSlots, "returning"))
                    slots["returningLine"] = "Look who's back!|The return everyone was talking about.|Back, and looking hungry.";
            }
            return slots;
        }

        /// <summary>The move without its article, as it is shown: "DDT", "body slam".</summary>
        static string BareName(string move, MatchCommentaryContext ctx)
        {
            if (string.IsNullOrEmpty(move)) return "move";
            string words = ctx.WordsFor(move).Split('|')[0];
            return words.StartsWith("a ", StringComparison.Ordinal) ? words.Substring(2) : words.StartsWith("an ", StringComparison.Ordinal) ? words.Substring(3) : words;
        }

        static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        static bool IsTrue(Dictionary<string, string> d, string k) => d.TryGetValue(k, out var v) && (v == "true" || v == "1" || v == "True");

        static bool NarrativeSlot(WrestlerSnapshot w, Dictionary<string, string> slots)
        {
            slots["hometown"] = w.Hometown ?? ""; slots["dream"] = w.Dream ?? ""; slots["taunt"] = w.Taunt ?? "";
            slots["leaderName"] = w.Name;
            return !string.IsNullOrEmpty(w.Hometown) && !string.IsNullOrEmpty(w.Dream) && !string.IsNullOrEmpty(w.Taunt);
        }

        bool Chance(double p) => _rng.NextDouble() < p;

        public static string MoveDescription(string move)
        {
            switch (move)
            {
                case "Punch": return "a right hand|a stiff jab|a forearm|a haymaker|a closed fist";
                case MatchSimulator.FlashPinMove: return "a roll-up|a small package|a schoolboy";
                case "Kick": return "a kick to the gut|a stiff kick|a boot to the midsection|a leg kick";
                case "Clothesline": return "a clothesline|a running lariat|a clothesline that flips the whole body|a lariat";
                case "Grapple": return "a headlock|a rest hold|a chinlock|a front facelock";
                case "Slam": return "a big slam|a body slam|a scoop slam|a spinebuster";
                case "Dropkick": return "a dropkick|a flying dropkick|a missile dropkick|a running dropkick";
                case "Taunt": return "a taunt|some showboating|a pose for the crowd";
                case "Plancha": return "a plancha|a tope suicida|a flying body press to the floor|a dive through the ropes";
                case "Floor Strike": return "a forearm on the floor|a chop on the floor|a right hand at ringside|a headbutt on the floor";
                case "Barricade Whip": return "an Irish whip into the barricade|a whip into the rail";
                case "Apron Suplex": return "a suplex on the apron|a piledriver on the apron|a DDT on the apron";
                case "Lock-Up": return "a collar-and-elbow tie-up|a lock-up|a test of strength";
                case "Side Headlock": return "a side headlock|a headlock takeover|a cranking side headlock";
                case "Wristlock": return "a wristlock|an armbar|a hammerlock";
                case "Shoulder Block": return "a shoulder block|a running shoulder tackle";
                case "Arm Drag": return "an arm drag|a deep arm drag|a leaping arm drag";
                case "Hip Toss": return "a hip toss|a quick hip toss";
                case "Clean Break": return "a clean break|a break on the ropes";
                case "Standoff": return "a standoff|a reset";
                case "Forearm": return "a forearm|a stiff forearm|a chop|an open-hand slap";
                case "Irish Whip": return "an Irish whip|a whip to the ropes";
                case "Corner Whip": return "a whip into the corner|an Irish whip to the buckles";
                case "Headlock Takeover": return "a headlock takeover|a side headlock takeover";
                case "Arm Wringer": return "an arm wringer|a twist of the arm";
                case "Waistlock": return "a rear waistlock|a waistlock";
                case "Snapmare": return "a snapmare|a snap mare";
                case "Leapfrog": return "a leapfrog|a leapfrog over the charge";
                case "Drop-Down": return "a drop-down|a drop to the mat";
                case "Drop Toe Hold": return "a drop toe hold|a drop toehold";
                case "Push Off": return "a push into the ropes|a shove off the headlock";
                case "Headscissors": return "a headscissors takedown|a headscissors";
                case "Duck": return "a duck|a duck under";
                case "Sidestep": return "a sidestep|a step out of the way";
                case "Lariat": return "a lariat|a short-arm lariat|a running lariat";
                case "Gut Kick": return "a kick to the gut|a boot to the midsection";
                case "Corner Chops": return "chops in the corner|corner chops";
                case "Stomp": return "a stomp|a boot while they are down";
                case "Corner Splash": return "a corner splash|an avalanche in the corner";
                case "Big Boot": return "a big boot|a boot to the face";
                case "Superkick": return "a superkick|a thrust kick";
                case "Enzuigiri": return "an enzuigiri|a kick to the back of the head";
                case "Knee Strike": return "a running knee|a knee strike|a V-trigger";
                case "Spinebuster": return "a spinebuster";
                case "Back Body Drop": return "a back body drop";
                case "DDT": return "a DDT|a tornado DDT";
                case "German Suplex": return "a German suplex|a bridging German";
                case "Back Suplex": return "a back suplex|a backdrop";
                case "Cutter": return "a cutter";
                case "Elbow Drop": return "an elbow drop";
                case "Moonsault": return "a moonsault";
                case "Superplex": return "a superplex";
                case "Chair Shot": return "a chair shot";
                case "Table Slam": return "a table slam";
                default: return string.IsNullOrEmpty(move) ? "a move" : move;
            }
        }

        /// <summary>Chain links are mostly left to color; the lock-up that opens the match is always called.</summary>
        int _lastRecipeExchange = -1;

        /// <summary>Sequences: named counters (and counters of counters), quick strikes, callbacks, the start of a known sequence.</summary>
        string SequenceLine(MoveDef mv, MatchEvent e, MatchCommentaryContext ctx)
        {
            if (e.Recipe > 0 && e.Exchange != _lastRecipeExchange && e.Depth == 0)
            {
                _lastRecipeExchange = e.Exchange;
                if (Chance(Balance.CommentarySequenceRecipeChance)) return Say(e.Mirror ? "seq.mirror" : "seq.recipe", e, ctx);
                return mv.Kind == MoveKind.Chain ? ChainLine(mv, e, ctx) : "";
            }
            if (e.Detail == "callback") return Say("seq.callback", e, ctx);
            if (e.Depth >= 2) return Say("seq.counter2", e, ctx);
            if (e.Detail == "quick strike") return Say("seq.quick", e, ctx);
            if (!Chance(Balance.CommentarySequenceCounterChance)) return "";
            switch (mv.Name)
            {
                case "Drop Toe Hold": return Say("seq.droptoe", e, ctx);
                case "Duck": return Say("seq.duck", e, ctx);
                case "Leapfrog": return Say("seq.leapfrog", e, ctx);
                case "Push Off": return Say("seq.pushoff", e, ctx);
                case "Headscissors": return Say("seq.headscissors", e, ctx);
                case "Sidestep": return Say("seq.sidestep", e, ctx);
                default: return Say("seq.counter", e, ctx);
            }
        }

        /// <summary>A Counter / Reversal event of a named counter: called by the counter's own name.</summary>
        string NamedCounterLine(MatchEvent e, MatchCommentaryContext ctx)
        {
            var mv = MoveCatalog.ByName(e.CounterOf);
            if (mv == null) return "";
            var c = new MatchEvent { Type = MatchEventType.Move, Tick = e.Tick, Actor = e.Actor, Target = e.Target, MoveName = e.CounterOf, Hit = true,
                                     Depth = Math.Max(1, e.Depth), Detail = e.Detail == "chain" ? "" : e.Detail };
            return SequenceLine(mv, c, ctx);
        }

        string ChainLine(MoveDef mv, MatchEvent e, MatchCommentaryContext ctx)
        {
            if (mv == MoveCatalog.LockUp) return e.Tick <= 1 || Chance(Balance.CommentaryChainChance) ? Say("chain.lockup", e, ctx) : "";
            if (mv == MoveCatalog.Standoff) return Chance(Balance.CommentaryChainEndChance) ? Say("chain.standoff", e, ctx) : "";
            if (mv == MoveCatalog.CleanBreak) return Chance(Balance.CommentaryChainEndChance) ? Say("chain.break", e, ctx) : "";
            if (!Chance(Balance.CommentaryChainChance)) return "";
            return Say(mv == MoveCatalog.SideHeadlock || mv == MoveCatalog.Wristlock ? "chain.hold" : "chain.takedown", e, ctx);
        }

        static string PartWord(BodyPart p)
        {
            switch (p)
            {
                case BodyPart.Arm: return "arm";
                case BodyPart.Leg: return "knee";
                case BodyPart.Back: return "lower back";
                case BodyPart.Neck: return "neck";
                default: return "body";
            }
        }

        static string PartLine(BodyPart p) =>
            $"That is a clear target: {PartWord(p)}.|That {PartWord(p)} is the target tonight.|Watch that {PartWord(p)} get worked over.|Smart: take away the {PartWord(p)}, take away the offense."
            + $"|Everything is going at that {PartWord(p)}.|You can see the plan: the {PartWord(p)}, and nothing but.";

        readonly HashSet<string> _partSaid = new HashSet<string>();
        /// <summary>The lines about that part which this match has not heard yet ("" once they are used up).</summary>
        string FreshPartLine(BodyPart p) => string.Join("|", Array.FindAll(PartLine(p).Split('|'), l => !_partSaid.Contains(l)));

        string NotePartLine(string line, BodyPart p)
        {
            if (p != BodyPart.None) foreach (var l in PartLine(p).Split('|')) if (line.Contains(l)) _partSaid.Add(l);
            return line;
        }

        static string CutOffMove(WrestlerSnapshot w)
        {
            if (w == null) return "a cheap shot";
            switch (w.Archetype)
            {
                case Archetype.Powerhouse: return "one big clothesline|a shoulder tackle that nearly folds a body in half|a short-arm lariat";
                case Archetype.Technician: return "a counter out of nowhere|a knee to the gut on the way in|a drop toehold";
                case Archetype.HighFlyer: return "a springboard counter|a superkick out of nowhere|a jumping knee";
                default: return "a thumb to the eye|a cheap shot behind the ref's back|a rake of the eyes";
            }
        }

        static string TraitLine(string trait, string name)
        {
            switch (trait)
            {
                case "ComebackKid": return "Never count out the Comeback Kid!|Down is where the best work happens!|Living on the edge of defeat!";
                case "GlassCannon": return "Glass Cannon: hits like a truck, but can the chin take one?|All offense, no armor!|Live by the big shot, die by the big shot!";
                case "CrowdFavorite": return "The fans won't let this end!|Feeding off this crowd!|Every cheer is fuel!";
                case "IronWill": return "Iron Will! Refusing to stay down!|You cannot keep those shoulders on the mat!|Pure stubbornness!";
                case "Showman": return "What a showman!|Knows exactly where the cameras are!|Pure charisma!";
                case "Veteran": return "Veteran savvy!|Ring generalship on display!|Seen it all before!";
                case "Mentor": return "The mentor lifts the student!|Teacher and student, in sync!|That's years of guidance paying off!";
                case "OldLion": return "The Old Lion still has teeth!|Never poke an old lion!|Age is just a number tonight!";
                case "RingGeneral": return "Ring General! Saw that coming a mile away!|Dictating every second of this!|Total ring control!";
                case "BruteForce": return "Pure brute force!|That's raw power, nothing pretty about it!|Ran right through them!";
                case "Juggernaut": return "Not even a flinch!|You can't knock a juggernaut off course!|That bounced right off!";
                case "SubmissionSpecialist": return "Once it is locked in, it's over!|A true submission specialist!|The ropes look a mile away!";
                case "CounterWrestler": return "Countered! Waiting for that all along!|Miss here and you pay for it!|Reading it like a book!";
                case "Daredevil": return "No fear whatsoever!|A daredevil if there ever was one!|Risking it all, and it pays off!";
                case "SpringboardArtist": return "What athleticism!|Every inch of those ropes gets used!|Picture perfect off the springboard!";
                case "MicWorker": return "That is inside the opponent's head!|Those words cut deeper than any chop!|The mind games are working!";
                default: return "";
            }
        }

        static string RivalryLines(int meter) => meter >= 70
            ? "There is real hate between these two.|This rivalry has boiled over.|Weeks of bad blood, settled in this ring.|These two cannot stand each other."
            : "These two have history.|There's no love lost here.|This rivalry has been simmering.|They know each other too well.";

        static string StakesLine(Stakes s)
        {
            switch (s)
            {
                case Stakes.Title: return "The title is on the line!|Gold on the line!|The championship hangs in the balance!";
                case Stakes.Grudge: return "This is personal.|A grudge match: no handshakes here.|Only one walks away satisfied.";
                case Stakes.TournamentLate: return "A spot deeper in the tournament on the line!|The bracket is getting serious.";
                case Stakes.TournamentEarly: return "Tournament points on the line.|Every win counts in this tournament.";
                default: return "";
            }
        }

        static readonly string[] CrowdNouns =
        {
            "neighbors|three guys on a trampoline|kids on the fence|backyard faithful|lawn-chair crowd|two guys with a garden hose",
            "VFW faithful|regulars|couple hundred fans|bingo-hall crowd|indie faithful",
            "TV crowd|fans|sold-out arena|crowd|people at home",
            "Dome|forty thousand fans|packed house|crowd|fans in the Dome",
        };
        static string CountWord(int n)
        {
            string[] words = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
            return n >= 0 && n < words.Length ? words[n] : n.ToString();
        }

        /// <summary>What you get thrown into outside, by tier (a backyard has no guard rail).</summary>
        static readonly string[] Barricades =
        {
            "the fence|the lawn chairs|the picnic table|the garden shed|the kiddie pool",
            "the guard rail|the folding chairs|the front row|the bingo tables",
            "the steel barricade|the guard rail|the announce desk|the ring steps",
            "the steel barricade|the guard rail|the ring steps|the timekeeper's table",
        };
        static readonly string[] TierNames = { "the backyard", "the indies", "television", "the big leagues" };
        static readonly string[] TierArenas = { "this backyard", "this hall", "this arena", "this dome" };
        const string CrowdReactionHot = "erupted|can't believe it|won't sit down|lost their minds|went absolutely berserk";
        const string CrowdReactionWarm = "felt that one|got loud|reacted|started buzzing|leaned in";
        const string CrowdReactionCold = "barely noticed|murmured|clapped politely|kept chatting|shrugged";

        // ================================================================== templates

        static void RegisterMatchTemplates(TemplateComposer c)
        {
            c.Register("move.big",
                "{a} connects with {move}!",
                "{move} from {a}, and {d} is reeling!",
                "Big shot! {a} lands {move}!",
                "{a} plants {d} with {move}! The {crowdNoun} {crowdReaction}!",
                "Here's {a}, {move}, and that one hurt!",
                "{d} eats {move}! {a} is taking over!",
                "Down goes {d}! {move} from {a}!");
            c.Register("move.small",
                "{a} with {move}.",
                "{move} from {a}, keeping {d} grounded.",
                "{a} grinds away with {move}.",
                "Smart work from {a}: {move}.",
                "{a} chips away at {d} with {move}.",
                "{move}. {a} is controlling the pace.");
            c.Register("move.shot",
                "{a} with {move}!",
                "{move} from {a}, right on the button!",
                "{a} rocks {d} with {move}!",
                "{d} takes {move} and asks for another!",
                "{a} answers with {move}!");
            c.Register("counter",
                "{a} saw it coming and counters!",
                "Blocked! {a} turns it around!",
                "{d} goes for {move}, but {a} has it scouted!",
                "Nope! {a} slips out and fires back!",
                "{a} blocks {move} and the momentum shifts!",
                "Counter by {a}! {d} is frustrated!");
            c.Register("reversal",
                "REVERSAL! {a} flips it on {d}!",
                "Out of nowhere, {a} reverses {move}!",
                "{d} went for {move}, and {a} turned it right around! The {crowdNoun} {crowdReaction}!",
                "What a reversal by {a}!",
                "{a} reverses! {d} never saw it coming!",
                "Turned around! {a} reverses {move} at the last second!");
            c.Register("reversal.finisher",
                "{d} went for the {finisher}... and {a} countered it!",
                "NO! {a} escapes the {finisher}!",
                "{a} slips out of the {finisher}! The {crowdNoun} {crowdReaction}!",
                "The {finisher} is countered! {a} survives!",
                "{d} set up the {finisher}, but {a} was ready for it!",
                "Spoiled! {a} counters the {finisher}! {beenThereLine}");
            c.Register("nearfall",
                "{a} hooks the leg! One... two...",
                "Cover by {a}! One... two...",
                "{a} goes for the pin after {move}! One... two...",
                "A lateral press from {a}! One... two...",
                "Here's the cover! The {crowdNoun} {crowdReaction}! One... two...",
                "{a} drapes an arm over {d}! One... two...");
            c.Register("kickout",
                "KICKOUT! {a} is still alive!",
                "{a} kicks out at two! {beenThereLine}",
                "No! {a} gets the shoulder up!",
                "Two and a half! {a} survives! The {crowdNoun} {crowdReaction}!",
                "{a} kicks out! {d} can't believe it!",
                "Shoulder up! Not yet for {a}! {formerChampionLine}");
            c.Register("kickout.finisher",
                "{a} KICKED OUT OF THE FINISHER! The {crowdNoun} {crowdReaction}!",
                "How is {a} still in this?! Kickout at two!",
                "{a} survives the finisher! {beenThereLine}",
                "{d} hit everything, and {a} still kicked out!",
                "Unbelievable! {a} kicks out! {d} is beside themselves!",
                "NO! {a} will NOT stay down! {formerChampionLine}");
            c.Register("finisher.hold",
                "{a} locks in the {finisher}!",
                "The {finisher} is on! {d} has nowhere to go!",
                "{a} traps {d} in the {finisher}!",
                "{a} drags {d} down into the {finisher}!",
                "{finisher}! {a} has it cinched in!");
            c.Register("finisher",
                "{a} hits the {finisher}!",
                "{finisher}! {a} hits it! Is this it?",
                "Here it comes... the {finisher}! It connects! The {crowdNoun} {crowdReaction}!",
                "{a} plants {d} with the {finisher}! {stakesLine}",
                "{finisher}! {a} has been building to this all night!",
                "The {finisher}! {d} is laid out! {rivalryLine}");
            c.Register("pin",
                "One, two, THREE! {winner} wins! {why}.",
                "It's over! {winner} pins {loser}! {why}.",
                "Three count! {winner} gets the win! {why}.",
                "{winner} covers... ONE, TWO, THREE! {why}.",
                "That's it! {winner} defeats {loser}! The {crowdNoun} {crowdReaction}! {why}.",
                "{loser} can't kick out! {winner} wins it! {why}.");
            c.Register("pin.callback",
                "The {finisher} AGAIN! And this time it's ONE, TWO, THREE! {winner} wins! {why}.",
                "{loser} survived it once, not twice! {winner} wins! {why}.",
                "Back to the {finisher}, and that's the match! {why}.",
                "{winner} went back to the well, and the well delivered! Three count! {why}.",
                "Second {finisher}, three count! {winner} wins! {why}. {rivalryLine}",
                "Lightning DOES strike twice! {winner} wins! {why}.");
            c.Register("pin.surprise",
                "Cover after {move}... ONE, TWO, THREE! {winner} wins it out of nowhere!",
                "{winner} hooks the leg... THREE! {move} was enough! Nobody saw that coming!",
                "Wait, that was three! {winner} beats {loser} with {move}!",
                "ONE, TWO... {loser} didn't get the shoulder up! {winner} steals it!",
                "No finisher, no warning! {move}, a quick cover, and {winner} has won it!",
                "{loser} got caught! {move}, three count, and it's all over!");
            c.Register("fall.pin",
                "ONE, TWO, THREE! {winner} takes the fall, but this is not over!",
                "{winner} pins {loser}! First to two wins it, and there is more to come.",
                "A fall for {winner}! {loser} has to get up and find an answer.",
                "The referee counts three, and {winner} is on the board.",
                "First blood on the scoreboard to {winner}, but {loser} is not finished.");
            c.Register("fall.submission",
                "{loser} taps! {winner} takes the fall, but the match goes on!",
                "{loser} has no choice but to give it up! That is a fall to {winner}.",
                "The tap! {winner} is on the board, and {loser} is hurting.",
                "{winner} wrenches it until {loser} quits. One fall.",
                "Submission for the fall! {loser} will feel that one for the rest of this match.");
            c.Register("fall.iron.pin",
                "ONE, TWO, THREE! A fall for {winner}, and the clock is still running!",
                "{winner} pins {loser}! That goes on the scoreboard.",
                "Another one counted! {winner} adds a fall.",
                "The referee counts three for {winner}. There is time left for an answer.",
                "{loser} is caught, and {winner} takes the fall.");
            c.Register("fall.iron.submission",
                "{loser} taps! A fall for {winner}, and the clock keeps moving.",
                "{loser} has to give it up. {winner} adds one to the score.",
                "The tap! That is a fall to {winner}.",
                "{winner} wrenches it until {loser} quits, and there is still time.",
                "Submission for the fall! {loser} will feel that for the rest of this one.");
            c.Register("fall.iron.next",
                "The bell again, and the clock never stopped.",
                "Straight back into it. Every second counts now.",
                "No rest. The next fall is up for grabs.",
                "Here they go again, and the {crowdNoun} {crowdReaction}!",
                "Back to it. That scoreboard can still change.");
            c.Register("fall.second",
                "The bell again! {winner} is a fall up and goes right after {loser}.",
                "Here comes the next fall. {loser} has to win this one or it is all over.",
                "No rest for {loser}. {winner} wants to finish this two straight.",
                "{winner} can smell it. One more fall ends this.",
                "Back to it, and {loser} is fighting with their back to the wall.");
            c.Register("fall.decider",
                "One fall each! Whoever takes the next one wins it all.",
                "It comes down to this. One more fall, {winner} against {loser}.",
                "The deciding fall! The {crowdNoun} {crowdReaction}!",
                "All square. Everything these two have left goes into this one.",
                "One apiece! Nobody is sitting down now.");
            c.Register("weapon.chair",
                "{winner} has a steel chair!",
                "Oh no. {winner} is coming with the chair!",
                "A chair! There is no disqualification, and {winner} knows it.",
                "{winner} folds the chair up and measures {loser}.",
                "Steel in the hands of {winner}. Look out, {loser}!");
            c.Register("weapon.table",
                "{winner} is setting up a table! The {crowdNoun} {crowdReaction}!",
                "Here comes the table. {winner} has plans for {loser}.",
                "A table in the ring! Somebody is going through that.",
                "{winner} drags out the table, and everyone knows what it is for.",
                "That is a solid wooden table, and {winner} wants {loser} on it.");
            c.Register("weapon.tablebreak",
                "THROUGH THE TABLE! {loser} has gone through the table!",
                "{winner} puts {loser} clean through the wood!",
                "The table explodes! {loser} is lying in the wreckage!",
                "Oh my word! {loser} straight through the table!",
                "Splinters everywhere! {winner} has destroyed {loser} and the table!");
            c.Register("blood",
                "{winner} is busted open!",
                "There is blood! {winner} has been cut.",
                "{winner} is bleeding, and it is a bad one.",
                "That shot opened {winner} up. Look at the face.",
                "{winner} is wearing a crimson mask, and still fighting.");
            c.Register("timelimit",
                "That is time! {winner} has more falls and wins it!",
                "The clock runs out, and {winner} takes the iron man match!",
                "Time! {winner} held on, and {loser} is left looking at the clock.",
                "It is over on time. {winner} did enough, and {loser} ran out of minutes.",
                "The bell! {winner} takes it on falls!");
            c.Register("countout",
                "TEN! {loser} is counted out! {winner} wins it!",
                "That's ten! {loser} could not get back in, and {winner} takes it by count-out!",
                "Counted out! {winner} wins, and {loser} is still on the floor!",
                "It's over! The referee has reached ten, and {winner} is the only one in the ring!",
                "No! {loser} did not make it! {winner} wins by count-out!");
            c.Register("disqualified",
                "The referee has seen enough! {loser} is disqualified!",
                "Ring the bell! {winner} wins by disqualification!",
                "That is a disqualification! {loser} threw this match away!",
                "The chair costs {loser} everything! {winner} wins by disqualification!",
                "Right in front of the referee! {loser} is thrown out of this match!");
            c.Register("weapon.illegal",
                "{winner} has a steel chair! This is not a hardcore match!",
                "No, {winner}, put it down! The referee is right there!",
                "{winner} has lost all control! Look out, {loser}!",
                "A chair! {winner} is going to get thrown out of here!",
                "The referee is begging {winner} to drop that chair!");
            c.Register("outside.lonereturn",
                "{a} rolls back in at {count}, and {d} is not moving!",
                "{a} is back inside. {d} is still down against the barricade!",
                "Only one of them is up! {a} is in at {count}, {d} is not!",
                "{a} leaves {d} lying out there and slides in at {count}!",
                "{a} makes it back in. Can {d}?");
            c.Register("outside.alone",
                "{count}! Get up, {a}!",
                "The count is at {count} and {a} can barely move!",
                "{count}! {a} is crawling, but that ring is a long way off!",
                "{a} has to get up now! That is {count}!",
                "{count}! The {crowdNoun} {crowdReaction}! {a} is still out there!");
            c.Register("neartag",
                "{a} is crawling for that corner... so close... dragged back by {d}!",
                "Fingertips! {a} was an inch from the tag, and {d} hauls them away!",
                "{a}'s partner is stretched out as far as the rope allows. Not enough!",
                "No tag! {d} has {a} by the ankle!",
                "{a} needs to get out of there, and {d} knows it!");
            c.Register("neartag.apron",
                "{d} knocks the partner clean off the apron! There is nobody to tag!",
                "{a} gets there, and {d} has already cleared the corner!",
                "Down goes the partner! {a} is reaching for thin air!",
                "{d} took the corner out before {a} could get near it!",
                "No one home! {d} saw it coming!");
            c.Register("neartag.referee",
                "{a} makes the tag, but the referee did not see it!",
                "That was a tag! The referee was looking the other way!",
                "No tag, says the referee, and {d} could not be happier!",
                "{a}'s partner is sent straight back out. It does not count!",
                "They had it, and the official missed the whole thing!");
            c.Register("neartag.hold",
                "{d} traps {a} just short of the corner!",
                "{d} has {a} tied up, inches from help!",
                "{a} cannot move! {d} has locked them down!",
                "So near, and {d} will not let {a} go anywhere!",
                "{d} hooks {a} on the way and holds them there!");
            c.Register("weapon.fetch",
                "{a} is reaching under the ring, and that cannot be good!",
                "{a} has gone looking for a chair!",
                "Watch out, {a} is after some steel!",
                "{a} has something from under the ring!",
                "This crowd knows what {a} is going for!");
            c.Register("weapon.disarm",
                "{a} kicks the chair out of {d}'s hands!",
                "No chair for {d}! {a} saw it coming!",
                "{a} sends that steel clattering away!",
                "{d} never got to swing it!",
                "The chair hits the mat, and {a} is still standing!");
            c.Register("weapon.ontochair",
                "Right down onto the steel!",
                "{a} drops {d} across that chair!",
                "Oh, the chair was still lying there!",
                "{d} landed on nothing but metal!",
                "There is no give in that chair at all!");
            c.Register("weapon.finishchair",
                "{a} has that chair set, and {d} is going onto it!",
                "Not on the steel! {a} is going for it!",
                "{a} wants to end this on the chair!",
                "{d} is right over that chair, and here it comes!",
                "Everything {a} has, with a chair underneath!");
            c.Register("weapon.finishtable",
                "{a} has {d} lined up with that table!",
                "Through the wood! {a} is going for it!",
                "The table is right there, and {d} is going through it!",
                "{a} wants to end this through the table!",
                "Somebody move that table! Too late!");
            c.Register("pinsave",
                "{a} comes flying in and breaks it up! That was the match!",
                "No! {a} is in to save it! {d} had this won!",
                "{a} stomps the count to pieces! This one is still alive!",
                "Saved by the partner! {a} got there with no time to spare!",
                "{d} was a heartbeat away, and {a} takes it from them!");
            c.Register("pinsave.cutoff",
                "{a} tries to get in, but the way is cut off!",
                "Here comes {a} to make the save... and there is no way through!",
                "{a} is stopped cold! Nobody can help now!",
                "The save is coming, and it is cut off on the way in!",
                "{a} never gets there! {d} has nobody to stop them!");
            c.Register("overtime",
                "Time is up and the falls are level! Sudden death: the next fall wins!",
                "All square at the limit! Nobody is going home with a draw.",
                "The clock is done but these two are not. Next fall takes it!",
                "Level at time! One more fall decides everything.",
                "They could not be separated. Sudden death!");
            c.Register("submission",
                "{loser} TAPS! {winner} wins by submission! {why}.",
                "The tap! {winner} makes {loser} quit! {why}.",
                "The {finisher} is locked in... and {loser} gives up! {why}.",
                "Submission! {winner} wins! The {crowdNoun} {crowdReaction}! {why}.",
                "{loser} had no choice! Tap out! {winner} wins! {why}.",
                "It's over! {loser} submits to the {finisher}! {why}.");
            c.Register("tag",
                "{out} makes the tag to {in}.",
                "Tag! {in} is in.",
                "{out} reaches the corner and tags in {in}.",
                "Fresh legs: {in} comes in for {out}.",
                "{out} tags out. {in} takes over.",
                "Quick tag to {in}.");
            c.Register("hottag",
                "HOT TAG! {in} comes in like a house on fire!",
                "{out} finally makes it! HOT TAG to {in}! The {crowdNoun} {crowdReaction}!",
                "There's the tag! {in} is cleaning house!",
                "HOT TAG! {in} has been waiting all match for this!",
                "{out} dives for the corner... HOT TAG! {in} explodes into the ring!",
                "The tag is made! {in} is on fire!");
            c.Register("comeback",
                "{a} is fighting back! {d} is losing control!",
                "Here comes {a}! The comeback is on!",
                "{a} was in deep trouble, and now leads the way! {beenThereLine}",
                "The tide has turned! {a} has {d} reeling! The {crowdNoun} {crowdReaction}!",
                "Momentum shift! {a} takes over!",
                "{a} refuses to lose! What a turnaround!");
            c.Register("signature",
                "That's {a}'s signature! {move}!",
                "{a} goes to the signature move! {move}!",
                "Here's {moveName} from {a}! Everyone in {arena} knows what's coming!",
                "Signature offense from {a}: {moveName}! Feeling it now!",
                "There is the {a} trademark, {moveName}!",
                "The signature! {a} is building toward the finish!");
            c.Register("trait",
                "{traitLine}",
                "{a}'s instincts take over! {traitLine}",
                "That's who {a} is. {traitLine}",
                "{traitLine} {a} is showing what makes the difference.",
                "You knew this would come up tonight. {traitLine}",
                "Classic {a}! {traitLine}");
            c.Register("trait.ComebackKid", "{a} is at their best when things look worst!", "The Comeback Kid is stirring!", "Never count {a} out from down there!");
            c.Register("trait.GlassCannon", "{a} hits like a cannon! But can {a} take one?", "Glass Cannon! {a} goes all in!", "That's {a}: all offense, no armor!");
            c.Register("trait.CrowdFavorite", "The {crowdNoun} are behind {a}, and it shows!", "{a} feeds off the crowd!", "Listen to them! {a} is getting stronger!");
            c.Register("trait.IronWill", "Iron Will! {a} refuses to stay down!", "You cannot keep {a} down!", "{a} is running on pure stubbornness!");
            c.Register("trait.Showman", "{a} hams it up, and it works!", "The showman is right at home!", "{a} plays to the cameras, and it's fuel!");
            c.Register("trait.RingGeneral", "Ring General! {a} saw the finish coming!", "{a} is controlling the pace like a general!", "{a} shuts it down. Pure veteran savvy!", "{a} knows exactly where to stand and when to strike!");
            c.Register("trait.OldLion", "The Old Lion still bites!", "{a} digs deep into years of experience!", "Don't poke an old lion!");
            c.Register("trait.BruteForce", "Brute force! {a} just runs through {d}!", "{a} doesn't do subtle!", "That's raw power from {a}!");
            c.Register("trait.Juggernaut", "{a} barely felt that!", "You can't knock {a} off course!", "{a} keeps coming like a freight train!");
            c.Register("trait.SubmissionSpecialist", "{a} has it locked in deep!", "Nobody wrenches a hold like {a}!", "Once {a} has you, the ropes are a mile away!");
            c.Register("trait.CounterWrestler", "{a} saw it coming and made {d} pay!", "Miss against {a} and it costs you!", "{a} reads {d} like a book!");
            c.Register("trait.Daredevil", "{a} has no fear!", "Daredevil! {a} throws caution away!", "{a} risks it all, and it lands!");
            c.Register("trait.SpringboardArtist", "{a} uses every inch of those ropes!", "Picture perfect from {a}!", "{a} is moving like nobody else in this business!");
            c.Register("trait.MicWorker", "{a} is in {d}'s head now!", "The mind games from {a} are working!", "{a} talks trash, and it lands!");
            c.Register("trait.Mentor", "Mentor and student, in perfect sync!", "{a} is lifting the whole team!", "Years of teaching, paying off right now!");
            c.Register("phase.finish",
                "We're in the closing stretch now! {stakesLine}",
                "Both of these competitors are running on fumes. Somebody has to finish this!",
                "This is the home stretch! The {crowdNoun} {crowdReaction}!",
                "It's all on the line now. One big move could end it. {rivalryLine}",
                "Down to the wire! {stakesLine}",
                "Every move from here could be the last! {beenThereLine}");
            c.Register("crowd.hot",
                "The crowd is on its feet!",
                "Listen to this place! The {crowdNoun} {crowdReaction}!",
                "The {crowdNoun} {crowdReaction}! This is electric!",
                "You can feel {arena} shaking!",
                "Everybody in {arena} is on their feet! What a match!",
                "This place is coming unglued!");
            c.Register("doubleteam",
                "DOUBLE-TEAM! {a} brings the partner in and they combine!",
                "Both of them! A double-team finisher!",
                "The double-team! Chemistry pays off!",
                "{a} and partner with the combination! That's the play!",
                "Double-team on {d}! Textbook teamwork!",
                "They hit it together! The {crowdNoun} {crowdReaction}!");
            c.Register("intervention.PepTalk",
                "The manager is yelling instructions! {a} perks up!",
                "A word from the corner, and {a} is fired up!",
                "{a} hears the pep talk and nods! Here we go!",
                "Encouragement from ringside! {a} digs in!",
                "The manager slaps the mat! {a} rallies!",
                "Pep talk from the corner! {a} looks reborn!");
            c.Register("intervention.CallFinish",
                "The corner signals: finish it!",
                "The manager is calling for the finish!",
                "\"Hit it now!\" comes the shout from ringside.",
                "The call is made: go for the finisher!",
                "{a} looks to the corner and gets the nod. Time to end it!",
                "Ringside is calling for the kill!");
            c.Register("intervention.Brace",
                "\"Watch the counter!\" The corner sees {d} setting up something big.",
                "Ringside is warning {a}: {d} is looking for the finish!",
                "{a} gets the warning from the corner and stays light on the feet.",
                "The corner is screaming at {a} to be ready for it!",
                "{a} has been told what's coming. Can {d} still hit it?",
                "A warning from ringside! {a} is on alert.");
            c.Register("intervention.WorkPart",
                "\"Work the {part}!\" The corner wants that {part} taken apart.",
                "The instruction from ringside: stay on the {part}!",
                "{a} hears the call and goes right back to the {part} of {d}.",
                "The corner has spotted the weakness: the {part}!",
                "Target the {part}, says the corner, and {a} obliges.",
                "{a} is told to keep working the {part}. {d} is in trouble.");
            c.Register("intervention.Tactics",
                "The corner changes the plan: {tactic}.",
                "New instructions: go {tactic}!",
                "{a} switches gears: {tactic} it is.",
                "Ringside wants {tactic}, and {a} adapts.",
                "Change of plan for {a}: {tactic}.",
                "The game plan shifts to {tactic}.");

            // Quiet-tick color.
            c.Register("color.control",
                "{leader} is firmly in control right now.",
                "{trailer} needs to find something, and fast.",
                "{leader} dictates the pace. {trailer} is just surviving.",
                "This has been all {leader} for the last stretch.",
                "{trailer} is in trouble here.",
                "{leader} is wearing {trailer} down methodically.");
            c.Register("color.even",
                "Back and forth they go.",
                "Neither one can get an edge.",
                "Evenly matched so far.",
                "{a} and {d} trading holds, feeling each other out.",
                "Nobody wants to make the first mistake.",
                "A chess match in the middle of the ring.");
            c.Register("color.behind",
                "It is {score} to {leader}, and {trailer} needs a fall.",
                "{leader} leads {score}. {trailer} has ground to make up.",
                "The scoreboard says {score}, and it does not favor {trailer}.",
                "{trailer} is behind, {score}, and knows it.",
                "{leader} is {score} to the good.");
            c.Register("urgency",
                "{winner} is running out of time and needs a fall right now!",
                "The clock is against {winner}! No more holding back!",
                "{winner} is throwing everything at {loser}. There is hardly any time left!",
                "It is now or never for {winner}!",
                "{winner} is behind, the clock is running, and look at the fight in them!");
            c.Register("fall.iron.next.ahead",
                "The bell again, and {leader} is up {score}.",
                "{score} to {leader}, and the clock never stopped.",
                "Back at it. {leader} leads {score}.",
                "{leader} is ahead {score}, with time still to answer.",
                "Here they go again, {score} on the board for {leader}.");
            c.Register("color.crowd",
                "Every move draws a reaction from the {crowdNoun}.",
                "You can hear a pin drop... then the {crowdNoun} {crowdReaction}.",
                "Great atmosphere in {arena} tonight.",
                "The {crowdNoun} {crowdReaction}.",
                "Every eye in {arena} is on this ring.",
                "Nobody in {arena} wants to look away.");
            c.Register("color.rivalry",
                "{rivalryLine}",
                "{rivalryLine} You can feel it in every exchange.",
                "Remember how their last meeting ended. {rivalryLine}",
                "{rivalryLine} Neither one will give an inch.",
                "Personal, every second of it. {rivalryLine}",
                "{rivalryLine} {formerChampionLine}");
            c.Register("color.narrative",
                "{leaderName} is wrestling for everyone back in {hometown}.",
                "{leaderName} told us the dream: {dream}. It shows out there.",
                "Watch for the taunt: {taunt}.",
                "They know {leaderName} in {hometown}, and they're watching tonight.",
                "{leaderName} has a dream, {dream}, and tonight is a step toward it.",
                "{hometown}'s own {leaderName}, looking sharp.");
            c.Register("color.late",
                "We're deep into this one. Fatigue is setting in.",
                "Both are exhausted.",
                "{trailer} is running out of time to turn this around.",
                "Somebody has to break soon.",
                "Every second counts now. {stakesLine}",
                "{leader} smells blood.");

            // Outside the ring (Fire Pro-style roll-outs, dives, floor brawls; the count is drama, never a finish).
            c.Register("outside.rollout",
                "{a} rolls out to the floor to catch a breath!",
                "{a} bails out of the ring! Time to breathe after that.",
                "{a} slides under the bottom rope to regroup.",
                "{a} spills out to ringside! The {crowdNoun} {crowdReaction}!",
                "{a} has had enough of that and rolls to the outside!",
                "Out goes {a}! {d} watches from the ring.");
            c.Register("outside.dive",
                "{a} FLIES through the ropes with {move} onto {d}! The {crowdNoun} {crowdReaction}!",
                "OH MY! {a} with {move} to the outside!",
                "{a} takes to the air and wipes out {d} on the floor!",
                "Suicide dive! {a} crashes into {d}! The {crowdNoun} {crowdReaction}!",
                "{a} dives over the top rope! {move}, and both are down!",
                "Here comes {a}... {move}! What a dive!");
            c.Register("outside.dive.miss",
                "{a} dives... and {d} MOVES! {a} crashes to the floor!",
                "Nobody home! {a} eats the floor on that dive!",
                "{a} went for {move} and hit nothing but ringside! That's a disaster!",
                "{d} sidesteps the dive and {a} crashes hard! The {crowdNoun} {crowdReaction}!",
                "High risk, no reward: {a} misses the dive completely!");
            c.Register("outside.brawl",
                "They're brawling on the floor! {a} with {move}!",
                "{a} lights up {d} at ringside!",
                "This fight has spilled to the outside! {a} fires away!",
                "{a} and {d} trading shots on the floor!",
                "{move} from {a}, right in front of the {crowdNoun}!",
                "{a} won't let {d} back in! {move}!");
            c.Register("outside.barricade",
                "{a} sends {d} crashing into {barricade}!",
                "Irish whip from {a}, and {d} goes spine-first into {barricade}!",
                "{d} hits {barricade} HARD! The {crowdNoun} {crowdReaction}!",
                "Ouch! {a} whips {d} into {barricade}!",
                "{a} throws {d} into {barricade}! That's going to leave a mark!",
                "Into {barricade} goes {d}! {a} is taking this personally! {rivalryLine}");
            c.Register("outside.apron",
                "{a} with {move}! The hardest part of the ring! The {crowdNoun} {crowdReaction}!",
                "ON THE APRON! {a} drops {d} on the hardest part of the ring!",
                "{a} plants {d} on the apron! That might be the turning point!",
                "{move}! {a} goes for broke on the ring apron!",
                "Not the apron! {a} with {move}, and {d} is folded in half!",
                "{a} brings the fight up to the apron, and {d} pays for it!");
            c.Register("outside.reversal",
                "{d} reverses it on the outside! {a} pays for it!",
                "Reversed! {d} turns it around at ringside!",
                "{a} goes for {move}, but {d} blocks it on the outside!",
                "{d} sees it coming and fires back on the floor!",
                "Turned around! {a} goes for it, and {d} has the answer!");
            c.Register("outside.count",
                "The referee's count is at {count}!",
                "{count}! The referee is counting, and they're both still outside!",
                "We're at a count of {count}! Get back in there!",
                "The count reaches {count}! The {crowdNoun} {crowdReaction}!",
                "{count}... they need to get back in the ring!",
                "The ref is up to {count}. This is getting dangerous.");
            c.Register("outside.return",
                "{a} slides back in at {count}, and {d} follows.",
                "Back in the ring at {count}: {a} first, then {d}.",
                "{a} rolls in before the count, {d} right behind.",
                "They're both back inside at {count}.",
                "{a} breaks it up and heads back in. {d} follows at {count}.");
            c.Register("outside.beatcount",
                "{a} and {d} beat the count at {count}! Barely!",
                "At {count}! They both slide in at {count}! The {crowdNoun} {crowdReaction}!",
                "That was close! Back in at {count}!",
                "{d} dives in at {count}! Just beat the count!",
                "{count}! {a} and {d} make it back just in time!",
                "In at {count}! Nobody wants to lose like that!");

            // Match structure: chain wrestling, cut-offs, hope spots, the fire-up, teases, Strong Style.
            c.Register("chain.lockup",
                "{a} and {d} lock up in the middle of the ring.",
                "Collar and elbow, and neither one gives an inch!",
                "Here we go: the lock-up. {a} drives {d} back toward the ropes.",
                "Test of strength to start. {a} wins the first battle.",
                "They tie up. The {crowdNoun} {crowdReaction}.",
                "{a} gets the better of the lock-up and pushes {d} back.");
            c.Register("chain.hold",
                "{a} grabs {move}.",
                "{move} from {a}, wrenching away.",
                "{a} goes to {move}, controlling the pace early.",
                "Textbook {move} by {a}.",
                "{a} cinches in {move}. Pure wrestling.",
                "{a} takes {d} down to the mat with {move}.");
            c.Register("chain.takedown",
                "{a} with {move}! Smooth!",
                "{move} from {a}, and {d} is back up in a flash.",
                "{a} answers with {move}!",
                "Quick {move} from {a}!",
                "{a} counters into {move}. Beautiful chain wrestling!",
                "Off the ropes... {move} from {a}!");
            c.Register("seq.counter",
                "{a} counters with {move}!",
                "{move}! {a} saw that coming.",
                "And {a} turns it around with {move}!",
                "Cut off! {a} answers with {move}.",
                "{a} reads it and fires back with {move}!",
                "Not so fast: {move} from {a}!");
            c.Register("seq.counter2",
                "Counter for the counter! {a} had the answer!",
                "{a} counters the counter with {move}! Unbelievable sequence!",
                "Right back at {d}! {a} reverses again!",
                "Back and forth! {a} with {move} to cap it off!",
                "Reversal, reversal... and {a} lands {move}!",
                "Move after move after move! {a} wins that exchange!");
            c.Register("seq.droptoe",
                "Drop toe hold out of nowhere!",
                "{a} drops down and trips {d} with a drop toe hold!",
                "{d} charges in... drop toe hold! Face first to the mat!",
                "Drop toe hold! {a} takes the legs right out!",
                "{a} slides under and hooks the ankles. Drop toe hold!",
                "Drop toe hold by {a}, and {d} eats the canvas!");
            c.Register("seq.duck",
                "{a} ducks it!",
                "Under it goes {a}! Ducked!",
                "{d} swings and misses! {a} ducks underneath!",
                "Ducked! {a} is right behind!",
                "{a} sees it coming and ducks!",
                "Swing and a miss! {a} ducks the shot.");
            c.Register("seq.leapfrog",
                "Leapfrog by {a}!",
                "{a} leaps right over the top!",
                "Over the top goes {a}! Leapfrog!",
                "Leapfrog! {d} runs right under {a}!",
                "{a} goes up and over! What athleticism!",
                "{d} charges, and {a} leaps right over!");
            c.Register("seq.pushoff",
                "{a} shoves {d} off into the ropes!",
                "Push off! {d} goes into the ropes!",
                "{a} fights out and sends {d} into the ropes!",
                "{a} breaks the headlock with a shove into the ropes!",
                "Off into the ropes goes {d}, and back again!",
                "{a} pushes {d} off... and here comes the run!");
            c.Register("seq.headscissors",
                "{move}! {a} flips {d} over!",
                "{a} spins out with {move}!",
                "Out of nowhere, {move} by {a}!",
                "{a} goes up and over with {move}!",
                "{move}! {d} is sent flying!",
                "What a counter! {move} from {a}!");
            c.Register("seq.sidestep",
                "{a} sidesteps! {d} hits nothing!",
                "Nobody home! {a} steps aside!",
                "{a} moves! {d} crashes and burns!",
                "{d} misses! {a} got out of the way just in time!",
                "Sidestep by {a}, and {d} pays for it.",
                "{a} rolls away! Nothing there for {d}!");
            c.Register("seq.quick",
                "{move} out of nowhere! {a} had that loaded!",
                "Out of NOWHERE! {move} from {a}!",
                "{a} cuts {d} off with {move}! Lightning fast!",
                "Bang! {move}! {a} did not hesitate!",
                "{d} went for the big one and ate {move}!",
                "{move}! {a} saw it coming a mile away!");
            c.Register("seq.callback",
                "This time {a} hits it! Lesson learned from earlier!",
                "{a} goes back to {move}, and this time it lands!",
                "It didn't work earlier, but {a} gets {move} now!",
                "Remember the counter earlier? Not this time! {move} from {a}!",
                "Second time's the charm! {move} by {a}!",
                "{a} finally lands {move}!");
            c.Register("seq.recipe",
                "Here we go, watch this sequence!",
                "{a} and {d} pick up the pace!",
                "Now the pace quickens!",
                "These two are moving at a hundred miles an hour!",
                "{a} starts it with {move}... and here we go!",
                "Move after move, here we go!");
            c.Register("seq.mirror",
                "They're matching each other hold for hold!",
                "Mirror image! Neither one gives an inch!",
                "Reversal for reversal! Neither one will budge!",
                "Same move, same answer! These two know each other too well!",
                "Hold for hold, counter for counter!",
                "Neither one can get the upper hand!");
            c.Register("chain.reversal",
                "{a} reverses it! Out of it, and now {d} is tied up!",
                "Counter for counter! {a} turns it around!",
                "{a} rolls through and reverses the hold!",
                "Nice reversal by {a}. These two know each other's game.",
                "Reversed! {a} has an answer for everything so far.",
                "{a} escapes and takes control of the arm. Chain wrestling at its finest!");
            c.Register("chain.break",
                "Ropes! The referee calls for the break.",
                "{d} gets a foot on the ropes. {a} breaks... clean.",
                "Break on the ropes. Clean break, and they reset.",
                "The ref counts, and they separate. A clean break.",
                "{a} reaches the ropes, and the referee forces the break.",
                "They break on the ropes. Respect, for now.");
            c.Register("chain.standoff",
                "Standoff! They reset in the middle, and the {crowdNoun} applaud.",
                "Neither one can get the edge. Standoff!",
                "Back to their feet, eye to eye. The {crowdNoun} {crowdReaction}!",
                "A stalemate in the middle of the ring. Applause from {arena}!",
                "They nod at each other. That was a clinic.",
                "Standoff! {a} and {d} think better of it.");
            c.Register("cutoff",
                "{a} cuts {d} off with {cutoffMove}! {partLine}",
                "And just like that, {a} takes over with {cutoffMove}.",
                "{cutoffMove}! {a} shuts the door on {d}. {partLine}",
                "The momentum swings: {a} with {cutoffMove}! The {crowdNoun} {crowdReaction}!",
                "{d} got greedy, and {a} made it hurt with {cutoffMove}. {partLine}",
                "{a} takes control of this match, and you can see the plan. {partLine}",
                "One mistake from {d}, and {a} was waiting for it with {cutoffMove}! {partLine}",
                "{cutoffMove} from {a}, and the whole feel of this match just changed.",
                "The fun is over for {d}. {a} is in charge now. {partLine}",
                "{a} has seen enough! {cutoffMove} stops {d} cold. {partLine}",
                "That is the opening {a} wanted. {cutoffMove}, and now the hard part starts for {d}.",
                "{d} never saw {cutoffMove} coming. {a} has the upper hand. {partLine}",
                "Here is where it turns! {a} stops {d} with {cutoffMove}!",
                "{a} slows it right down with {cutoffMove}. {d} is in for a long few minutes.");
            c.Register("cutoff.hottag",
                "{a} was ready for the fresh one! {d} runs straight into trouble!",
                "No! {a} stops the hot tag dead!",
                "{d} came in swinging and {a} had it scouted!",
                "That tag changed nothing! {a} is still in charge!",
                "{a} cuts {d} off before they can even get started!");
            c.Register("cutoff.hope",
                "And {a} cuts {d} right off!",
                "Not so fast! {a} shuts down the rally.",
                "{a} stops {d} dead!",
                "Cut off! {d} was so close to turning it around.",
                "{a} won't let {d} build any momentum!",
                "Right back in control: {a} cuts off the comeback attempt.",
                "{d} had two seconds of daylight, and {a} slammed the door.",
                "No! {a} was only a step behind, and {d} is down again.",
                "That is all {d} gets. {a} is right back on top.",
                "The {crowdNoun} had just found a voice, and {a} silences it!",
                "{a} has an answer. {a} has had an answer every time.",
                "Good try from {d}. {a} was ready for it.",
                "{d} swings, {a} doesn't even flinch, and we are back where we were.",
                "{a} drags {d} right back down into it!",
                "The spark goes out! {a} stamps on it before it can catch.",
                "{d} needed one more, and {a} would not allow it.");
            c.Register("cutoff.comeback",
                "{a} stops the comeback cold!",
                "{d} ran out of steam, and {a} capitalizes!",
                "Cut off! {a} turns it around just when {d} was rolling!",
                "{a} catches {d} coming in! Now anything can happen!",
                "The comeback hits a wall: {a}! We're into the closing stretch.",
                "{a} counters the charge, and this is anyone's match now!",
                "{a} is still in this! {d} thought it was won!",
                "Not done yet! {a} finds one more shot, and both of them are hurting.",
                "{d} went to the well once too often! {a} was waiting!",
                "Everything {d} had, and {a} is still swinging! Who wants this more?",
                "{a} weathers the storm! From here, one mistake ends it.");
            c.Register("hopespot",
                "{a} fires back from the knees! The {crowdNoun} {crowdReaction}!",
                "There's a spark from {a}!",
                "{a} fights out of it! Is there more where that came from?",
                "{a} with a flurry! The noise from the {crowdNoun} could lift the roof!",
                "{a} sees an opening... a sliver of hope!",
                "Out of nowhere, {a} fires off some offense!",
                "{a} is not done! There's still some fight in there!",
                "Wait a minute, {a} is swinging back!",
                "{d} got careless for a second, and {a} makes it count!",
                "That one woke up the {crowdNoun}! Come on, {a}!",
                "{a} is throwing everything from a bad position!",
                "Look at {a}, half out on those legs and still throwing!",
                "A little daylight for {a}! Can it last?",
                "{a} catches {d} clean! That got some attention!",
                "Pure instinct from {a}! {d} did not expect anything back!",
                "{a} buys a moment to breathe, and every moment counts now.");
            c.Register("hopespot.later",
                "{a} grabs a handful of {d} and just starts swinging!",
                "{d} posed one second too long, and {a} was watching!",
                "You can hear {a} breathing from here, and there is still a punch in it!",
                "{a} knows the way out of a corner like this one!",
                "A right hand from {a}! And another! Where is this coming from?",
                "{a} catches the arm, and for a moment {d} is the one retreating!",
                "{a} would rather go down swinging, and here comes the swing!",
                "{d} leaned in to gloat. {a} made it a costly lean!",
                "There is a pulse! {a} is back in this for a second!",
                "{a} finds {d}'s ribs, and {d} felt that one!",
                "{a} is up on one knee and throwing! Do not write this off!",
                "The front row is begging {a} to get up, and {a} is listening!");
            c.Register("hopespot.latest",
                "{a} spits on both hands and goes to work!",
                "{d} asked for more. {a} is happy to oblige!",
                "Whatever keeps {a} going, they should bottle it!",
                "{a} slips under the next one and makes {d} miss badly!",
                "That is stubbornness, pure and simple! {a} hits back!",
                "{a} headbutts free! That hurt both of them!",
                "Three quick ones from {a}! {d} is blinking!",
                "{a} has watched {d} for this exact habit, and there it was!",
                "{d} is talking when {d} should be guarding! {a} makes it sting!",
                "Somebody forgot to tell {a} this was over!",
                "{a} steals a second here, a second there. That is how you survive!",
                "{a} rips free and lets one go from the hip!");
            c.Register("cutoff.hope.later",
                "{a} takes that punch and gives back a worse one.",
                "{d} reached for the rope of hope, and {a} cut it.",
                "A thumb to the eye of that rally! {a} is in charge.",
                "{a} saw it building and stepped right into it.",
                "{d}'s legs weren't there. {a} was.",
                "That was brave from {d}. It was also slow, and {a} punished it.",
                "{a} shakes it off as if it were rain.",
                "One good shot was all {d} had. {a} has plenty.",
                "{a} smothers it! There is no room to breathe in there!",
                "{d} walks right into the trap. {a} had set it all along.",
                "Down again! {a} is not in a giving mood.",
                "{a} answers before the cheer is even finished.");
            c.Register("cutoff.hope.latest",
                "{a} yawns, or near enough, and flattens {d}.",
                "You cannot trade with {a} on empty legs. {d} just tried.",
                "{a} turns the lights back off.",
                "Experience beats hope there. {a} was two moves ahead.",
                "{d} swung at a ghost, and {a} was already behind.",
                "{a} pays that back with interest!",
                "So much for that idea. {a} is standing over {d} again.",
                "{a} waited for {d} to believe it, and then took it away.",
                "Back to the mat goes {d}. {a} never even hurried.",
                "{d} is running into the same wall, and the wall is {a}.",
                "{a} tightens the grip on this match one more notch.",
                "The door opened an inch. {a} leaned on it.");
            c.Register("fireup.later",
                "{d} throws the best shot in the bag, and {a} asks for another!",
                "{a} is shaking, and it is not from the pain!",
                "Hit {a} again, I dare you! {d} does, and it does nothing!",
                "The tide is turning! {a} is walking {d} backwards!",
                "{a} drags those legs up from somewhere! Here we go!",
                "You wanted a fight, {d}? Here is {a}!",
                "{a} roars, and {arena} roars right back!",
                "That is it! {a} has stopped feeling anything!",
                "{a} tears loose and the whole match flips over!",
                "All night {a} has waited for this! {d} has nowhere to stand!");
            c.Register("fireup.latest",
                "{a} stares at {d}, and {d} blinks first!",
                "This is why they buy the ticket! {a} is coming!",
                "{a} just smiled! After all of that, {a} SMILED!",
                "{d} can hit {a} with the ring steps now, and it would not matter!",
                "The old engine turns over! {a} is running hot!",
                "{a} bangs the mat, once, twice, and {arena} joins in!",
                "There goes the plan, {d}! {a} is off the leash!",
                "From flat on the mat to full speed! {a} is alive!",
                "{a} has one of these in every big fight, and here it comes!",
                "Count the punches! {a} is not going to stop at ten!");
            c.Register("cutoff.comeback.later",
                "{a} cuts across the charge, and they both end up holding the ropes!",
                "{d} had the whole building, and {a} just took it back!",
                "Two tired fighters, one ring, and {a} lands the next one!",
                "{a} pulls it out of the fire! We go to the last chapter!",
                "{d} looked at the crowd. {a} looked at {d}.",
                "That comeback cost {d} everything, and {a} knows it!",
                "Right on the button from {a}! It is all level again!",
                "{a} refuses to be the one who loses this!");
            c.Register("cutoff.comeback.latest",
                "{a} has survived the worst of it! Now what have you got left, {d}?",
                "One shot from {a}, and the scales are even!",
                "The rally ends in {a}'s hands! It is anybody's now!",
                "{d} was three steps from winning this, and {a} took the floor away!",
                "Neither has much left! {a} spends some of it there!",
                "{a} drags {d} into deep water! Who can still swim?",
                "That is a champion's answer from {a}! Belt or no belt!",
                "{a} hangs on, and hits back! Settle in for the ending!");
            c.Register("story.holds",
                "There is no stopping {a} now! {d} has no answer!",
                "{d} reaches for a way back in, and {a} slams it shut!",
                "{a} is not giving this back! It is all {a}!",
                "This comeback is not running out! {a} smells the finish!",
                "{d} is out of ideas, and {a} has only just started!",
                "{a} keeps coming, and coming, and coming!");
            c.Register("cutoff.falsedawn",
                "{a} CRUSHES the comeback! {d} is right back at the bottom, and there is a long way to go!",
                "It was too early! {d} spent everything, and {a} is still standing!",
                "Oh no. {a} has stopped {d} completely. All of that, for nothing!",
                "The {crowdNoun} thought that was it. {a} had other ideas!",
                "{d} emptied the tank, and {a} just walked through it!",
                "That was the big rally, and {a} has swallowed it whole!",
                "You could feel the air go out of {arena}. {a} is back in charge!");
            c.Register("cutoff.swap",
                "The tables have turned completely! Now {d} is the one in trouble!",
                "{a} isn't just surviving any more, {a} is running this match!",
                "And now {a} takes over! {partLine}",
                "It keeps changing hands! {a} is on top now, and {d} doesn't like it! {partLine}",
                "From nearly beaten to in control! {a} is giving {d} a taste of it!",
                "Nobody can hold on to this match! It belongs to {a} for now! {partLine}",
                "{d} had it all, and {a} has just taken it away! {partLine}");
            c.Register("finisher.stolen",
                "{a} hits {d} with {d}'s own finisher! The {finisher}!",
                "The {finisher}! That is {d}'s move, and {d} just got a taste of it!",
                "{a} connects with a stolen {finisher}!",
                "Is that what the {finisher} feels like, {d}?! {a} hits it perfectly!",
                "{a} used {d}'s {finisher}! I cannot believe what I am seeing!");
            c.Register("kickout.defiant",
                "{a} kicked out at ONE! At ONE!",
                "ONE! {a} is up at one! {d} doesn't believe it!",
                "A one count?! After {d} hit all of that?!",
                "{a} throws {d} off at one and wants more!",
                "At one! {a} is running on nothing but heart! The {crowdNoun} {crowdReaction}!");
            c.Register("surprise.doubledown",
                "They both land it! They are BOTH down!",
                "Double knockout! Neither one is moving!",
                "They hit each other at the same time! The referee has to count them both!",
                "Down goes {a}! Down goes {d}! Who gets up from this?!",
                "Both of them swung for it, and both of them connected! Nobody is on their feet!",
                "A collision in the middle of the ring! That is two bodies and no winner!");
            c.Register("surprise.stolen",
                "Wait, that's not {a}'s move... that is {d}'s own {finisher}!",
                "{a} is stealing the {finisher}! {d} invented that!",
                "Is that... it is! {a} is going for {d}'s {finisher}!",
                "The disrespect! {a} is about to use the {finisher} on {d}!",
                "{a} has been watching {d} very closely. That's the {finisher}!");
            c.Register("surprise.limb",
                "{a} hit it, but that {part} gave out! {a} can't make the cover!",
                "It's over if {a} can cover! But the {part}! It won't hold!",
                "All that work on the {part}, and NOW it gives out on {a}!",
                "{a} is holding the {part}! Get over there! {d} is out cold!",
                "The {finisher} landed clean, and {a} is crawling! That {part} is finished!");
            c.Register("surprise.nine",
                "NINE! {a} dives back in at NINE!",
                "{a} beats the count! By half a second, {a} beats the count!",
                "I thought that was ten! {a} is back inside, and {d} can't believe it!",
                "How did {a} get back in?! That was over!",
                "In at nine! {a} refuses to lose it out there! The {crowdNoun} {crowdReaction}!");
            c.Register("surprise.early",
                "Already?! {a} went for the {finisher}! {d} only just got away!",
                "{a} tried to end this right now! {d} escapes the {finisher}!",
                "People are still finding their seats, and {a} just went for the {finisher}!",
                "The {finisher}, this early! {d} slips out, and that is a wake-up call!",
                "{a} isn't here to waste time! {d} was one second from losing this!");
            c.Register("surprise.flash",
                "Hang on, {a} has {d} rolled up!",
                "A roll-up out of nowhere! {a} has the shoulders down!",
                "{d} got too comfortable! {a} hooks both legs!",
                "Caught! {a} catches {d} napping!",
                "{a} was playing possum! Look at the cover!");
            c.Register("story.ambush",
                "{a} didn't even wait for the bell!",
                "No handshake, no lock-up! {a} is all over {d}!",
                "{d} was still waving to the crowd! {a} struck from behind, before the bell!",
                "What is this?! {a} didn't come here to wrestle, {a} came for a fight!",
                "{a} doesn't wait for the referee! {d} is in trouble already!");
            c.Register("story.rematch",
                "Last time these two met, {a} won it with {last}. {d} has had to live with that.",
                "{a} beat {d} the last time out. It was {last} that did it.",
                "{d} is looking for some payback tonight. {a} took the last one with {last}.",
                "They know each other now. {a} got the win last time, and {d} has not forgotten {last}.",
                "You can bet {d} has watched the tape of {last} from their last meeting.");
            c.Register("story.scouted",
                "That is what beat {a} last time! Not tonight!",
                "{a} has seen the {finisher} before! Lesson learned!",
                "{a} was waiting for that all night. The {finisher} won't work twice!",
                "The same {finisher} that won it last time, and {a} was ready for it!",
                "You don't catch {a} with that again, {d}!");
            c.Register("story.squash",
                "This is one-sided. {d} hasn't been in this match for a second.",
                "{a} is not even breathing hard. This could be a short night.",
                "Somebody might have to think about stopping this. {a} is a level above.",
                "{d} has no answers. None.",
                "I'll be honest, {d} looks like someone in the wrong ring tonight.");
            c.Register("story.clinic",
                "Not a punch thrown so far. This is wrestling, folks.",
                "Two people playing chess out there. {arena} has gone quiet to watch.",
                "Hold for hold, counter for counter. Neither of them will give an inch.",
                "They are in no hurry at all. Every grip means something.",
                "This is how it used to be done. Look at the detail in every hold.");
            c.Register("story.sprint",
                "They have not stopped since the bell! Nobody can keep this up!",
                "This is a sprint! Blink and you will miss the finish!",
                "Neither of them came here to go long! This is all gas!",
                "What a pace! Somebody is going to make a mistake at this speed!",
                "They are wrestling like there is a train to catch!");
            c.Register("story.limb",
                "Look at what {a} is doing. The {part}, the {part}, always the {part}.",
                "{a} has picked a target. {d} may not have much of that {part} left by the end of this.",
                "Everything {a} does goes back to that {part}. This is cruel, and it is smart.",
                "{d} can barely use that {part} now, and {a} knows it.",
                "If {d} loses tonight, that {part} is going to be the reason.");
            c.Register("story.domination",
                "This has been all {a}. {d} is just trying to survive.",
                "{d} has been in trouble for most of this match. How much more can a body take?",
                "{a} owns this ring right now. {d} needs a miracle.",
                "I have lost count of how many times {d} has been put down. And {d} keeps getting up.",
                "Is there anything left in {d}? {a} has taken it all.");
            c.Register("story.war",
                "This one swings every couple of minutes! I have no idea who wins it!",
                "First one, then the other! This is turning into a war!",
                "They are taking turns hurting each other! Neither will back down!",
                "Every time you think you know who is winning, it changes!",
                "What a fight this has become! {a} on top for now, and I do mean for now!");
            c.Register("fireup",
                "{a} is FIRED UP! The {crowdNoun} {crowdReaction}!",
                "{a} shrugs it off! Here comes the comeback! {sellLine}",
                "{a} is up, slapping the mat, and {d} looks worried!",
                "The fire is lit! {a} is coming back! {beenThereLine}",
                "{a} won't stay down! Here comes the fire! {sellLine}",
                "Listen to {arena}! {a} feeds off the crowd and fires back!",
                "{d} hits as hard as anyone, and {a} is WALKING THROUGH IT!",
                "Something just changed in {a}'s eyes! {d} had better move!",
                "{a} blocks one! {a} blocks another! Here we go!",
                "Every person in {arena} is up! {a} is making the comeback!",
                "{a} has taken all of it, and now it is {d}'s turn! {sellLine}",
                "No more! {a} has had enough of this!",
                "There it is! {a} explodes out of the corner of this fight!",
                "{d} is backing up! When did you last see that? {a} is rolling!");
            c.Register("finisher.tease",
                "{a} goes for the {finisher}... NO! {d} escapes!",
                "{a} looks for the {finisher}, but {d} fights out of it!",
                "The {finisher}! No! {d} blocks it! The {crowdNoun} {crowdReaction}!",
                "{d} knew it was coming and wriggles free of the {finisher}!",
                "{a} sets up the {finisher}... countered! Not yet!",
                "Not the {finisher}! {d} slips out at the last second!");
            c.Register("exchange.start",
                "{a} stands in front of {d} with a dare. They trade shots!",
                "Here we go: {a} and {d} trading shots in the middle of the ring!",
                "{a} fires a shot, and {d} fires one back! Fighting spirit!",
                "They're just standing there, hitting each other! The {crowdNoun} {crowdReaction}!",
                "Test of will! {a} and {d} are trading shots!",
                "Strong Style! {a} tells {d} to hit as hard as possible!");
            c.Register("exchange.forearm",
                "{move} from {a}!",
                "{a} answers with {move}!",
                "{a} lights {d} up with {move}!",
                "Back and forth! {a} with {move}!",
                "{a} won't back down: {move}!",
                "WHACK! {move} from {a}!");
            c.Register("exchange.won",
                "{d} drops to a knee! {a} wins the exchange!",
                "{count} shots traded, and it's {d} who backs down first!",
                "{d} finally crumbles! {a} won the war of wills!",
                "{a} stands tall! {d} is down on one knee! The {crowdNoun} {crowdReaction}!",
                "That last one did it: {d} drops! {a} wins the test of will!",
                "{a} outlasts {d} in the strike exchange!");
            c.Register("plan.start",
                "Word from the back is that {a} came here to {plan}.",
                "Watch {a} tonight. The idea is to {plan}.",
                "{a} has a game plan: {plan}. We'll see if {d} lets that happen.",
                "You can tell {a} studied the tape. The plan is to {plan}.",
                "{a} wants to {plan} tonight. Smart or stubborn? We'll find out.");
            c.Register("plan.pays",
                "That's the plan working! {a} set out to {plan}, and {d} has no answer.",
                "{a} did the homework! The call to {plan} is paying off!",
                "This is exactly what {a} wanted: {plan}. It's working!",
                "{d} is in trouble. {a}'s game plan is spot on tonight!",
                "Look at that! {a} came to {plan}, and it is breaking {d} down.");
            c.Register("plan.backfires",
                "That plan is not working! {a} came to {plan}, and {d} is ready for it.",
                "{a} has the wrong idea tonight. Trying to {plan} is playing into {d}'s hands.",
                "{d} saw that coming. Time for {a} to think again.",
                "Stubborn from {a}! You don't {plan} against {d}.",
                "That is backfiring on {a}. {d} wants exactly this fight.");
            c.Register("stat.gas",
                "{d} is blowing hard, and {a} still looks fresh. That stamina is telling now!",
                "Deep water, and {a} is the one still swimming. {d} is running on fumes.",
                "Look at the legs on {d}. Gone! {a} has a whole tank left.",
                "This is where the roadwork pays. {a} has another gear and {d} doesn't.",
                "{a} is just getting started while {d} is sucking wind!");
            c.Register("stat.crowd",
                "Listen to them! The {crowdNoun} want {a} back in this, and here {a} comes!",
                "{a} was in trouble, but these people will not let it end that way!",
                "You can't teach that. {a} is feeding off the {crowdNoun}!",
                "Every voice is behind {a}, and you can see the life coming back!",
                "That's star power! The {crowdNoun} just lifted {a} off the floor.");
            c.Register("habit.ahead",
                "{a} is in front and doing it {a}'s way: the {move}!",
                "With the upper hand, {a} goes straight to the {move}.",
                "That's {a} on top. You knew the {move} was coming.",
                "{a} smells it now. {move} on {d}!",
                "{d} is reeling, and {a} knows just what to do: {move}!");
            c.Register("habit.hurt",
                "{a} is hurting, and reaches for the {move}!",
                "Backed into a corner, {a} answers with the {move}.",
                "That is how {a} fights when it goes wrong: {move}!",
                "{a} digs in and finds the {move}!",
                "Hurt or not, {a} is still throwing that {move}!");
            c.Register("habit.late",
                "Late in the match now, and {a} goes to the {move}.",
                "This is {a}'s plan for the home stretch: {move}!",
                "Deep into it, and here is that {move} from {a}.",
                "{a} saved something for now. The {move}!",
                "Here comes the finishing stretch from {a}: the {move}!");
            c.Register("fightingspirit",
                "{a} NO-SELLS IT! {a} is back up!",
                "{d} hits {move} and {a} just gets up! Fighting spirit!",
                "{a} absorbs it and rises! The {crowdNoun} {crowdReaction}!",
                "How is {a} standing?! Pure fighting spirit!",
                "{a} roars back up! {d} can't believe it!",
                "That should have been enough, but {a} pops right up!");
            c.Register("nearfall.rollup",
                "Small package by {a}! One...",
                "Quick roll-up from {a}! One...",
                "Sunset flip! {a} hooks {d}! One...",
                "{a} rolls {d} up out of nowhere! One...",
                "Schoolboy from {a}! One...",
                "{a} cradles {d}! One...");
            c.Register("nearfall.one", // cut short: the kickout is the call
                "{a} makes the cover! One...",
                "Cover! This should do it! One...",
                "{a} hooks the leg! One...",
                "That has to be all! One...",
                "{a} drops down on {d}! One...");
            c.Register("kickout.one",
                "Kickout at one! {a} is right back up.",
                "Only one! {a} kicks out immediately.",
                "One, and {a} powers out!",
                "{a} isn't going anywhere: kickout at one.",
                "That's just a one-count. {a} is fine.",
                "One! {a} shoves out.");
            c.Register("kickout.close",
                "TWO AND NINE-TENTHS! {a} kicked out at the last possible moment!",
                "{a} KICKS OUT! The {crowdNoun} {crowdReaction}! That was SO close!",
                "No! A fraction of a second! {a} is still alive!",
                "That was it! That was... NO! {a} got the shoulder up! {beenThereLine}",
                "The referee's hand was coming down for three! {a} kicks out!",
                "How close was that?! {a} kicks out at 2.9! {formerChampionLine}");

            // Tutorial explanation beats (first match only).
            c.Register("tutorial.momentum",
                "See those bars at the top? That's momentum. Win exchanges, fill the bar.",
                "Watch the momentum bars: whoever's is higher is in control, and big moves need a full bar.",
                "Momentum is everything. Every hit fills your bar; every counter drains it.");
            c.Register("tutorial.nearfall",
                "That's a near-fall: a pin attempt that almost ended it. The crowd lives for these.",
                "Near-falls build drama. Kick out at two and you get some momentum back.",
                "A near-fall! Nothing ends a match early. You have to wear an opponent down first.");
            c.Register("tutorial.finisher",
                "That's a finisher: only possible with high momentum. If the opponent's momentum is low, it ends the match.",
                "Finishers need a full momentum bar. Land one on a worn-down opponent and it's over.",
                "A finisher! If the other guy still has momentum left, a kickout is possible.");
            c.Register("tutorial.comeback",
                "See that? A comeback. Matches swing; nobody stays down forever.",
                "That's a comeback! Momentum shifts back and forth all match long.",
                "From trouble to control. That's how comebacks work: keep fighting.");
            c.Register("tutorial.finish",
                "That's how you win: build momentum, survive the near-falls, land the finisher.",
                "Your first win! Every match is built the same way: momentum, near-falls, finish.",
                "And that's the game. Better matches earn more stars, and stars build careers.");
        }

        static void RegisterCareerTemplates(TemplateComposer c)
        {
            c.Register("career.title_win",
                "{wrestler} defeats {opponent} to become the new {title}! {formerChampionLine}",
                "NEW CHAMPION! {wrestler} captures the {title} in a {stars}-star classic!",
                "{wrestler} climbs the mountain: {title}. {beenThereLine}",
                "Gold around the waist of {wrestler}! {opponent} couldn't hold on to the {title}.",
                "The {title} has a new home: {wrestler}. {returningLine}",
                "{wrestler} wins the {title}! Every doubter is quiet tonight.");
            c.Register("career.title_loss",
                "{wrestler}'s reign ends at the hands of {opponent}. The {title} changes hands.",
                "{opponent} dethrones {wrestler}! The {title} has a new owner.",
                "It's over: {wrestler} loses the {title} to {opponent}.",
                "A champion falls. {opponent} takes the {title} from {wrestler}.",
                "{wrestler} gave everything, but {opponent} leaves with the {title}.",
                "End of an era: {wrestler} is no longer {title}.");
            c.Register("career.fall",
                "{wrestler} is hurting. This is where legends are made.",
                "Hard times for {wrestler}. The question isn't the fall. It's how you get back up.",
                "{wrestler} is facing the toughest chapter of the career so far.",
                "The body is talking, and {wrestler} has to listen.",
                "Every great career has a valley. {wrestler} has reached theirs.",
                "{wrestler} is down. Not out. Down.");
            c.Register("career.comeback",
                "{wrestler} is back, and not the same competitor. {beenThereLine}",
                "The comeback is real: {wrestler} returns to {tier}. {returningLine}",
                "{wrestler} has climbed this mountain before. The path is familiar. {beenThereLine}",
                "They wrote this one off. {wrestler} is writing the next chapter. {formerChampionLine}",
                "Veteran's Resolve: {wrestler} is climbing again, faster this time.",
                "{wrestler} returns. The world remembers. {formerChampionLine}");
            c.Register("career.rivalry",
                "{wrestler} and {rival} cannot stay away from each other.",
                "The rivalry between {wrestler} and {rival} heats up.",
                "{rival} calls out {wrestler}. This isn't over.",
                "Another chapter in {wrestler} vs. {rival}.",
                "{wrestler} and {rival}: the feud that's defining {tier}.",
                "{rival} won't stop talking about {wrestler}. The fans want to see it again.");
            c.Register("career.grudge",
                "It's finally here: {wrestler} vs. {rival}, GRUDGE MATCH. One last time.",
                "Months of bad blood end tonight. {wrestler} and {rival}, no handshakes.",
                "The grudge match is signed. {wrestler} and {rival} settle it once and for all.",
                "{wrestler} vs. {rival}. Personal. Permanent. Tonight.",
                "No more talking. {wrestler} and {rival} meet in a grudge match.",
                "Everything has led to this: {wrestler} vs. {rival}, grudge match.");
            c.Register("career.release",
                "{promotion} has released {wrestler}. A step back, not the end.",
                "{wrestler} is a free agent after {promotion} lets them go.",
                "Contract not renewed: {wrestler} leaves {promotion}.",
                "{wrestler} is cut loose by {promotion}. Being knocked down is nothing new.",
                "Released. {wrestler} heads back down the ladder with something to prove.",
                "{promotion} and {wrestler} part ways. The road goes on.");
            c.Register("career.debut",
                "{wrestler} debuts in {tier}! {returningLine}",
                "A new face in {tier}: {wrestler} has arrived.",
                "{wrestler} steps into {tier} for the first time. The real test starts now.",
                "Welcome to {tier}, {wrestler}. {beenThereLine}",
                "{wrestler} makes a {tier} debut tonight. Everyone's watching.",
                "Bigger crowds, brighter lights: {wrestler} debuts in {tier}. {formerChampionLine}");
        }
    }
}
