using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.Sim.Commentary;

namespace Ringside.Presentation
{
    /// <summary>
    /// Picks what the booth says each tick: asks CommentaryBank.ForEvent for the most important events
    /// first, and falls back to a short play-by-play line so the feed ALWAYS shows something every tick
    /// (design constraint: every tick has a visible reaction).
    /// </summary>
    public sealed class MatchCommentator
    {
        readonly CommentaryBank _bank;
        readonly MatchCommentaryContext _ctx;
        readonly Random _rng;
        bool _bankFailed;
        readonly List<string> _story;
        int _storySaid, _storyTick = Balance.StoryBoothFirstTick;

        public MatchCommentaryContext Context => _ctx;

        public MatchCommentator(MatchConfig cfg, MatchPresentationOptions opts)
        {
            _bank = new CommentaryBank(cfg.Seed ^ 0x5eed);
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
                case MatchEventType.TimeLimit: return 100;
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

        /// <summary>Up to <paramref name="max"/> lines for one tick's events, most important first. Never empty if events exist.</summary>
        public List<string> LinesFor(IList<MatchEvent> events, double crowd, int max = 2)
        {
            _ctx.Crowd = crowd;
            var sorted = new List<MatchEvent>(events);
            sorted.Sort((a, b) => Priority(b.Type).CompareTo(Priority(a.Type)));
            var lines = new List<string>();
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
                if (e.Type == MatchEventType.Tick && _ctx.Tutorial) { string hint = FromBank(e); if (!string.IsNullOrEmpty(hint)) lines.Add(hint); continue; }
                int pr = Priority(e.Type);
                if (pr == 0) continue;
                if (lines.Count > 0 && pr < 60) break; // a second line only for big beats
                string line = FromBank(e);
                if (string.IsNullOrEmpty(line)) line = CommentaryBank.CapitalizeSentences(Fallback(e));
                if (!string.IsNullOrEmpty(line) && !lines.Contains(line)) lines.Add(line);
            }
            // A quiet moment: what the booth sees at ringside goes in front of one more routine hold.
            if (_storySaid < Balance.StoryBoothLines && _story.Count > 0 && events.Count > 0 && events[0].Tick >= _storyTick && Priority(sorted[0].Type) <= 45)
            {
                int k = _rng.Next(_story.Count);
                lines.Clear(); lines.Add(_story[k]);
                _story.RemoveAt(k); _storySaid++; _storyTick = events[0].Tick + Balance.StoryBoothGapTicks;
            }
            if (lines.Count == 0 && events.Count > 0) lines.Add(Filler(events));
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
            // The bank's wording carries the article ("an elbow drop", "a DDT"); take one of its variants.
            var forms = CommentaryBank.MoveDescription(e.MoveName).Split('|');
            return forms[_rng.Next(forms.Length)];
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
                case MatchEventType.PhaseChange: return e.Detail == "FinishWindow" ? "We're down to the closing stretch!" : "";
                default: return "";
            }
        }

        string Filler(IList<MatchEvent> events)
        {
            foreach (var e in events)
                if (e.Type == MatchEventType.RefCount || e.Type == MatchEventType.FloorBrawl || e.Type == MatchEventType.RollOut)
                    return Pick("They're still scrapping on the floor.", "Neither one is in a hurry to get back in.", "It's getting ugly out there.", "The referee wants this back inside.");
            return Pick("Both wrestlers circle.", "A feeling-out moment.", "The crowd waits for the next exchange.", "They lock eyes in the center of the ring.");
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
