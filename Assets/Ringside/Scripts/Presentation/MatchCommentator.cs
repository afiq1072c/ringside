using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.Sim.Commentary;

namespace Ringside.Presentation
{
    /// <summary>A line and the kind of event it is about (which decides the moment it is said).</summary>
    public struct SpokenLine { public string Text, Detail; public MatchEventType When; }

    /// <summary>
    /// Picks what the booth says each tick, most important event first: one or two lines at the moments that matter, and now
    /// and then a word about a routine move when it has been quiet. Moves are named by the animation on screen.
    /// </summary>
    public sealed class MatchCommentator
    {
        /// <summary>What the booth has said lately, over all matches: a line is not used again until most of the others have been.</summary>
        static readonly List<string> Heard = new List<string>();
        readonly CommentaryBank _bank;
        readonly MatchCommentaryContext _ctx;
        readonly Random _rng;
        bool _bankFailed;
        readonly List<string> _story;
        int _quietTicks;
        int _storySaid, _storyTick = Balance.StoryBoothFirstTick;

        public MatchCommentaryContext Context => _ctx;

        public MatchCommentator(MatchConfig cfg, MatchPresentationOptions opts)
        {
            _bank = new CommentaryBank(cfg.Seed ^ 0x5eed);
            _bank.Composer.History = Heard;
            _ctx = new MatchCommentaryContext { Config = cfg, Tutorial = opts.Tutorial };
            if (opts.CommentarySlots != null) foreach (var kv in opts.CommentarySlots) _ctx.ExtraSlots[kv.Key] = kv.Value;
            if (!string.IsNullOrEmpty(opts.ArenaName) && !_ctx.ExtraSlots.ContainsKey("arena")) _ctx.ExtraSlots["arena"] = opts.ArenaName;
            _rng = new Random(cfg.Seed * 31 + 7);
            _story = new List<string>(opts.StoryLines ?? new List<string>());
        }

        public static int Priority(MatchEventType t)
        {
            switch (t)
            {
                case MatchEventType.Pin: case MatchEventType.Submission: return 100;
                case MatchEventType.MatchEnd: return 99;
                case MatchEventType.Fall: return 98;
                case MatchEventType.FallStart: return 72;
                case MatchEventType.TimeLimit: case MatchEventType.CountOut: case MatchEventType.Disqualification: return 100;
                case MatchEventType.Overtime: return 97;
                case MatchEventType.Blood: return 74;
                case MatchEventType.Weapon: return 73;
                case MatchEventType.Finisher: return 90;
                case MatchEventType.PinSave: return 88;
                case MatchEventType.NearFall: return 85;
                case MatchEventType.Kickout: return 80;
                case MatchEventType.HotTag: return 75;
                case MatchEventType.Reversal: return 70;
                case MatchEventType.Dive: case MatchEventType.BarricadeWhip: case MatchEventType.ApronSpot: return 70;
                case MatchEventType.DoubleTeam: return 68;
                case MatchEventType.Signature: return 65;
                case MatchEventType.Tag: return 60;
                case MatchEventType.Comeback: return 55;
                case MatchEventType.TraitFired: return 50;
                case MatchEventType.RollOut: case MatchEventType.ReturnToRing: return 50;
                case MatchEventType.FloorBrawl: return 42;
                case MatchEventType.Intervention: return 48;
                case MatchEventType.Counter: return 45;
                case MatchEventType.RefCount: return 45;
                case MatchEventType.Move: return 41;
                case MatchEventType.Interaction: return 40;
                case MatchEventType.PhaseChange: return 30;
                case MatchEventType.StreakBreaker: return 10;
                default: return CommentaryBank.Priority(t); // match-structure events (cut-offs, fire-ups, teases...)
            }
        }

        /// <summary>Events nobody saw (resolved off screen): remembered for the loss reasons, nothing is said.</summary>
        public void Note(IList<MatchEvent> events) { foreach (var e in events) _bank.NoteHit(e); }

