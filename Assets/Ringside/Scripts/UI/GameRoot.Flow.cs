using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Data;
using Ringside.Presentation;
using Ringside.Quality;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    public enum WeekKind { Normal, Quick, Skip }

    /// <summary>The week loop as the player sees it: action → (Tale of the Tape → match → results) → interstitials → hub.</summary>
    public sealed partial class GameRoot
    {
        /// <summary>True while a week is being played out (match on screen, interstitial cards). Action buttons ignore clicks.</summary>
        public bool Busy { get; private set; }


        // ------------------------------------------------------------------ entry points (each advances the week)

        public void DoAction(CareerAction a)
        {
            if (a == null || Career == null) return;
            var fall = Career.PendingFall;
            if (fall != null && !(a.Type == CareerActionType.ResolveEvent && a.EventId == fall.Id))
            {
                OpenFall(fall); // the fall is this week's action: face it first
                return;
            }
            var kind = a.Type == CareerActionType.SkipTime ? WeekKind.Skip : WeekKind.Normal;
            var still = Cinematics.TrainingStill(a);
            if (still != null && !Busy)
            {
                _trainingFlash = (still, Cinematics.TrainingLabel(a), a.Type == CareerActionType.Train ? UiFormat.StatColor(a.Stat) : UiKit.Purple);
                LastTrainingStill = still;
            }
            RunWeek(() => Career.Perform(a), kind);
        }

        public void DoQuickWeek() => RunWeek(() => Career.QuickWeek(), WeekKind.Quick);

        public void DoSkip(int weeks) => RunWeek(() => Career.SkipTime(weeks), WeekKind.Skip);

        void RunWeek(Func<WeekReport> step, WeekKind kind)
        {
            if (Career == null || Busy) { _trainingFlash = null; return; }
            if (Career.PendingFall != null && kind != WeekKind.Normal)
            {
                _trainingFlash = null;
                OpenFall(Career.PendingFall);
                return;
            }
            WeekReport report;
            TipsQuiet = false;
            BeginWeekFeedback();
            try { report = step(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                _weekBefore = null;
                _trainingFlash = null;
                Router.Message("Can't do that this week", e.Message);
                return;
            }
            HandleReport(report, kind);
        }

        void HandleReport(WeekReport report, WeekKind kind)
        {
            LastReport = report;
            var pm = Career.PendingMatch;
            if (report != null && report.AwaitingMatch && pm != null)
            {
                bool watch = kind == WeekKind.Normal || pm.IsTutorialMatch || pm.IsShowdown;
                if (!watch)
                {
                    try { report = Career.SimulatePendingMatch(); }
                    catch (Exception e) { Debug.LogException(e); Router.Message("Match failed", e.Message); return; }
                    RunInterstitials(report, kind, false);
                    return;
                }
                PlayPendingMatch(pm, kind);
                return;
            }
            RunInterstitials(report, kind, false);
        }

        /// <summary>True from the end of a story chapter until the player's next move, so no tip follows the story.</summary>
        public bool TipsQuiet { get; set; }

        // ------------------------------------------------------------------ the first week (tutorial)

        void BeginFirstWeek()
        {
            ShowHub();
            var intro = Career.PendingTierIntro;
            if (intro != null)
            {
                Router.PushModal(Interstitials.TierIntro(this, intro, () => { Career.AcknowledgeTierIntro(); Autosave(); FightNightCard(); }));
                return;
            }
            FightNightCard();
        }

        void FightNightCard()
        {
            var pd = PresetWrestlers.Promotion(Career.Save.HomePromotionId);
            var modal = UiKit.Modal(out var card, 720, UiKit.Yellow);
            card.Add(UiKit.Headline(UiFormat.Week(Career.Week).ToUpperInvariant() + ": FIGHT NIGHT", 48, UiKit.Paper));
            card.Add(UiKit.Text(Career.IsYoungLion
                ? "The Dojo. Mats, a ring older than you, and seniors who don't go easy. " + Career.Player.Name + " wrestles tonight."
                : (pd != null ? pd.Arena + ". " : "") + "Somebody dragged a mattress into the yard and called it a ring. " + Career.Player.Name + " wrestles tonight.", 20));
            card.Add(UiKit.Spacer(8));
            card.Add(UiKit.Text(Career.Save.SimpleMode
                ? "Simple mode: the match plays itself and you'll see the result, the stars and the highlights."
                : "Before the bell, the TALE OF THE TAPE shows the real odds (200 simulated matches). In the ring, watch the MOMENTUM bars: finishers land when momentum is high. Speed (keys 1-3) and SKIP (S) are at the top.", 17, UiKit.Muted));
            var row = UiKit.Row(); row.style.marginTop = 14;
            row.Add(UiKit.Button("Warm up and wrestle", () =>
            {
                Router.CloseModal(modal);
                RunWeek(() => Career.Presence(), WeekKind.Normal);
            }, UiKit.Red, UiKit.Paper, 22));
            row.Add(UiKit.Button("Look around first", () => Router.CloseModal(modal), UiKit.Paper));
            card.Add(row);
            card.Add(UiKit.Text("After the match, pick one move each week from the Career hub.", 13, UiKit.Muted));
            Router.PushModal(modal);
            Router.SetDismiss(modal, () => Router.CloseModal(modal));
        }

        // ------------------------------------------------------------------ playing a booked match

        /// <summary>The wrestler (by generation) whose debut has been handled since the career was loaded.</summary>
        int _debutShown = -1;

        void PlayPendingMatch(PendingMatch pm, WeekKind kind)
        {
            Busy = true;
            if (pm.IsTutorialMatch) pm.Config.Tutorial = true; // scripted-ish first match (same config object is stored for replay)
            var looks = new WrestlerLook[4];
            looks[0] = WrestlerLook.Of(Career.Player);

            var story = Career.StoryBeforeMatch(pm);
            if (story.Count > 0)
            {
                _storyThisWeek = true;
                StoryPlayer.Play(this, story, true, () => ShowTape(pm, looks, kind));
                return;
            }

            int generation = Career.Save.Generation;
            if (generation > 0 && Career.Player.Matches == 0 && _debutShown != generation)
            {
                _debutShown = generation;
                if (CareerScenes.ShouldPlay(this, "debut:" + generation))
                {
                    CareerScenes.Debut(this, Career.Player.Name, () => PlayPendingMatch(pm, kind));
                    return;
                }
            }

            ShowTape(pm, looks, kind);
        }

        void ShowTape(PendingMatch pm, WrestlerLook[] looks, WeekKind kind)
        {
            Router.SetVisible(false);
            Toasts?.Clear();
            string rivalryLine = RivalryLine(pm);
            try
            {
                TaleOfTheTapeScreen.Show(pm.Config, pm.AvgPopularity, rivalryLine, () => { Curtain.Dip(transform); BeforeBell(pm, looks, kind); }, looks, pm.IsDreamMatch ? "DREAM MATCH" : null);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                BeforeBell(pm, looks, kind);
            }
        }

        // ------------------------------------------------------------------ THE SHOWDOWN

        ShowdownContext _showdownCtx;
        bool _showdownMusic;

        /// <summary>After the Tale of the Tape: the Showdown plays its cutscene (skippable), everything else goes straight to the match.</summary>
        void BeforeBell(PendingMatch pm, WrestlerLook[] looks, WeekKind kind)
        {
            if (pm == null || !pm.IsShowdown) { StartMatch(pm, looks, kind); return; }
            Cinematics.FoeName = null; // the Showdown is against The Rival, not last week's opponent
            ShowdownIntro intro;
            try
            {
                _showdownCtx = Career.ShowdownContextFor(pm);
                intro = ShowdownScript.BuildIntro(_showdownCtx);
            }
            catch (Exception e) { Debug.LogException(e); StartMatch(pm, looks, kind); return; }
            _showdownMusic = true;
            Music.PlayShowdown();
            Router.SetVisible(true);
            Router.PushModal(ShowdownCutscene.Intro(this, intro, () =>
            {
                Router.SetVisible(false);
            Toasts?.Clear();
                StartMatch(pm, looks, kind);
            }));
        }

        string RivalryLine(PendingMatch pm)
        {
            if (pm.IsYoungLion) return "A senior across the ring. Losing is expected: give them a match to remember.";
            if (pm.IsExcursion) return "Far from home. Nobody here knows the name yet.";
            var r = Career.Rivalry(pm.OpponentId);
            if (r == null || r.Meetings == 0) return pm.IsTutorialMatch ? "First match. Nobody knows your name yet." :
                Balance.ContenderWinEarnsShot && pm.Label == Balance.LabelContender ? "First meeting · WIN AND THE TITLE SHOT IS YOURS" : "First meeting.";
            string s = "Rivalry " + r.Meter + "/100 · head-to-head " + UiFormat.Record(r.PlayerWins, r.PlayerLosses);
            if (pm.IsGrudge) s += " · GRUDGE MATCH";
            if (Balance.ContenderWinEarnsShot && pm.Label == Balance.LabelContender) s += " · WIN AND THE TITLE SHOT IS YOURS";
            return s;
        }

        bool OpponentIsRival(PendingMatch pm)
        {
            try { return Career?.World?.Npc(pm.OpponentId)?.IsRival == true; }
            catch (Exception) { return false; }
        }

        void StartMatch(PendingMatch pm, WrestlerLook[] looks, WeekKind kind)
        {
            Toasts?.Clear();
            var opts = new MatchPresentationOptions
            {
                Tutorial = pm.IsTutorialMatch,
                AvgPopularity = pm.AvgPopularity,
                IsTitle = pm.IsTitleMatch,
                Speed = Settings.SpeedOverride,
                ShowBlood = Settings.Blood,
                PlayerTeam = 0,
                ShowResultsPanel = true,
                Looks = looks,
                ArenaName = pm.ArenaName ?? "",
                MatchTitle = MatchTitle(pm),
                KeepMusicThroughEntrances = pm.IsShowdown && _showdownMusic,
                RivalTeam = !pm.IsTag && OpponentIsRival(pm) ? 1 : -1,
            };
            try
            {
                var slots = Career.CareerSlots();
                foreach (var kv in slots) opts.CommentarySlots[kv.Key] = kv.Value ?? "";
                opts.CommentarySlots["arena"] = pm.ArenaName ?? "";
                opts.StoryCorner = Career.StoryCornerFor(pm);
                opts.StoryLines = Career.StoryBoothLines(pm);
            }
            catch (Exception e) { Debug.LogException(e); }

            ApplyAudioSettings();
            try
            {
                MatchDirector.Play(pm.Config, opts, result => OnMatchFinished(result, kind));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                OnMatchFinished(null, kind);
            }
        }

        static string MatchTitle(PendingMatch pm)
        {
            if (pm.IsTutorialMatch) return "YOUR FIRST MATCH";
            if (pm.IsFinalMatch) return "THE FINAL MATCH";
            if (!string.IsNullOrEmpty(pm.Label)) return pm.Label.ToUpperInvariant();
            if (pm.IsTitleMatch) return "TITLE MATCH";
            if (pm.IsGrudge) return "GRUDGE MATCH";
            return "";
        }

        void OnMatchFinished(MatchResult result, WeekKind kind)
        {
            var showdownPm = Career.PendingMatch != null && Career.PendingMatch.IsShowdown ? Career.PendingMatch : null;
            WeekReport report;
            try { report = Career.CompleteMatch(result); }
            catch (Exception e)
            {
                Debug.LogException(e);
                try { MatchDirector.Instance?.Teardown(); } catch (Exception) { }
                Busy = false;
                Router.SetVisible(true);
                Router.Message("Match couldn't be recorded", e.Message);
                return;
            }
            try { MatchDirector.Instance?.Teardown(); } catch (Exception e) { Debug.LogException(e); }
            CameraRig.Ensure().SetBackground(UiKit.Backdrop);
            Router.SetVisible(true);
            _showdownEnding = null;
            if (showdownPm != null && _showdownCtx != null && report != null && report.Match != null)
            {
                try { _showdownEnding = ShowdownScript.BuildEnding(_showdownCtx, report.Match.Won); }
                catch (Exception e) { Debug.LogException(e); }
            }
            _showdownMusic = false;
            RunInterstitials(report, kind, true);
        }

        ShowdownEnding _showdownEnding;
        bool _storyThisWeek;

        // ------------------------------------------------------------------ after the week

        /// <summary>
        /// The post-week sequence, one card at a time: autosave → (headless match result) → What did I miss →
        /// tier intro → the Fall (full-screen, the next week's action) → hub.
        /// </summary>
        void RunInterstitials(WeekReport report, WeekKind kind, bool matchWasPresented)
        {
            Busy = true;
            if (report != null) Autosave();
            var steps = new List<Action<Action>>();

            bool wonIt = report?.Match != null && report.Match.Won;
            // A story chapter (or the Showdown's ending) takes the place of this week's career scene.
            bool storyWeek = _storyThisWeek || _showdownEnding != null ||
                (Career.StoryRunning && Career.StoryAfterWeek(report?.Match != null && !wonIt).Count > 0);
            _storyThisWeek = false;
            if (_showdownEnding != null && Career.StoryRunning && !Career.StorySeen(StoryChapter.Ringside))
            {
                // The end of the story is the ending, won or lost.
                bool won = _showdownEnding.Won;
                _showdownEnding = null;
                steps.Add(next => StoryPlayer.Play(this, new List<StoryChapter> { StoryChapter.Ringside }, won, next));
            }
            if (_showdownEnding != null)
            {
                var end = _showdownEnding;
                _showdownEnding = null;
                steps.Add(next =>
                {
                    if (end.Won) Music.PlayShowdown(); else Music.Stop(0.6f);
                    Router.PushModal(ShowdownCutscene.Ending(this, end, next));
                });
            }
            // A week with more to report folds an unwatched result into that one card.
            bool oneCard = !matchWasPresented && report?.Match != null && kind != WeekKind.Normal && Career.MissedEvents.Count > 0;
            if (report != null && report.Match != null && !matchWasPresented && !oneCard)
            {
                var rec = report.Match;
                steps.Add(next => ShowMatchResultCard(rec, next));
            }
            if (kind != WeekKind.Normal && Career.MissedEvents.Count > 0)
            {
                var missed = new List<MissedEvent>(Career.MissedEvents);
                Career.ClearMissedEvents();
                var r = report;
                steps.Add(next => Router.PushModal(Interstitials.WhatDidIMiss(this, missed, r, kind, next, oneCard)));
            }
            else if (kind != WeekKind.Normal) Career.ClearMissedEvents();

            AddSceneSteps(steps, report, storyWeek);
            AddCelebrationSteps(steps);

            steps.Add(next =>
            {
                var intro = Career.PendingTierIntro;
                if (intro == null) { next(); return; }
                Router.PushModal(Interstitials.TierIntro(this, intro, () => { Career.AcknowledgeTierIntro(); Autosave(); next(); }));
            });

            // The story last: it leads into the hub, or into the fall.
            steps.Add(next => StoryPlayer.Play(this, Career.StoryAfterWeek(report?.Match != null && !wonIt), wonIt, next));

            Action finish = () =>
            {
                Busy = false;
                ComputeWeekDeltas();
                if (Hub == null || Router.Current != Hub) ShowHub(Hub != null ? Hub.Tab : HubTab.Career);
                else Hub.Refresh();
                Music.PlayHub(); // a watched match leaves the fight music, sting or silence behind
                PlayWeekFeedback();
                if (Career.PendingFall != null) OpenFall(Career.PendingFall);
            };

            int i = 0;
            Action advance = null;
            advance = () =>
            {
                if (i >= steps.Count) { finish(); return; }
                var s = steps[i++];
                try { s(advance); }
                catch (Exception e) { Debug.LogException(e); advance(); }
            };
            advance();
        }

        void ShowMatchResultCard(MatchRecord rec, Action next)
        {
            Router.PushModal(Interstitials.MatchResult(this, rec, next));
        }

        // ------------------------------------------------------------------ the Fall

        public void OpenFall(FallEvent fall)
        {
            if (fall == null || Busy) return;
            if (FindAnyObjectByType<FallEventScreen>() != null) return;
            var model = new FallScreenModel
            {
                Title = string.IsNullOrEmpty(fall.Title) ? "THE FALL" : fall.Title.ToUpperInvariant(),
                Prose = fall.Prose ?? "",
                FramingLine = string.IsNullOrEmpty(fall.FramingLine) ? "This is where legends are made." : fall.FramingLine,
                IsFirstFall = fall.IsFirstFall,
            };
            if (!string.IsNullOrEmpty(fall.FirstFallLine)) model.FirstFallExplainer = fall.FirstFallLine;
            foreach (var o in fall.Options) model.Options.Add((o.Label, o.ConsequencePreview));
            if (model.Options.Count == 0) return;
            string id = fall.Id;
            FallEventScreen.Show(transform, model, idx =>
            {
                // The confirmation lives inside the Fall screen ("Are you sure?"); the choice is this week's action.
                RunWeek(() => Career.ResolveEvent(id, idx), WeekKind.Normal);
            });
        }

        // ------------------------------------------------------------------ Career History replays

        /// <summary>Re-run a stored match deterministically (config + seed + interventions) and show its highlights.</summary>
        public void WatchHighlights(MatchRecord rec, Action onDone = null)
        {
            if (rec == null || rec.Config == null) return;
            if (Busy && onDone == null) return;
            bool wasBusy = Busy;
            if (rec.Config.TeamA == null || rec.Config.TeamA.Count == 0) { Router.Message("No replay", "This match has no stored setup."); return; }
            Busy = true;
            Router.SetVisible(false);
            Toasts?.Clear();
            var ivs = new List<RecordedIntervention>();
            foreach (var iv in rec.Interventions) ivs.Add(new RecordedIntervention { Tick = iv.Tick, Team = iv.Team, Kind = iv.Kind, Arg = iv.Arg });
            var q = new QualityReport { Stars = rec.Stars, DisplayStars = rec.DisplayStars };
            ApplyAudioSettings();
            var looks = new WrestlerLook[4];
            if (Career != null && Career.TryReplayLook(rec, out var worn, out var variant)) looks[0] = WrestlerLook.FromChoice(worn, variant);
            try
            {
                HighlightsReel.Play(rec.Config, new List<int>(rec.Highlights), q, () =>
                {
                    try { MatchDirector.Instance?.Teardown(); } catch (Exception e) { Debug.LogException(e); }
                    CameraRig.Ensure().SetBackground(UiKit.Backdrop);
                    Busy = wasBusy;
                    Router.SetVisible(true);
                    onDone?.Invoke();
                }, ivs, looks);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Busy = wasBusy;
                Router.SetVisible(true);
                Router.Message("Highlights failed", e.Message, ("OK", onDone, UiKit.Yellow));
            }
        }

        // ------------------------------------------------------------------ watchdog

        float _stuckFor;

        /// <summary>
        /// If the match layer ever stops without calling back (an exception inside a coroutine), the manager UI
        /// would stay hidden. After a short grace period: finish the pending match headlessly and carry on.
        /// </summary>
        void UpdateWatchdog()
        {
            var d = MatchDirector.Instance;
            bool matchLayerIdle = d == null || (!d.IsPlaying && !TaleOfTheTapeScreen.IsOpen && !ResultsPanel.IsOpen);
            if (!Busy || Router == null || Router.Visible || !matchLayerIdle) { _stuckFor = 0; return; }
            _stuckFor += Time.unscaledDeltaTime;
            if (_stuckFor < Balance.UiStuckWatchdogSeconds) return;
            _stuckFor = 0;
            Debug.LogWarning("[Ringside] Match layer stopped without finishing; recovering.");
            try { d?.Teardown(); } catch (Exception e) { Debug.LogException(e); }
            Router.SetVisible(true);
            if (Career != null && Career.PendingMatch != null)
            {
                WeekReport r = null;
                try { r = Career.SimulatePendingMatch(); } catch (Exception e) { Debug.LogException(e); }
                RunInterstitials(r, WeekKind.Normal, false);
            }
            else { Busy = false; RefreshHub(); }
        }
    }
}
