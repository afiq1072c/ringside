using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Data;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Your locker: the story, the wrestler, the road ahead, health, stats and everything about them.</summary>
    public sealed partial class BookScreen
    {
        VisualElement YoungLionCard()
        {
            var y = S.YoungLion;
            var c = UiKit.Card(UiKit.Paper, 16);
            c.Add(UiKit.Section("Young Lion", UiKit.Red));
            c.Add(UiKit.Text("Losses are expected. Match quality is what counts.", 19, null, true));
            c.Add(UiKit.Bar("Dojo", Mathf.Clamp01(y.Matches / (float)Balance.YoungLionMatches), UiKit.Red, 320,
                            Mathf.Min(y.Matches, Balance.YoungLionMatches) + " / " + Balance.YoungLionMatches + " matches"));
            c.Add(UiKit.Text((y.Matches == 0 ? "No matches yet" : y.Matches + (y.Matches == 1 ? " match · " : " matches · ") + UiFormat.Record(y.Wins, y.Matches - y.Wins)
                             + " · " + (y.TotalStars / y.Matches).ToString("0.0") + " stars a match")
                             + " · beat your classmate in the graduation match to leave (week " + Balance.YoungLionMaxWeeks + " at the latest)", 15, UiKit.Muted));
            return c;
        }

        VisualElement ExcursionCard()
        {
            var x = S.Excursion;
            int left = Math.Max(0, x.EndWeek - C.Week);
            var c = UiKit.Card(UiKit.Paper, 16);
            c.Add(UiKit.Section("On excursion", UiKit.Red));
            c.Add(UiKit.Text("Far from home, learning. Losses cost nothing.", 19, null, true));
            c.Add(UiKit.Bar("Tour", Mathf.Clamp01(1f - left / (float)Balance.ExcursionWeeks), UiKit.Red, 320, left + " week" + (left == 1 ? "" : "s") + " left"));
            c.Add(UiKit.Text((x.Matches == 0 ? "No matches abroad yet" : x.Matches + (x.Matches == 1 ? " match abroad · " : " matches abroad · ") + UiFormat.Record(x.Wins, x.Matches - x.Wins)
                             + " · " + (x.TotalStars / x.Matches).ToString("0.0") + " stars a match")
                             + ". Better matches teach more.", 15, UiKit.Muted));
            return c;
        }

        VisualElement SeasonCard()
        {
            var g = C.Season;
            var c = UiKit.Card(UiKit.Paper, 14);
            c.Add(UiKit.Section("Season " + g.Number, UiKit.Red));
            c.Add(UiKit.Text(C.SeasonTask(), 19, null, true));
            int left = C.SeasonWeeksLeft;
            c.Add(UiKit.Bar("Goal", Mathf.Clamp01(g.Progress / (float)Mathf.Max(1, g.Target)), UiKit.Red, 320, Mathf.Min(g.Progress, g.Target) + " / " + g.Target));
            c.Add(UiKit.Text(left <= 1 ? "Deadline: this week" : "Deadline: " + left + " weeks", 15, left <= 3 ? UiKit.Red : UiKit.Muted, left <= 3));
            C.Form(out int wins, out int matches);
            if (C.Player.Tier > 0 && !C.IsYoungLion && matches > 0)
                c.Add(UiKit.Text("Form: " + wins + " wins in the last " + matches + (C.InForm ? "" : ". No bigger company will call until you win more."), 15, C.InForm ? UiKit.Muted : UiKit.Red, !C.InForm));
            if (C.WornPenalty > 0)
                c.Add(UiKit.Text("Worn down: -" + C.WornPenalty + " to every stat until you rest.", 15, UiKit.Red, true));
            return c;
        }

        /// <summary>The story: what it is waiting for, and every chapter so far to watch again.</summary>
        VisualElement StoryCard()
        {
            var c = UiKit.Card(UiKit.Ink, 12);
            c.Add(UiKit.Section("The story", UiKit.Red));
            string goal = C.StoryGoalNow();
            var note = C.StoryNoteNow(out _);
            App.StoryNewsRead();
            if (note.HasValue)
            {
                if (note.Value.From.Length > 0) c.Add(UiKit.Text(note.Value.From, 14, UiKit.Red, true));
                var said = UiKit.Text(note.Value.From.Length > 0 ? "\u201C" + note.Value.Text + "\u201D" : note.Value.Text, 19, UiKit.Paper);
                if (note.Value.From.Length == 0) said.style.unityFontStyleAndWeight = FontStyle.Italic; // the manager, telling it
                said.style.marginBottom = 4;
                c.Add(said);
            }
            c.Add(UiKit.Text(goal ?? "\u201C" + StoryScript.KiteLine + "\u201D", note.HasValue ? 16 : 19, note.HasValue ? UiKit.Yellow : UiKit.Paper, true));
            if (C.HeirRunning ? C.Player.Matches > 0 : C.StoryRunning && C.StorySeen(StoryChapter.LearnToFall))
            {
                var bond = UiKit.Text((C.HeirRunning ? C.HeirStar.Name : "You") + " and " + C.Player.Name + ": " + C.StoryBondName.ToLowerInvariant(), 16, UiKit.Paper, true);
                bond.tooltip = "How the two " + (C.HeirRunning ? "of them" : "of you") + " get on. Your answers in the story move it. When it goes well, a lost match costs less confidence.";
                bond.style.marginTop = 6; c.Add(bond);
            }
            var row = UiKit.Row(); row.style.marginTop = 6;
            foreach (var ch in StoryScript.Order)
            {
                if (!C.StorySeen(ch) || ch == StoryChapter.LastNight) continue;
                var chapter = ch;
                var b = UiKit.Button(StoryScript.TitleOf(ch), () => { if (!App.Busy) StoryPlayer.Again(App, chapter); }, UiKit.PaperDim, null, 14);
                b.tooltip = "Watch this chapter again.";
                row.Add(b);
            }
            c.Add(row);
            return c;
        }

        void YouPage(VisualElement page)
        {
            var p = C.Player;
            var tp = C.GetTierProgress();
            var pd = PresetWrestlers.Promotion(S.HomePromotionId);

            page.Add(StoryCard()); // first: it is what the player is here for
            if (C.FeudLine.Length > 0) page.Add(UiKit.Text(C.FeudLine, 16, UiKit.Yellow, true));

            // ---- portrait + identity, beside the road ahead
            var head = UiKit.Card(UiKit.Paper, 16);
            var hr = UiKit.Row(); hr.style.flexWrap = Wrap.NoWrap; hr.style.alignItems = Align.FlexStart;
            var face = UiKit.Column(); face.style.alignItems = Align.Center; face.style.flexShrink = 0;
            face.Add(LookPreview.Build(WrestlerLook.Of(p), 0.7f, p.Archetype, p.Name));
            face.Add(UiKit.Button("Change look", App.ShowRestyle, UiKit.PaperDim, null, 13));
            hr.Add(face);
            var id = UiKit.Column(); id.style.marginLeft = 16; id.style.flexShrink = 1; id.style.minWidth = 0;
            id.Add(UiKit.Text(p.Name, 38, null, true));
            if (!string.IsNullOrEmpty(p.Nickname)) id.Add(UiKit.Text("\u201C" + p.Nickname + "\u201D", 20, UiKit.Red, true));
            id.Add(UiKit.Text(UiFormat.ArchetypeName(p.Archetype) + " · age " + p.Age + " · finisher: " + p.FinisherName + " (" + p.FinisherType + ")" +
                                (string.IsNullOrEmpty(p.SignatureName) ? "" : " · signature: " + p.SignatureName), 17, UiKit.Muted));
            id.Add(UiKit.Text(UiFormat.TierLabel(p.Tier) + (pd != null ? " · " + pd.Name : ""), 18, null, true));
            if (C.IsYoungLion) id.Add(UiKit.Chip("YOUNG LION", UiKit.Red, UiKit.Paper));
            else if (C.IsOnExcursion) id.Add(UiKit.Chip("ON EXCURSION", UiKit.Red, UiKit.Paper));
            if (S.SimpleMode) id.Add(UiKit.Chip("SIMPLE MODE", UiKit.Teal));
            if (S.Generation > 0) id.Add(UiKit.Chip("Generation " + (S.Generation + 1) + " (legacy rookie)", UiKit.Teal));
            hr.Add(id);
            hr.Add(UiKit.Grow());
            if (C.VeteransResolve)
            {
                var vr = UiKit.Card(UiKit.Yellow, 12);
                vr.style.width = 220; vr.style.flexShrink = 0;
                vr.Add(UiKit.Text("VETERAN'S RESOLVE", 22, UiKit.Red, true));
                vr.Add(UiKit.Text("You've been here before. Gains are bigger, the road is shorter, and the world remembers.", 14));
                hr.Add(vr);
            }
            head.Add(hr);

            // progress to next tier (visibly SHORTER on a second climb)
            var road = UiKit.Column();
            road.Add(C.IsYoungLion ? YoungLionCard() : C.IsOnExcursion ? ExcursionCard() : ProgressCard(tp));
            if (!S.Goal.Active && C.Season.Active) road.Add(SeasonCard());
            page.Add(Columns(head, road));
            // ---- career health
            var (healthText, healthColor) = UiFormat.CareerHealth(p);
            var hc = UiKit.Card(UiKit.Paper, 14);
            var hrow = UiKit.Row();
            var dot = new VisualElement(); dot.style.width = 22; dot.style.height = 22; dot.style.backgroundColor = healthColor;
            UiKit.Border(dot, 3, UiKit.Ink); UiKit.Radius(dot, 11); dot.style.marginRight = 10;
            hrow.Add(dot);
            hrow.Add(UiKit.Text("CAREER HEALTH: " + healthText, 19, null, true));
            hc.Add(hrow);
            hc.Add(UiKit.Bar("Wear", p.Wear / (float)Balance.WearMax, p.Wear >= Balance.UiWearDanger ? UiKit.Red : p.Wear >= Balance.UiWearWarn ? UiKit.Orange : UiKit.Green, 320, p.Wear + "/" + Balance.WearMax));
            hc.Add(UiKit.Bar("Confidence", p.Confidence / (float)Balance.ConfidenceMax, UiKit.Blue, 320, p.Confidence.ToString()));
            if (p.Injury.WeeksRemaining > 0 || p.Injury.StatPenalty > 0)
                hc.Add(UiKit.Text("Injury: " + p.Injury.Description + " · " + p.Injury.WeeksRemaining + " weeks · -" + p.Injury.StatPenalty + " stats", 15, UiKit.Red, true));

            // ---- stats + numbers
            var sc = UiKit.Card(UiKit.Paper, 14);
            sc.Add(UiKit.Section("Stats (now / your cap)"));
            foreach (StatType st in Enum.GetValues(typeof(StatType)))
            {
                var bar = UiKit.Bar(UiFormat.StatName(st), p.Stat(st) / 100f, UiFormat.StatColor(st), 180, CapText(p.Stat(st), CareerManager.TrainCap(S, st)));
                bar.tooltip = UiFormat.StatName(st) + ": " + StatTip(st);
                sc.Add(bar);
            }
            var nc = UiKit.Card(UiKit.Paper, 14);
            nc.Add(UiKit.Section("Numbers"));
            nc.Add(UiKit.KeyValue("Popularity", p.TierPopularity[p.Tier] + " / 100 at this tier"));
            nc.Add(UiKit.KeyValue("Prestige", p.Prestige.ToString("0.0")));
            nc.Add(UiKit.KeyValue("Legacy", p.Legacy.ToString()));
            nc.Add(UiKit.KeyValue("Record", UiFormat.Record(p.Wins, p.Losses) + " (" + p.Matches + " matches)"));
            nc.Add(UiKit.KeyValue("Streak", p.WinStreak > 0 ? UiFormat.Count(p.WinStreak, "win", "wins") : p.LosingStreak > 0 ? UiFormat.Count(p.LosingStreak, "loss", "losses") : "-"));
            nc.Add(UiKit.KeyValue("Titles won", p.TitlesWon.ToString()));
            nc.Add(UiKit.KeyValue("Best match", p.BestStars > 0 ? UiKit.Stars(p.BestStars) : "-"));
            nc.Add(UiKit.KeyValue("Falls", p.FallsThisWrestler.ToString()));
            page.Add(Columns(hc, sc, nc));

            // ---- traits
            var tc = UiKit.Card(UiKit.Paper, 14);
            tc.Add(UiKit.Section("Traits"));
            foreach (var t in p.Traits)
            {
                var r = UiKit.Row();
                r.Add(UiKit.Chip(UiFormat.TraitName(t), UiFormat.IsVeteranTrait(t) ? UiKit.Yellow : UiKit.PaperDim));
                if (UiFormat.IsVeteranTrait(t)) r.Add(UiKit.Chip("VETERAN", UiKit.Red, UiKit.Paper));
                r.Add(UiKit.Text(UiFormat.TraitBlurb(t), 14, UiKit.Muted));
                tc.Add(r);
            }
            tc.Add(UiKit.Section("Their story (narrative traits)"));
            tc.Add(UiKit.KeyValue("Hometown", p.Hometown));
            tc.Add(UiKit.KeyValue("Dream", p.Dream));
            tc.Add(UiKit.KeyValue("Fear", p.Fear));
            tc.Add(UiKit.KeyValue("Taunt", p.Taunt));
            page.Add(tc);

            // ---- been there
            var bc = UiKit.Card(UiKit.Paper, 14);
            bc.Add(UiKit.Section("Been there"));
            var br = UiKit.Row();
            for (int t = 0; t < Balance.TierCount; t++)
            {
                bool been = t < p.BeenThere.Count && p.BeenThere[t];
                br.Add(UiKit.Chip(UiFormat.TierName(t) + (been ? ": reached" : ": not yet"), been ? UiFormat.TierColor(t) : UiKit.PaperDim));
            }
            bc.Add(br);
            if (S.NotableHistory.Count > 0)
            {
                bc.Add(UiKit.Section("The world remembers"));
                foreach (var n in S.NotableHistory) bc.Add(UiKit.Text("• " + UiFormat.Notable(n, S.World), 14));
            }
            page.Add(bc);

            // ---- status: contract, titles, tournament, marked man, partner, protégé, final run
            var st2 = UiKit.Card(UiKit.Paper, 14);
            st2.Add(UiKit.Section("Status"));
            st2.Add(UiKit.KeyValue("Contract", ContractText()));
            if (!string.IsNullOrEmpty(S.CurrentTitleId)) st2.Add(UiKit.KeyValue("Champion", TitleName(S.CurrentTitleId), UiKit.Red));
            if (!string.IsNullOrEmpty(S.CurrentTagTitleId)) st2.Add(UiKit.KeyValue("Tag champion", TitleName(S.CurrentTagTitleId), UiKit.Red));
            if (S.Tournament.Active) st2.Add(UiKit.KeyValue("Tournament", S.Tournament.Name + " · " + UiFormat.Record(S.Tournament.Wins, S.Tournament.Losses) + (S.Tournament.InFinal ? " · IN THE FINAL" : "")));
            if (S.MarkedMan.Active) st2.Add(UiKit.KeyValue("Marked man", "Tougher opponents for " + S.MarkedMan.MatchesRemaining + " more matches", UiKit.Orange));
            if (S.Partner.Active) st2.Add(UiKit.KeyValue("Tag partner", S.Partner.Name + " · trust " + S.Partner.Trust + (S.Partner.InjuredWeeks > 0 ? " · injured" : "")));
            if (S.Protege.Active) st2.Add(UiKit.KeyValue("Protégé", S.Protege.Name + " (" + UiFormat.ArchetypeName(S.Protege.Archetype) + ")"));
            if (S.FinalRun.Active) st2.Add(UiKit.KeyValue("Farewell run", S.FinalRun.WeeksRemaining + " weeks left", UiKit.Red));
            page.Add(st2);
            if (S.Goal.Active)
            {
                var gc = UiKit.Card(UiKit.Yellow, 14);
                gc.Add(UiKit.Section(CareerManager.GoalTitle(S.Goal.Kind)));
                gc.Add(UiKit.Text(CareerManager.GoalTask(S.Goal.Kind), 15));
                gc.Add(UiKit.KeyValue("So far", S.Goal.Progress + " of " + S.Goal.Target + " · " + Math.Max(0, S.Goal.EndWeek - S.Week) + " weeks left"));
                page.Add(gc);
            }
            if (S.Stable.Active) page.Add(StableCard());
        }

        VisualElement StableCard()
        {
            var st = S.Stable;
            var c = UiKit.Card(UiKit.Paper, 14);
            c.Add(UiKit.Section(st.Name));
            c.Add(UiKit.KeyValue("Leader", st.PlayerLeads ? "You" : C.WrestlerName(st.LeaderId)));
            var members = new List<string>();
            foreach (var id in st.MemberIds) if (st.PlayerLeads || id != st.LeaderId) members.Add(C.WrestlerName(id));
            c.Add(UiKit.KeyValue("With you", string.Join(", ", members)));
            c.Add(UiKit.KeyValue("Standing", st.Standing + " of 100" + (st.Standing <= Balance.StableKickAt + 15 ? " · on thin ice" : ""), st.Standing <= Balance.StableKickAt + 15 ? UiKit.Red : (Color?)null));
            var foes = new List<string>();
            foreach (var id in st.RivalIds) foes.Add(C.WrestlerName(id));
            c.Add(UiKit.KeyValue("Feud", st.RivalName + " (" + string.Join(", ", foes) + ")"));
            c.Add(UiKit.Button("Leave " + st.Name, () => App.Router.Confirm("Walk out on " + st.Name + "?", "You lose your stablemates, and they will take it personally.", "Walk out", () =>
            {
                C.LeaveStable();
                App.Autosave();
                Refresh();
            }), UiKit.PaperDim));
            return c;
        }

        static string StatTip(StatType st)
        {
            switch (st)
            {
                case StatType.Power: return "strikes and slams: power moves are rolled against the opponent's Toughness.";
                case StatType.Speed: return "quick moves and high-flying offense.";
                case StatType.Toughness: return "your defense: every move thrown at you is rolled against it.";
                case StatType.Charisma: return "taunts and crowd work: the star power that fills buildings.";
                case StatType.Stamina: return "holds and grappling, and going the distance.";
                default: return "";
            }
        }

        VisualElement ProgressCard(TierProgress tp)
        {
            var c = UiKit.Card(UiKit.Paper, 16);
            if (tp.AtTop)
            {
                c.Add(UiKit.Section("The top of the mountain"));
                c.Add(UiKit.Text("You're in the Big Promotion. Titles, tournaments and legacy are what's left to win.", 16));
                return c;
            }
            c.Add(UiKit.Section("Road to " + UiFormat.TierLabel(tp.NextTier)));
            const float fullWidth = 540f; // fits half a page
            float req = Mathf.Max(1, tp.PopularityRequired);
            float firstReq = Mathf.Max(req, tp.PopularityRequiredFirstClimb);
            float width = fullWidth * (req / firstReq); // second climb: the bar itself is SHORTER

            var lane = new VisualElement();
            lane.style.width = fullWidth; lane.style.height = 34;
            lane.style.marginTop = 4; lane.style.marginBottom = 6;
            if (tp.BeenThere && width < fullWidth - 1)
            {
                // Ghost of the first climb's length, dashed-looking, behind the real bar.
                var ghost = new VisualElement();
                ghost.style.position = Position.Absolute; ghost.style.left = 0; ghost.style.top = 4;
                ghost.style.width = fullWidth; ghost.style.height = 26;
                UiKit.Border(ghost, 2, UiKit.Muted); UiKit.Radius(ghost, 6);
                ghost.style.opacity = 0.5f;
                lane.Add(ghost);
            }
            var bar = UiKit.Track((float)tp.Fraction, tp.VeteransResolve ? UiKit.Yellow : UiFormat.TierColor(tp.NextTier), width, 34);
            UiKit.Border(bar, 4, UiKit.Ink);
            lane.Add(bar);
            c.Add(lane);
            c.Add(UiKit.Text(Mathf.RoundToInt((float)tp.Fraction * 100) + "% · popularity " + tp.Popularity + "/" + tp.PopularityRequired +
                             " · prestige " + tp.Prestige.ToString("0") + "/" + tp.PrestigeRequired.ToString("0") +
                             (tp.NeedsHonor ? (tp.HasHonor ? " · tier-2 honor: yes" : " · needs a tier-2 title or tournament win") : ""), 15));
            if (tp.BeenThere)
                c.Add(UiKit.Text("BEEN THERE: the road back is shorter (" + tp.PopularityRequired + " instead of " + tp.PopularityRequiredFirstClimb +
                                 " popularity) and gains are x" + tp.GainMultiplier.ToString("0.0#") + ".", 15, UiKit.Red, true));
            if (tp.Qualified) c.Add(UiKit.Text("Qualified! Promotions at the next tier will start calling.", 16, UiKit.Green, true));
            return c;
        }

        string ContractText()
        {
            var k = S.Contract;
            if (!k.Active) return S.Player.Tier == 0 ? "None (the backyard has no contracts)" : "Free agent";
            var pd = PresetWrestlers.Promotion(k.PromotionId);
            return (pd != null ? pd.Name : k.PromotionId) + " · " + UiFormat.Money(k.PayPerWeek) + "/wk · " + k.WeeksRemaining + " of " + k.WeeksTotal + " weeks left";
        }

        string TitleName(string id)
        {
            var t = S.World.Title(id);
            return t != null ? t.Name : id;
        }

        /// <summary>"72 / 84". A stat already past the cap (a fall in level, an old save) shows alone.</summary>
        static string CapText(int value, int cap) => value > cap ? value.ToString() : value + " / " + cap;
    }
}