        static bool IsNamedCounter(MatchEvent e) => (e.Type == MatchEventType.Counter || e.Type == MatchEventType.Reversal) && e.Depth > 0 && !string.IsNullOrEmpty(e.CounterOf);

        /// <summary>A moment worth a line: the match turned, or something big landed.</summary>
        static bool Matters(IList<MatchEvent> events)
        {
            foreach (var e in events)
            {
                if (e.Type != MatchEventType.Counter && Priority(e.Type) >= 55) return true;
                if (e.Detail == MatchSimulator.CountedAlone) return true; // one man is being counted out
                if (e.Type == MatchEventType.Interaction && e.Hit && MoveCatalog.ByName(e.MoveName) is MoveDef mv && mv.IsBig) return true;
            }
            return false;
        }

        /// <summary>Up to <paramref name="max"/> lines for one tick's events, most important first; none for a routine tick unless
        /// the booth has been quiet. <paramref name="shown"/>: sim move name to the animation it is shown as this tick.</summary>
        public List<SpokenLine> LinesFor(IList<MatchEvent> events, double crowd, IDictionary<string, string> shown = null, int max = 2)
        {
            _ctx.Crowd = crowd;
            _ctx.ShownAs = shown;
            var landed = FightCut.MainOf(events);
            _ctx.LandedMove = landed != null && landed.Hit ? landed.MoveName : null;
            _ctx.LandedBy = landed != null ? landed.Actor : -1;
            bool speak = Matters(events) || _quietTicks >= Balance.CommentaryQuietTicks || (events.Count > 0 && events[0].Tick <= 1);
            var sorted = new List<MatchEvent>(events);
            // A counter that was itself countered never landed: only the last one is on screen as a move.
            int last = 0;
            foreach (var e in events) if (IsNamedCounter(e)) last = Math.Max(last, e.Depth);
            sorted.RemoveAll(e => IsNamedCounter(e) && e.Depth < last);
            sorted.Sort((a, b) => Priority(b.Type).CompareTo(Priority(a.Type)));
            var lines = new List<SpokenLine>();
            void Add(string text, MatchEventType when, string detail = "") { if (!string.IsNullOrEmpty(text) && !lines.Exists(l => l.Text == text)) lines.Add(new SpokenLine { Text = text, When = when, Detail = detail }); }
            bool hotTag = false;
            foreach (var e in events)
            {
                if (e.Type == MatchEventType.HotTag) hotTag = true;
                _bank.NoteHit(e);
            }
            // A finisher that ends the match is called before the count, not after it.
            int fin = sorted.FindIndex(e => e.Type == MatchEventType.Finisher);
            int end = sorted.FindIndex(e => e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission || e.Type == MatchEventType.Fall);
            if (end >= 0 && fin > end) { var f = sorted[fin]; sorted.RemoveAt(fin); sorted.Insert(end, f); }
            foreach (var e in sorted)
            {
                if (lines.Count >= max) break;
                if (hotTag && e.Type == MatchEventType.Tag) continue;
                // The tutorial's two hints hang on a plain tick.
                if (e.Type == MatchEventType.Tick && _ctx.Tutorial) { Add(FromBank(e), e.Type); continue; }
                if (!speak) continue;
                int pr = Priority(e.Type);
                if (pr == 0) continue;
                bool chairStopped = lines.Count == 1 && lines[0].When == MatchEventType.Weapon && (e.Type == MatchEventType.Counter || e.Type == MatchEventType.Reversal);
                if (lines.Count > 0 && pr < 60 && !chairStopped) break; // a second line only for big beats, or to say the chair never landed
                string line = FromBank(e);
                if (string.IsNullOrEmpty(line)) line = CommentaryBank.CapitalizeSentences(Fallback(e));
                Add(line, e.Type, e.Detail);
            }
            // A quiet moment: what the booth sees at ringside goes in front of one more routine hold.
            if (_storySaid < Balance.StoryBoothLines && _story.Count > 0 && events.Count > 0 && events[0].Tick >= _storyTick && Priority(sorted[0].Type) <= 45)
            {
                int k = _rng.Next(_story.Count);
                lines.Clear(); Add(_story[k], MatchEventType.Tick);
                _story.RemoveAt(k); _storySaid++; _storyTick = events[0].Tick + Balance.StoryBoothGapTicks;
            }
            _quietTicks = lines.Count > 0 ? 0 : _quietTicks + 1;
            return lines;
        }

