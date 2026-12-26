using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Data;
using Ringside.Sim;
using Ringside.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    public sealed partial class HubScreen
    {
        // ================================================================== CAREER / ROSTER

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

        /// <summary>The story: what it is waiting for, and every chapter so far to watch again.</summary>
        /// <summary>What the money buys. Neither takes the week.</summary>
        VisualElement SpendCard()
        {
            var c = UiKit.Card(UiKit.Paper, 16);
            c.Add(UiKit.Section("Spend your money (you have " + UiFormat.Money(C.Player.Money) + ", takes no week)"));
            void Row(string label, string about, bool can, Func<bool> buy)
            {
                var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap;
                var b = UiKit.Button(label, () => { if (!buy()) return; App.Autosave(); App.RefreshHub(); }, UiKit.Green, null, 16);
                b.style.width = 160; b.style.flexShrink = 0;
                UiKit.SetEnabled(b, can);
                r.Add(b);
                var t = UiKit.Text(about, 15);
                t.style.flexShrink = 1; t.style.minWidth = 0; t.style.marginLeft = 10;
                r.Add(t);
                c.Add(r);
            }
            Row("Physio", UiFormat.Money(C.PhysioCost) + ": wear -" + Balance.PhysioWearRelief
                + (C.PhysioWaitWeeks > 0 ? " (again in " + C.PhysioWaitWeeks + " weeks)" : ""), C.CanHirePhysio, C.HirePhysio);
            Row("Private coach", C.CoachWeeksLeft > 0 ? "Hired: " + C.CoachWeeksLeft + " weeks left"
                : UiFormat.Money(C.CoachCost) + ": for " + Balance.CoachWeeks + " weeks, training gains +" + Balance.CoachGain + " and can go " + Balance.CoachCapBonus + " past the cap",
                C.CanHireCoach, C.HireCoach);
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

        VisualElement StoryCard()
        {
            var c = UiKit.Card(UiKit.Ink, 16);
            c.Add(UiKit.Section("The story", UiKit.Red));
            var next = C.StoryNext();
            var note = C.StoryNoteNow(out _);
            if (note.HasValue)
            {
                if (note.Value.From.Length > 0) c.Add(UiKit.Text(note.Value.From, 14, UiKit.Red, true));
                var said = UiKit.Text(note.Value.From.Length > 0 ? "\u201C" + note.Value.Text + "\u201D" : note.Value.Text, 22, UiKit.Paper);
                if (note.Value.From.Length == 0) said.style.unityFontStyleAndWeight = FontStyle.Italic; // the manager, telling it
                said.style.marginBottom = 8;
                c.Add(said);
            }
            c.Add(UiKit.Text(next.HasValue ? C.StoryGoalNow() : "\u201C" + StoryScript.KiteLine + "\u201D", note.HasValue ? 17 : 21, note.HasValue ? UiKit.Yellow : UiKit.Paper, true));
            if (C.StoryRunning && C.StorySeen(StoryChapter.LearnToFall))
            {
                var bond = UiKit.Text("You and " + C.Player.Name + ": " + C.StoryBondName.ToLowerInvariant(), 16, UiKit.Paper, true);
                bond.tooltip = "How the two of you get on. Your answers in the story move it. When you are close, a lost match costs less confidence.";
                bond.style.marginTop = 6; c.Add(bond);
            }
            var row = UiKit.Row(); row.style.marginTop = 8; row.style.flexWrap = Wrap.Wrap;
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

        void CareerTab(VisualElement page)
        {
            var p = C.Player;
            var tp = C.GetTierProgress();
            var pd = PresetWrestlers.Promotion(S.HomePromotionId);


            page.Add(StoryCard()); // first: it is what the player is here for
            if (C.FeudLine.Length > 0) page.Add(UiKit.Text(C.FeudLine, 16, UiKit.Yellow, true));

            // ---- header: portrait + identity
            var head = UiKit.Card(UiKit.Paper, 16);
            var hr = UiKit.Row(); hr.style.flexWrap = Wrap.NoWrap; hr.style.alignItems = Align.FlexStart;
            var face = UiKit.Column(); face.style.alignItems = Align.Center; face.style.flexShrink = 0;
            face.Add(LookPreview.Build(WrestlerLook.Of(p), 0.7f, p.Archetype, p.Name));
            face.Add(UiKit.Button("Change look", App.ShowRestyle, UiKit.PaperDim, null, 13));
            hr.Add(face);
            var id = UiKit.Column(); id.style.marginLeft = 16; id.style.flexShrink = 1;
            id.Add(UiKit.Text(p.Name, 38, null, true));
            if (!string.IsNullOrEmpty(p.Nickname)) id.Add(UiKit.Text("\u201C" + p.Nickname + "\u201D", 20, UiKit.Red, true));
            id.Add(UiKit.Text(UiFormat.ArchetypeName(p.Archetype) + " · age " + p.Age + " · finisher: " + p.FinisherName + " (" + p.FinisherType + ")" +
                                (string.IsNullOrEmpty(p.SignatureName) ? "" : " · signature: " + p.SignatureName), 17, UiKit.Muted));
            id.Add(UiKit.Text(UiFormat.TierLabel(p.Tier) + (pd != null ? " · " + pd.Name : ""), 18, null, true));
            if (S.Generation > 0) id.Add(UiKit.Chip("Generation " + (S.Generation + 1) + " (legacy rookie)", UiKit.Teal));
            hr.Add(id);
            hr.Add(UiKit.Grow());
            if (C.VeteransResolve)
            {
                var vr = UiKit.Card(UiKit.Yellow, 12);
                vr.style.width = 260;
                vr.Add(UiKit.Text("VETERAN'S RESOLVE", 22, UiKit.Red, true));
                vr.Add(UiKit.Text("You've been here before. Gains are bigger, the road is shorter, and the world remembers.", 14));
                hr.Add(vr);
            }
            head.Add(hr);
            page.Add(head);

            // ---- progress to next tier (visibly SHORTER on a second climb)
            page.Add(C.IsYoungLion ? YoungLionCard() : C.IsOnExcursion ? ExcursionCard() : ProgressCard(tp));

            if (!S.Goal.Active && C.Season.Active) page.Add(SeasonCard());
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
            page.Add(hc);

            // ---- stats + numbers side by side
            var two = UiKit.Row(); two.style.alignItems = Align.FlexStart; two.style.flexWrap = Wrap.NoWrap;
            var sc = UiKit.Card(UiKit.Paper, 14); sc.style.flexGrow = 1; sc.style.marginRight = 10;
            sc.Add(UiKit.Section("Stats (now / your cap)"));
            foreach (StatType st in Enum.GetValues(typeof(StatType)))
            {
                var bar = UiKit.Bar(UiFormat.StatName(st), p.Stat(st) / 100f, UiFormat.StatColor(st), 180, CapText(p.Stat(st), CareerManager.TrainCap(S, st)));
                bar.tooltip = UiFormat.StatName(st) + ": " + StatTip(st);
                _statBars[st] = bar;
                sc.Add(bar);
            }
            two.Add(sc);
            var nc = UiKit.Card(UiKit.Paper, 14); nc.style.flexGrow = 1;
            nc.Add(UiKit.Section("Numbers"));
            nc.Add(UiKit.KeyValue("Popularity", p.TierPopularity[p.Tier] + " / 100 at this tier"));
            nc.Add(UiKit.KeyValue("Prestige", p.Prestige.ToString("0.0")));
            nc.Add(UiKit.KeyValue("Legacy", p.Legacy.ToString()));
            nc.Add(UiKit.KeyValue("Record", UiFormat.Record(p.Wins, p.Losses) + " (" + p.Matches + " matches)"));
            nc.Add(UiKit.KeyValue("Streak", p.WinStreak > 0 ? p.WinStreak + " wins" : p.LosingStreak > 0 ? p.LosingStreak + " losses" : "-"));
            nc.Add(UiKit.KeyValue("Titles won", p.TitlesWon.ToString()));
            nc.Add(UiKit.KeyValue("Best match", p.BestStars > 0 ? UiKit.Stars(p.BestStars) : "-"));
            nc.Add(UiKit.KeyValue("Falls", p.FallsThisWrestler.ToString()));
            two.Add(nc);
            page.Add(two);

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
                App.Saves.TrySave(App.Slot, S, out _);
                Refresh();
            }), UiKit.PaperDim));
            return c;
        }

        /// <summary>One sentence of help for the page on screen (see <see cref="HubTips"/>); none right after a story chapter.</summary>
        VisualElement Tip()
        {
            if (App.TipsQuiet) return null;
            TipPlace place;
            if (Tab == HubTab.Career) place = TipPlace.Career;
            else if (Tab == HubTab.Booking) place = TipPlace.Booking;
            else if (Tab == HubTab.Training) place = TipPlace.Training;
            else return null;
            var p = C.Player;
            string text = HubTips.For(place, p.Matches, p.Wear, C.Offers.Count, C.IsYoungLion);
            if (text == null) return null;
            var strip = UiKit.Row();
            strip.style.flexWrap = Wrap.NoWrap;
            strip.style.flexShrink = 0;
            strip.style.alignSelf = Align.FlexStart;
            strip.style.maxWidth = Length.Percent(100);
            strip.style.backgroundColor = UiKit.Ink;
            strip.style.borderLeftWidth = 8; strip.style.borderLeftColor = UiKit.Yellow;
            strip.style.paddingLeft = 12; strip.style.paddingRight = 14; strip.style.paddingTop = 8; strip.style.paddingBottom = 8;
            strip.style.marginBottom = 10;
            var label = UiKit.Text(text, 17, UiKit.Paper, true);
            label.style.flexShrink = 1;
            strip.Add(label);
            return strip;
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
            const float fullWidth = 640f;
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

        // ================================================================== BOOKING / OFFERS

        void BookingTab(VisualElement page)
        {
            page.Add(PageTitle("BOOKING", "Offers show the opponent, the difficulty tier and the stakes. Never odds: you'll see those on the Tale of the Tape, after you book."));
            var cc = UiKit.Card(UiKit.PaperDim, 12);
            cc.Add(UiKit.KeyValue("Contract", ContractText()));
            page.Add(cc);

            if (C.IsInjured) page.Add(Notice("Injured: you can sign contracts, but bookings wait until you're healed.", UiKit.Orange));
            if (C.IsYoungLion)
            {
                page.Add(Notice("Young Lions take no bookings: the dojo puts you on the card every week. Offers start when you graduate.", UiKit.Yellow));
                return;
            }
            if (C.IsOnExcursion)
            {
                page.Add(Notice("On excursion: the tour books your matches. Home offers start again when you return.", UiKit.Yellow));
                return;
            }
            if (C.Offers.Count == 0)
            {
                page.Add(Notice("No offers this week. Train, cut a promo or rest: the phone will ring. (If you ever have nothing at all, an indie booking always turns up.)", UiKit.Paper));
                return;
            }
            foreach (var o in C.Offers) page.Add(OfferCard(o));
        }

        VisualElement OfferCard(Offer o)
        {
            bool contract = o.Kind == OfferKind.Contract;
            var c = UiKit.Card(contract ? UiKit.Paper : UiKit.Yellow, 16);
            var head = UiKit.Row();
            head.Add(UiKit.Chip(contract ? (o.IsReSign ? "RE-SIGN" : "CONTRACT") : UiFormat.BookingName(o.Booking).ToUpperInvariant(), contract ? UiKit.Green : UiKit.Red, UiKit.Paper));
            if (o.Earned) head.Add(UiKit.Chip("EARNED", UiKit.Yellow));
            if (o.IsSafetyNet) head.Add(UiKit.Chip("SAFETY NET", UiKit.Teal));
            head.Add(UiKit.Chip(UiFormat.TierLabel(o.Tier), UiFormat.TierColor(o.Tier)));
            head.Add(UiKit.Grow());
            int weeksLeft = o.ExpiresWeek - C.Week;
            head.Add(UiKit.Text(weeksLeft <= 1 ? "Expires this week" : "Expires in " + weeksLeft + " weeks", 14, weeksLeft <= 1 ? UiKit.Red : UiKit.Muted, true));
            c.Add(head);
            c.Add(UiKit.Text(o.Headline, 24, null, true));
            c.Add(UiKit.Text(o.PromotionName, 16, UiKit.Muted, true));
            if (!string.IsNullOrEmpty(o.Description)) c.Add(UiKit.Text(o.Description, 16));
            if (o.Kind == OfferKind.Booking && o.Booking != BookingKind.TournamentSlot) c.Add(UiKit.Text(CareerManager.ChosenBookingNote, 14));
            c.Add(UiKit.Spacer(6));
            if (!contract || !string.IsNullOrEmpty(o.OpponentName))
            {
                if (!string.IsNullOrEmpty(o.OpponentName)) c.Add(UiKit.KeyValue("Opponent", o.OpponentName + (o.IsTag ? " (tag team)" : "")));
                c.Add(UiKit.KeyValue("Difficulty", "Tier " + o.DifficultyTier + " opposition (" + UiFormat.TierName(o.DifficultyTier) + ")"));
                c.Add(UiKit.KeyValue("Stakes", o.Booking == BookingKind.DreamMatch ? "Dream match" : UiFormat.StakesName(o.Stakes)));
                if (o.Stipulation != MatchStipulation.Standard) c.Add(UiKit.KeyValue("Rules",
                    o.Stipulation == MatchStipulation.Hardcore ? "Hardcore" : o.Stipulation == MatchStipulation.IronMan ? "Iron man" : "2 out of 3 falls"));
            }
            if (contract) c.Add(UiKit.KeyValue("Deal", UiFormat.Money(o.Pay) + " per week for " + o.ContractWeeks + " weeks"));
            else c.Add(UiKit.KeyValue("Pay", UiFormat.Money(o.Pay)));
            var r = UiKit.Row(); r.style.marginTop = 8;
            var accept = UiKit.Button(contract ? "Sign" : "Accept (this week's action)", () => App.DoAction(CareerAction.Accept(o.Id)), UiKit.Red, UiKit.Paper, 18);
            if (!contract && C.IsInjured) UiKit.SetEnabled(accept, false);
            r.Add(accept);
            r.Add(UiKit.Button("Decline", () => App.DoAction(CareerAction.Decline(o.Id)), UiKit.Paper));
            if (o.IsReSign) r.Add(UiKit.Text("Declining a re-sign means release (a soft fall).", 14, UiKit.Red, true));
            c.Add(r);
            return c;
        }

        static VisualElement Notice(string text, Color bg)
        {
            var c = UiKit.Card(bg, 14);
            c.Add(UiKit.Text(text, 17, null, true));
            return c;
        }

        // ================================================================== TRAINING / PRESENCE

        /// <summary>"72 / 84". A stat already past the cap (a fall in level, an old save) shows alone.</summary>
        static string CapText(int value, int cap) => value > cap ? value.ToString() : value + " / " + cap;

        void TrainingTab(VisualElement page)
        {
            var p = C.Player;
            var actions = C.GetAvailableActions();
            page.Add(PageTitle("TRAINING", "Every choice here is this week's action and advances one week."));
            var header = Cinematics.Banner(App.LastTrainingStill ?? Cinematics.TrainWeights, Balance.UiTrainHeaderHeight,
                C.IsInjured ? "REST UP" : "PUT IN THE WORK", UiKit.Yellow);
            if (header != null) page.Add(header);

            var tc = UiKit.Card(UiKit.Paper, 16);
            tc.Add(UiKit.Section("Train a stat (cost " + UiFormat.Money(Balance.TrainCost[p.Tier]) + ")" + (C.CoachWeeksLeft > 0 ? " · caps raised by your coach" : "")));
            if (C.IsInjured) tc.Add(UiKit.Text("Injured: no training until you've healed. Rest or rehab.", 16, UiKit.Red, true));
            foreach (StatType st in Enum.GetValues(typeof(StatType)))
            {
                int gain = UiFormat.TrainPreview(S, st, out int cap, out bool broke, out bool diminishing);
                int cur = p.Stat(st);
                var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap;
                var bar = UiKit.Bar(UiFormat.StatName(st), cur / 100f, UiFormat.StatColor(st), 200, CapText(cur, cap));
                bar.style.flexShrink = 0;
                bar.tooltip = UiFormat.StatName(st) + ": " + StatTip(st);
                _statBars[st] = bar;
                r.Add(bar);
                string preview = cur > cap ? "Above your cap here: you keep it" : cur == cap ? "At your cap" : "→ " + (cur + gain) + "  (+" + gain + ")" + (diminishing ? "  diminishing returns" : "") + (broke ? "  (can't afford the gym: smaller gain)" : "");
                var pl = UiKit.Text(preview, 15, diminishing || broke || cur >= cap ? UiKit.Orange : UiKit.Green, true);
                pl.style.flexGrow = 1; pl.style.flexShrink = 1; pl.style.minWidth = 0; pl.style.marginLeft = 10; pl.style.marginRight = 8;
                r.Add(pl);
                var a = actions.Find(x => x.Type == CareerActionType.Train && x.Stat == st);
                var b = UiKit.Button("Train", () => App.DoAction(CareerAction.Train(st)), UiKit.Yellow, null, 16);
                b.tooltip = "Spend this week in the gym on " + UiFormat.StatName(st) + " (" + UiFormat.Money(Balance.TrainCost[p.Tier]) + ").";
                if (a == null) UiKit.SetEnabled(b, false);
                b.style.flexShrink = 0;
                r.Add(b);
                tc.Add(r);
            }
            page.Add(tc);
            page.Add(SpendCard());
            page.Add(ForecastCard());
            page.Add(HabitCard());
            page.Add(MovesetCard());

            var oc = UiKit.Card(UiKit.Paper, 16);
            oc.Add(UiKit.Section("Recover and build"));
            foreach (var t in new[] { CareerActionType.Rest, CareerActionType.Rehab, CareerActionType.Presence })
            {
                var a = actions.Find(x => x.Type == t);
                if (a == null) continue;
                var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap;
                var b = ActionButton(a, a.Label, t == CareerActionType.Presence ? UiKit.Purple : UiKit.Teal, UiKit.Paper);
                b.style.width = 160; b.style.flexShrink = 0;
                r.Add(b);
                var about = UiKit.Text(a.Description + (t == CareerActionType.Rest ? " (wear -" + Balance.RestWearRecovery + ")" : t == CareerActionType.Rehab ? " (wear -" + Balance.RehabWearRecovery + ")" : ""), 15);
                about.style.flexShrink = 1; about.style.minWidth = 0;
                r.Add(about);
                oc.Add(r);
            }
            page.Add(oc);

            var special = actions.FindAll(x => x.Type == CareerActionType.TakeProtege || x.Type == CareerActionType.StartFinalRun);
            if (special.Count > 0 || S.Protege.Active || S.FinalRun.Active)
            {
                var sc = UiKit.Card(UiKit.Yellow, 16);
                sc.Add(UiKit.Section("Legacy", UiKit.Red));
                foreach (var a in special)
                {
                    var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap;
                    var b = a.Type == CareerActionType.StartFinalRun
                        ? UiKit.Button(a.Label, () => App.Router.Confirm("Start the farewell run?", a.Description, "Start it", () => App.DoAction(a)), UiKit.Red, UiKit.Paper)
                        : ActionButton(a, a.Label, UiKit.Blue, UiKit.Paper);
                    b.style.width = 260;
                    r.Add(b);
                    r.Add(UiKit.Text(a.Description, 15));
                    sc.Add(r);
                }
                if (S.Protege.Active)
                    sc.Add(UiKit.Text("Protégé: " + S.Protege.Name + " · Pow " + S.Protege.Power.ToString("0") + " Spd " + S.Protege.Speed.ToString("0") + " Tgh " + S.Protege.Toughness.ToString("0") +
                                      " Cha " + S.Protege.Charisma.ToString("0") + " Sta " + S.Protege.Stamina.ToString("0") + ". They grow every week you train.", 15));
                if (S.FinalRun.Active) sc.Add(UiKit.Text("The farewell run is on: " + S.FinalRun.WeeksRemaining + " weeks left.", 15, UiKit.Red, true));
                page.Add(sc);
            }

            var skip = UiKit.Card(UiKit.PaperDim, 14);
            skip.Add(UiKit.Section("Skip time"));
            skip.Add(UiKit.Text("Time off: no matches, wear recovers, the world keeps turning. You'll get a WHAT DID I MISS summary.", 15));
            var sr = UiKit.Row();
            foreach (int w in Balance.UiSkipWeekChoices) { int ww = w; sr.Add(UiKit.Button("Skip " + w + " weeks", () => App.DoSkip(ww), UiKit.Paper)); }
            skip.Add(sr);
            page.Add(skip);
        }

        // ================================================================== EVENTS (in the weekly feed)

        VisualElement EventCard(CareerEvent e)
        {
            var c = UiKit.Card(UiKit.Yellow, 10);
            c.Add(UiKit.Text(e.Title, 18, null, true));
            if (e.ExpiresWeek > 0) c.Add(UiKit.Text("Until " + UiFormat.Week(e.ExpiresWeek), 14, UiKit.Muted));
            c.Add(UiKit.Text(e.Text, 15));
            for (int i = 0; i < e.Options.Count; i++)
            {
                int idx = i;
                var o = e.Options[i];
                var b = UiKit.Button(o.Label, () => App.DoAction(CareerAction.Resolve(e.Id, idx)), i == e.SafeOptionIndex ? UiKit.Paper : UiKit.PaperDim, null, 15);
                b.style.marginTop = 6; b.style.marginRight = 0;
                c.Add(b);
                c.Add(UiKit.Text(o.ConsequencePreview, 14, UiKit.Muted));
            }
            c.Add(UiKit.Text("Choosing is this week's action.", 14, UiKit.Muted));
            return c;
        }

        // ================================================================== WORLD / TIER MAP

        void WorldTab(VisualElement page)
        {
            var w = S.World;
            page.Add(PageTitle("THE WORLD", "Four tiers, one ladder. You're on Tier " + C.Player.Tier + "."));

            if (w.Marquee != null && w.Marquee.Kind != MarqueeKind.None && !string.IsNullOrEmpty(w.Marquee.Headline))
            {
                var mq = UiKit.Card(UiKit.Red, 14);
                mq.Add(UiKit.Text("THIS WEEK'S BIG STORY", 14, UiKit.Yellow, true));
                mq.Add(UiKit.Text(w.Marquee.Headline, 20, UiKit.Paper, true));
                if (w.Marquee.CrossesIntoCareer) mq.Add(UiKit.Text("This one opens a door for you. Check your offers.", 15, UiKit.Yellow, true));
                page.Add(mq);
            }

            for (int tier = Balance.MaxTier; tier >= 0; tier--)
            {
                bool here = tier == C.Player.Tier;
                var tc = UiKit.Card(here ? UiKit.Yellow : UiKit.Paper, 14);
                var th = UiKit.Row();
                th.Add(UiKit.Chip("TIER " + tier, UiFormat.TierColor(tier)));
                th.Add(UiKit.Text(UiFormat.TierName(tier), 24, null, true));
                if (here) th.Add(UiKit.Chip("YOU ARE HERE", UiKit.Red, UiKit.Paper));
                if (tier == S.Rival.Tier && !C.RivalWentHome) th.Add(UiKit.Chip("RIVAL: " + S.Rival.Name, UiKit.Purple, UiKit.Paper));
                tc.Add(th);
                foreach (var pd in PresetWrestlers.PromotionsAt(tier)) tc.Add(PromotionBlock(pd, w));
                page.Add(tc);
            }

            // Rival + antagonist
            var rv = S.Rival;
            var rc = UiKit.Card(UiKit.Paper, 14);
            rc.Add(UiKit.Section("The rival", UiKit.Purple));
            rc.Add(Face(rv.Name));
            rc.Add(UiKit.Text(rv.Name + " · " + UiFormat.TierLabel(rv.Tier) + " · " + rv.Titles + " title" + (rv.Titles == 1 ? "" : "s") +
                              (string.IsNullOrEmpty(rv.CurrentTitleId) ? "" : " · holds the " + TitleName(rv.CurrentTitleId)), 18, null, true));
            rc.Add(UiKit.Bar("Next tier", UiFormat.RivalFraction(rv), UiKit.Purple, 300, Mathf.RoundToInt(UiFormat.RivalFraction(rv) * 100) + "%"));
            if (rv.TierHistory.Count > 0)
            {
                var path = new List<string>();
                foreach (var t in rv.TierHistory) path.Add("T" + t);
                rc.Add(UiKit.Text("Path: " + string.Join(" → ", path), 14, UiKit.Muted));
            }
            rc.Add(UiKit.Section("The antagonist", UiKit.Red));
            var antagonists = new List<string>();
            foreach (var pd in PresetWrestlers.Promotions) if (pd.IsAntagonist) antagonists.Add(pd.Name + " (Tier " + pd.Tier + ")");
            rc.Add(UiKit.Text(rv.ManagerName + ", " + rv.Name + "'s manager, has it in for you" + (antagonists.Count > 0 ? ", and so does " + string.Join(", ", antagonists) : "") + ".", 16));
            if (C.RivalWentHome)
            {
                rc.Clear();
                rc.Add(UiKit.Section("The rival", UiKit.Purple));
                rc.Add(Face(rv.Name));
                rc.Add(UiKit.Text(rv.Name + " went home to Greenwich. Nobody has seen " + rv.ManagerName + " at ringside since.", 18, null, true));
            }
            page.Add(rc);

            // News feed
            var nc = UiKit.Card(UiKit.Paper, 14);
            nc.Add(UiKit.Section("News"));
            int shown = 0;
            for (int i = w.News.Count - 1; i >= 0 && shown < Balance.UiNewsFeedCount; i--, shown++)
            {
                var n = w.News[i];
                var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap; r.style.alignItems = Align.FlexStart;
                var wk = UiKit.Text(UiFormat.Week(n.Week), 13, UiKit.Muted, true); wk.style.width = 80; wk.style.flexShrink = 0;
                r.Add(wk);
                var tch = UiKit.Chip("T" + n.Tier, UiFormat.TierColor(n.Tier)); tch.style.flexShrink = 0;
                r.Add(tch);
                var tx = UiKit.Text(n.Headline, 15); tx.style.flexShrink = 1;
                r.Add(tx);
                nc.Add(r);
            }
            if (shown == 0) nc.Add(UiKit.Text("No news yet.", 15, UiKit.Muted));
            page.Add(nc);
        }

        VisualElement PromotionBlock(PromotionDef pd, WorldState w)
        {
            var b = UiKit.Column();
            b.style.marginTop = 8; b.style.paddingLeft = 10;
            b.style.borderLeftWidth = 5; b.style.borderLeftColor = pd.Id == S.HomePromotionId ? UiKit.Red : UiKit.Ink;
            var hr = UiKit.Row();
            hr.Add(UiKit.Text(pd.Name, 20, null, true));
            if (pd.Id == S.HomePromotionId) hr.Add(UiKit.Chip("YOUR HOME", UiKit.Red, UiKit.Paper));
            if (pd.IsAntagonist) hr.Add(UiKit.Chip("ANTAGONIST", UiKit.Ink, UiKit.Paper));
            var ps = w.Promotion(pd.Id);
            if (ps != null && pd.Tier == 2) hr.Add(UiKit.Chip("TV rating " + ps.Rating, UiKit.Teal));
            b.Add(hr);
            b.Add(UiKit.Text(C.VibeOf(pd), 14, UiKit.Muted));
            foreach (var td in pd.Titles)
            {
                var t = w.Title(td.Id);
                if (t == null) continue;
                string holder = t.ChampionIsPlayer ? "YOU (" + C.Player.Name + ")" : t.Vacant ? "Vacant" : t.ChampionName;
                var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap;
                var name = UiKit.Text(t.Name, 15, null, true); name.style.width = 250; name.style.flexShrink = 1; name.style.minWidth = 0;
                r.Add(name);
                var h = UiKit.Text(holder, 15, t.ChampionIsPlayer ? UiKit.Red : UiKit.Ink, t.ChampionIsPlayer); h.style.width = 200; h.style.flexShrink = 1; h.style.minWidth = 0;
                r.Add(h);
                r.Add(UiKit.Track(t.Prestige / 100f, UiKit.Yellow, 120, 12));
                r.Add(UiKit.Text(" prestige " + t.Prestige, 13, UiKit.Muted));
                b.Add(r);
            }
            if (pd.Calendar != null && pd.Calendar.Length > 0)
            {
                var cal = UiKit.Row();
                foreach (var e in pd.Calendar)
                {
                    int n = Calendar.WeeksUntil(e, C.Week);
                    cal.Add(UiKit.Chip(e.Name + (n == 0 ? ": THIS WEEK" : ": in " + n + " wk"), n == 0 ? UiKit.Red : UiKit.PaperDim, n == 0 ? UiKit.Paper : (Color?)null));
                }
                b.Add(cal);
            }
            return b;
        }

        // ================================================================== CAREER HISTORY

        void HistoryTab(VisualElement page)
        {
            var bar = UiKit.Row();
            SubButton(bar, HistorySub.Matches, "Matches (" + S.MatchHistory.Count + ")");
            SubButton(bar, HistorySub.Timeline, "Timeline (" + S.History.Count + ")");
            SubButton(bar, HistorySub.Record, "Record");
            SubButton(bar, HistorySub.Rivalries, "Rivalries");
            SubButton(bar, HistorySub.HallOfFame, "Hall of Fame");
            page.Add(bar);
            switch (_sub)
            {
                case HistorySub.Record: RecordTab(page); break;
                case HistorySub.Rivalries: RivalriesTab(page); break;
                case HistorySub.HallOfFame: HallOfFameTab(page); break;
                default: MatchLog(page); break;
            }
        }

        void SubButton(VisualElement bar, HistorySub sub, string label)
        {
            bar.Add(UiKit.Button(label, () => { _sub = sub; _historyPage = 0; ResetScrollOnNextRefresh(); Refresh(); }, _sub == sub ? UiKit.Yellow : UiKit.Paper));
        }

        void MatchLog(VisualElement page)
        {
            bool timeline = _sub == HistorySub.Timeline;
            page.Add(PageTitle("CAREER HISTORY", "Your matches and everything that happened, newest first. Any match can be replayed as highlights."));
            int total = timeline ? S.History.Count : S.MatchHistory.Count;
            int size = Balance.UiHistoryPageSize;
            int pages = Math.Max(1, (total + size - 1) / size);
            _historyPage = Mathf.Clamp(_historyPage, 0, pages - 1);
            int hi = total - 1 - _historyPage * size, lo = Math.Max(0, hi - size + 1);

            if (S.Milestones.Count > 0 && _historyPage == 0)
            {
                var mc = UiKit.Card(UiKit.Yellow, 12);
                mc.Add(UiKit.Section("Milestones", UiKit.Red));
                foreach (var m in S.Milestones) mc.Add(UiKit.Text(UiFormat.Week(m.Week) + " · " + UiFormat.MilestoneTitle(m.Type) + ": " + m.Detail, 15));
                page.Add(mc);
            }

            if (total == 0) page.Add(Notice(timeline ? "Nothing logged yet." : "No matches yet.", UiKit.Paper));
            for (int i = hi; i >= lo; i--)
            {
                if (timeline) page.Add(LogRow(S.History[i]));
                else page.Add(MatchRow(S.MatchHistory[i]));
            }
            if (pages > 1)
            {
                var pr = UiKit.Row();
                var prev = UiKit.Button("Newer", () => { _historyPage--; Refresh(); }, UiKit.Paper);
                if (_historyPage == 0) UiKit.SetEnabled(prev, false);
                pr.Add(prev);
                pr.Add(UiKit.Text("Page " + (_historyPage + 1) + " / " + pages, 15, UiKit.Paper, true));
                var next = UiKit.Button("Older", () => { _historyPage++; Refresh(); }, UiKit.Paper);
                if (_historyPage >= pages - 1) UiKit.SetEnabled(next, false);
                pr.Add(next);
                page.Add(pr);
            }
        }

        VisualElement LogRow(CareerLogEntry e)
        {
            var r = UiKit.Row();
            r.style.flexWrap = Wrap.NoWrap; r.style.alignItems = Align.FlexStart;
            r.style.backgroundColor = UiKit.Paper; UiKit.Border(r, 2, UiKit.Ink); UiKit.Radius(r, 6);
            r.style.marginBottom = 4; UiKit.Pad(r, 6);
            var w = UiKit.Text(UiFormat.Week(e.Week), 13, UiKit.Muted, true); w.style.width = 80; w.style.flexShrink = 0;
            r.Add(w);
            var t = UiKit.Chip("T" + e.Tier, UiFormat.TierColor(e.Tier)); t.style.flexShrink = 0;
            r.Add(t);
            var ty = UiKit.Text(e.Type.Replace('_', ' '), 13, TypeColor(e.Type), true); ty.style.width = 140; ty.style.flexShrink = 0;
            r.Add(ty);
            var d = UiKit.Text(e.Detail, 14); d.style.flexShrink = 1;
            r.Add(d);
            return r;
        }

        VisualElement MatchRow(MatchRecord m)
        {
            var c = UiKit.Card(m.Won ? UiKit.Paper : UiKit.PaperDim, 10);
            var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap;
            var res = UiKit.Chip(m.Won ? "WIN" : "LOSS", m.Won ? UiKit.Green : UiKit.Red, UiKit.Paper);
            res.style.flexShrink = 0;
            r.Add(res);
            var mid = UiKit.Column(); mid.style.flexShrink = 1; mid.style.flexGrow = 1; mid.style.minWidth = 0; mid.style.marginRight = 8;
            mid.Add(UiKit.Text("vs " + m.OpponentName + (m.TitleChanged ? "  ·  TITLE CHANGE" : "") + (m.Tutorial ? "  ·  tutorial" : ""), 18, null, true));
            mid.Add(UiKit.Text(UiFormat.Week(m.Week) + " · " + UiFormat.TierName(m.Tier) + " · " + (string.IsNullOrEmpty(m.Label) ? UiFormat.StakesName(m.Stakes) : m.Label) + " · " + UiFormat.FinishName(m.Finish) +
                               (m.Interventions.Count > 0 ? " · " + m.Interventions.Count + " corner call" + (m.Interventions.Count == 1 ? "" : "s") : ""), 14, UiKit.Muted));
            r.Add(mid);
            var stars = UiKit.StarRow(m.DisplayStars, 16); stars.style.flexShrink = 0;
            r.Add(stars);
            var watch = UiKit.Button("Watch highlights", () => App.WatchHighlights(m), UiKit.Blue, UiKit.Paper, 15);
            watch.style.marginLeft = 12; watch.style.flexShrink = 0;
            r.Add(watch);
            c.Add(r);
            return c;
        }

        // ================================================================== RIVALRY HISTORY

        void RivalriesTab(VisualElement page)
        {
            page.Add(PageTitle("RIVALRIES", "Every meeting adds heat. At 100, a one-time Grudge Match unlocks."));
            var list = new List<RivalryRecord>(S.Rivalries);
            list.Sort((a, b) => b.Meter != a.Meter ? b.Meter.CompareTo(a.Meter) : b.Meetings.CompareTo(a.Meetings));
            if (list.Count == 0) page.Add(Notice("No rivalries yet. Wrestle the same people enough and they'll start to hate you.", UiKit.Paper));
            foreach (var r in list)
            {
                var c = UiKit.Card(r.GrudgeAvailable ? UiKit.Yellow : UiKit.Paper, 14);
                var head = UiKit.Row();
                head.Add(Face(r.OpponentName));
                head.Add(UiKit.Text(r.OpponentName, 24, null, true));
                if (r.GrudgeAvailable) head.Add(UiKit.Chip("GRUDGE MATCH AVAILABLE", UiKit.Red, UiKit.Paper));
                if (r.GrudgesResolved > 0) head.Add(UiKit.Chip("Grudge settled" + (r.GrudgesResolved > 1 ? " x" + r.GrudgesResolved : ""), UiKit.Ink, UiKit.Paper));
                if (r.FromBetrayal) head.Add(UiKit.Chip("BETRAYAL", UiKit.Purple, UiKit.Paper));
                if (r.HasHistory) head.Add(UiKit.Chip("History", UiKit.PaperDim));
                head.Add(UiKit.Grow());
                head.Add(UiKit.Text("Head-to-head " + UiFormat.Record(r.PlayerWins, r.PlayerLosses), 18, null, true));
                c.Add(head);
                c.Add(UiKit.Bar("Heat", r.Meter / 100f, r.Meter >= 100 ? UiKit.Red : UiKit.Orange, 360, r.Meter + "/100"));
                c.Add(UiKit.Text(r.Meetings + " meeting" + (r.Meetings == 1 ? "" : "s") + (r.LastWeek > 0 ? " · last met " + UiFormat.Week(r.LastWeek) : ""), 14, UiKit.Muted));
                var br = UiKit.Row();
                var best = Match(r.BestMatchIndex);
                if (best != null) br.Add(UiKit.Button("Best match: " + UiKit.Stars(best.DisplayStars) + " (" + UiFormat.Week(best.Week) + ")", () => App.WatchHighlights(best), UiKit.Blue, UiKit.Paper, 14));
                var last = Match(r.LastMatchIndex);
                if (last != null) br.Add(UiKit.Button("Last match: " + (last.Won ? "W" : "L") + ", " + UiKit.Stars(last.DisplayStars), () => App.WatchHighlights(last), UiKit.Paper, null, 14));
                c.Add(br);
                if (r.History.Count > 0)
                {
                    var hr = UiKit.Row();
                    int from = Math.Max(0, r.History.Count - 12);
                    for (int i = from; i < r.History.Count; i++)
                    {
                        var h = r.History[i];
                        hr.Add(UiKit.Chip((h.PlayerWon ? "W " : "L ") + h.Stars.ToString("0.0") + (h.Stakes != Stakes.Standard ? " " + h.Stakes : ""), h.PlayerWon ? UiKit.Green : UiKit.Red, UiKit.Paper));
                    }
                    c.Add(hr);
                }
                page.Add(c);
            }
        }

        /// <summary>An opponent's head, as they look in the ring.</summary>
        VisualElement Face(string name)
        {
            var archetype = C.World.Roster.Find(n => n.Name == name)?.Archetype ?? Archetype.Technician;
            var face = WrestlerPortrait.Head(WrestlerLook.FromName(name, archetype), archetype, name, 62);
            face.style.marginRight = 10;
            return face;
        }

        MatchRecord Match(int index) => index >= 0 && index < S.MatchHistory.Count ? S.MatchHistory[index] : null;

        // ================================================================== HALL OF FAME (this save)

        void HallOfFameTab(VisualElement page)
        {
            page.Add(PageTitle("HALL OF FAME", "Retired wrestlers from this career. They come back as trainers, and sometimes as opponents."));
            if (S.HallOfFame.Count == 0)
                page.Add(Notice("Nobody here yet. The third fall offers to pass the torch: retire into the Hall of Fame and start a rookie with a legacy bonus.", UiKit.Paper));
            foreach (var e in S.HallOfFame) page.Add(HallOfFameScreen.EntryCard(e, null));
            var p = C.Player;
            var lc = UiKit.Card(UiKit.Paper, 14);
            lc.Add(UiKit.Section("Current legacy"));
            lc.Add(UiKit.Text(p.Name + ": legacy " + p.Legacy + ", " + p.TitlesWon + " titles, best match " + UiKit.Stars(p.BestStars) + ".", 16));
            page.Add(lc);
        }


    }
}