        string FromBank(MatchEvent e)
        {
            if (_bankFailed) return "";
            try { return _bank.ForEvent(e, _ctx); }
            catch (Exception ex)
            {
                _bankFailed = true;
                UnityEngine.Debug.LogWarning("[Ringside] CommentaryBank.ForEvent threw; using fallback lines. " + ex.Message);
                return "";
            }
        }

        string N(int slot) => slot >= 0 ? _ctx.NameOf(slot) : "";
        string Pick(params string[] options) => options[_rng.Next(options.Length)];

        string MoveLabel(MatchEvent e)
        {
            if (e.MoveName == MoveCatalog.FinisherMoveId)
            {
                var w = e.Actor >= 0 ? (e.Actor < 2 ? _ctx.Config.TeamA : _ctx.Config.TeamB) : null;
                int i = e.Actor % 2;
                return w != null && i < w.Count ? w[i].FinisherName : "finisher";
            }
            if (string.IsNullOrEmpty(e.MoveName)) return "a move";
            return _ctx.WordsFor(e.MoveName).Split('|')[0];
        }

        string Fallback(MatchEvent e)
        {
            string a = N(e.Actor), t = N(e.Target);
            switch (e.Type)
            {
                case MatchEventType.Pin: return Pick($"ONE! TWO! THREE! {a} wins it!", $"It's over! {a} pins {t}!", $"{a} gets the three count!");
                case MatchEventType.Submission: return Pick($"{t} TAPS OUT! {a} wins!", $"{a} makes {t} submit!");
                case MatchEventType.Fall: return e.Detail == "submission" ? Pick($"{t} taps! {a} takes the fall!") : Pick($"Three! {a} takes the fall!");
                case MatchEventType.FallStart: return Pick("And we go again!");
                case MatchEventType.TimeLimit: return Pick($"Time! {a} wins on falls!");
                case MatchEventType.CountOut: return Pick($"Ten! {t} is counted out! {a} wins!");
                case MatchEventType.Disqualification: return Pick($"{t} is disqualified! {a} wins!");
                case MatchEventType.Overtime: return Pick("Level at time: sudden death!");
                case MatchEventType.Weapon: return Pick($"{a} has a weapon!");
                case MatchEventType.Blood: return Pick($"{a} is busted open!");
                case MatchEventType.Finisher: return Pick($"{a} hits the {e.MoveName}!", $"The {e.MoveName}! {a} connects!", $"{a} plants {t} with the {e.MoveName}!");
                case MatchEventType.NearFall: return Pick($"Cover! One... two...", $"{a} hooks the leg!", $"{a} goes for the pin!");
                case MatchEventType.PinSave: return e.Detail == MatchSimulator.PinSaveCutOff ? Pick($"{a} is cut off!") : Pick($"{a} breaks it up!");
                case MatchEventType.Kickout: return Pick($"{a} KICKS OUT at two!", $"No! {a} survives!", $"Two and a half! {a} is still alive!");
                case MatchEventType.HotTag: return Pick($"HOT TAG! {a} comes in like a house on fire!", $"There's the tag! {a} is in and rolling!");
                case MatchEventType.Tag: return Pick($"{a} tags in {t}.", $"Tag made: {t} is legal.");
                case MatchEventType.Reversal: return Pick($"Reversal! {a} turns it around!", $"{a} reads it and reverses!");
                case MatchEventType.Counter: return Pick($"{a} counters!", $"{a} blocks and fires back!", $"Not this time: {a} saw it coming.", $"{a} turns it aside!", $"{a} is one step ahead!", $"No good: {a} had that read.", $"{a} shuts that down and answers!", $"{t} comes up empty against {a}!", $"{a} slips it and takes over!");
                case MatchEventType.DoubleTeam: return Pick($"Double-team! {e.MoveName}!", "Both partners in on it!");
                case MatchEventType.Signature:
                    string sig = !string.IsNullOrEmpty(e.Detail) ? e.Detail : e.MoveName.ToLowerInvariant();
                    return Pick($"That's {a}'s signature, the {sig}!", $"{a} goes to the signature! The {sig}!");
                case MatchEventType.Comeback: return Pick($"{a} is fighting back!", $"Here comes {a}!");
                case MatchEventType.TraitFired: return $"{a}: {SplitWords(e.Detail)}!";
                case MatchEventType.Intervention:
                    switch (e.Detail)
                    {
                        case MatchSimulator.KindPepTalk: return $"A word from the corner fires up {a}!";
                        case MatchSimulator.KindCallFinish: return "The corner is calling for the finish!";
                        case MatchSimulator.KindBrace: return $"The corner warns {a}: watch the counter!";
                        case MatchSimulator.KindWorkPart: return $"The corner wants {a} on that {e.BodyPart.ToString().ToLowerInvariant()}!";
                        default: return $"{a} changes tactics.";
                    }
                case MatchEventType.Interaction:
                    if (!e.Hit) return Pick($"{a} misses with {MoveLabel(e)}.", $"{t} slips away from {MoveLabel(e)}.");
                    if (e.MoveName == MoveCatalog.Taunt.Name) return Pick($"{a} plays to the crowd!", $"{a} soaks it in.");
                    if (e.MoveName == MoveCatalog.Grapple.Name) return Pick($"{a} grinds {t} down with a hold.", $"{a} slows the pace with a grapple.");
                    switch (e.MoveName)
                    {
                        case "Lock-Up": return Pick($"Collar and elbow: {a} and {t} lock up.", $"They tie up in the middle, {a} pushing forward.", $"{a} and {t} lock up.");
                        case "Clean Break": return Pick($"{a} gives a clean break off the ropes.", $"Clean break from {a}. Respect.", $"{a} backs off and lets {t} go.");
                        case "Standoff": return Pick($"Standoff! {a} and {t} reset.", $"They break apart and size each other up.", $"Neither one gives an inch. Standoff.");
                        case "Side Headlock": return Pick($"{a} cinches in a side headlock.", $"Side headlock from {a}, wrenching on {t}.", $"{a} grabs a headlock.");
                        case "Wristlock": return Pick($"{a} twists {t} into a wristlock.", $"Wristlock, {a} working the arm.", $"{a} takes the wrist.");
                        case "Arm Drag": return Pick($"Arm drag! {a} takes {t} over.", $"{a} with a crisp arm drag.", $"{t} goes flying off an arm drag.");
                        case "Hip Toss": return Pick($"Hip toss from {a}!", $"{a} tosses {t} over the hip.", $"{t} goes over with a hip toss.");
                        case "Shoulder Block": return Pick($"{a} runs {t} over with a shoulder block.", $"Shoulder block! {a} doesn't budge.", $"{a} drops {t} with a shoulder tackle.");
                    }
                    {
                        string m = MoveLabel(e);
                        return Pick($"{a} with {m}.", $"{m} from {a}!", $"{a} lands {m} on {t}.", $"{a} goes to {m}.", $"{a} catches {t} with {m}.", $"{t} takes {m} from {a}.");
                    }
                case MatchEventType.Surprise: return e.Detail == MatchSimulator.SurpriseAtOne ? "" : "I did not see that coming!";
                case MatchEventType.PhaseChange: return e.Detail == "FinishWindow" ? "We're down to the closing stretch!" : "";
                default: return "";
            }
        }

        static string SplitWords(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && char.IsUpper(s[i])) sb.Append(' ');
                sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }
}
