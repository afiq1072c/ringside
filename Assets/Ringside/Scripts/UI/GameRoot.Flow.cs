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

    /// <summary>The week loop as the player sees it: action → (walk to the ring → match → results) → interstitials → back in the room.</summary>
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
            RunWeek(() => Career.Perform(a), kind);
        }

        public void DoQuickWeek() => RunWeek(() => Career.QuickWeek(), WeekKind.Quick);

        public void DoSkip(int weeks) => RunWeek(() => Career.SkipTime(weeks), WeekKind.Skip);

        void RunWeek(Func<WeekReport> step, WeekKind kind)
        {
            if (Career == null || Busy) return;
            if (Career.PendingFall != null && kind != WeekKind.Normal)
            {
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
                bool watch = kind == WeekKind.Normal || pm.IsTutorialMatch || pm.IsShowdown || pm.IsFinalMatch;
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

        /// <summary>The last week that ran: the room says in a line what happened.</summary>
        public WeekReport LastReport { get; private set; }

        // ------------------------------------------------------------------ the first week (tutorial)

        /// <summary>
        /// New Career runs straight from the name into the first night: the chapter, the walk to the ring, the match.
        /// No cards in between.
        /// </summary>
        void BeginFirstWeek()
        {
            ShowHome();
            if (Career.PendingTierIntro != null) Career.AcknowledgeTierIntro(); // the story sets the scene
            Curtain.Dip(transform);
            RunWeek(() => Career.Presence(), WeekKind.Normal);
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
                StoryPlayer.Play(this, story, true, () => ToTheRing(pm, looks, kind));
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

            ToTheRing(pm, looks, kind);
        }

        void ToTheRing(PendingMatch pm, WrestlerLook[] looks, WeekKind kind)
        {
            try { if (WalkToTheRing(pm, looks, kind)) return; }
            catch (Exception e) { Debug.LogException(e); }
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
            if (pm.IsYoungLion) return "A senior across the ring. {expect} A loss costs nothing: make it memorable."; // the poster fills {expect} from the odds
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
                Robe = Career.Owns(Purchase.Entrance),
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
                opts.BoothHeard = Career.Save.BoothHeard ??= new System.Collections.Generic.List<string>(); // null in older saves
                opts.StoryCorner = Career.StoryCornerFor(pm);
                opts.StoryLines = Career.StoryBoothLines(pm);
            }
            catch (Exception e) { Debug.LogException(e); }

            ApplyAudioSettings();
            Curtain.Behind(transform, () =>
            {
                try
                {
                    using (Hitch.Time("match start")) MatchDirector.Play(pm.Config, opts, result => OnMatchFinished(result, kind));
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    OnMatchFinished(null, kind);
                }
            });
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
                ShowHome(); // not left standing at the curtain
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
        /// tier intro → the Fall (full-screen, the next week's action) → the room.
        /// </summary>
        void RunInterstitials(WeekReport report, WeekKind kind, bool matchWasPresented)
        {
            Busy = true;
            if (report != null) Autosave();
            var steps = new List<Action<Action>>();
            int i = 0;
            bool retired = false;

            // Somebody retired in the office or after a fall: that is all this week is about.
            if (_weekBefore != null && Career.Save.Generation > _weekBefore.Generation)
            {
                retired = true;
                AddRetirementSteps(steps, false);
                RunSteps();
                return;
            }
            // The final match: the question comes in the ring, after the bell (and after the story's ending, if this was that too).
            bool lastBell = report != null && !StoryPlayer.Off && Career.FinalMatchQuestion != null && report.Log.Exists(e => e.Type == "FINAL_MATCH");
            int answer = 1;
            Action<Action> askInTheRing = next => StoryPlayer.FinalBell(this, report.Match != null && report.Match.Won, a => { answer = a; next(); });

            bool wonIt = report?.Match != null && report.Match.Won;
            // A story chapter (or the Showdown's ending) takes the place of this week's career scene.
            bool storyWeek = _storyThisWeek || lastBell || _showdownEnding != null ||
                (Career.StoryRunning && (Career.StoryAfterWeek(report?.Match != null && !wonIt).Count > 0 || Career.StoryBeatNow(report?.Match != null && !wonIt) != null));
            _storyThisWeek = false;
            bool afterTheEnding = _showdownEnding != null || lastBell;
            bool asked = false;
            if (_showdownEnding != null && Career.StoryRunning && !Career.StorySeen(StoryChapter.Ringside))
            {
                // The end of the story is the ending, won or lost.
                bool won = _showdownEnding.Won;
                _showdownEnding = null;
                steps.Add(next => StoryPlayer.Play(this, new List<StoryChapter> { StoryChapter.Ringside }, won, next));
                if (lastBell) steps.Add(askInTheRing);
                steps.Add(next => StoryPlayer.Epilogue(this, answer == 0, next));
                asked = true;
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
            if (lastBell)
            {
                if (!asked) steps.Add(askInTheRing);
                steps.Add(next =>
                {
                    Career.AnswerFinalMatch(answer);
                    Autosave();
                    if (answer == 0) { steps.Clear(); i = 0; retired = true; AddRetirementSteps(steps, true); }
                    next();
                });
            }
            // A week with more to report folds an unwatched result into that one card.
            bool oneCard = !matchWasPresented && report?.Match != null && kind != WeekKind.Normal && Career.MissedEvents.Count > 0;
            if (report != null && report.Match != null && !matchWasPresented && !oneCard)
            {
                var rec = report.Match;
                steps.Add(next => ShowMatchResultCard(rec, next));
            }
            // Nothing is reported straight after the ending: the scene is the last word of that night.
            if (kind != WeekKind.Normal && Career.MissedEvents.Count > 0 && !afterTheEnding)
            {
                var missed = new List<MissedEvent>(Career.MissedEvents);
                Career.ClearMissedEvents();
                var r = report;
                steps.Add(next => Router.PushModal(Interstitials.WhatDidIMiss(this, missed, r, kind, next, oneCard)));
            }
            else if (kind != WeekKind.Normal) Career.ClearMissedEvents();

            AddSceneSteps(steps, report, storyWeek);
            AddCelebrationSteps(steps, afterTheEnding);

            steps.Add(next =>
            {
                var intro = Career.PendingTierIntro;
                if (intro == null) { next(); return; }
                Router.PushModal(Interstitials.TierIntro(this, intro, () => { Career.AcknowledgeTierIntro(); Autosave(); next(); }));
            });

            // The story last: it leads back into the room, or into the fall.
            steps.Add(next => StoryPlayer.Play(this, Career.StoryAfterWeek(report?.Match != null && !wonIt), wonIt, next));
            // Or a short scene, in a week that has no chapter.
            steps.Add(next => StoryPlayer.Beat(this, Career.StoryBeatNow(report?.Match != null && !wonIt), next));

            RunSteps();

            void Finish()
            {
                Busy = false;
                ComputeWeekDeltas();
                Music.HubTier = Career.Player.Tier;
                Music.PlayHub(); // a watched match leaves the fight music, sting or silence behind
                if (retired) StartOver(); else WalkOn(); // after the music: the room may pick its own
                PlayWeekFeedback();
                if (Career.PendingFall != null) OpenFall(Career.PendingFall);
            }

            void RunSteps()
            {
                if (i >= steps.Count) { Finish(); return; }
                var s = steps[i++];
                try { s(RunSteps); }
                catch (Exception e) { Debug.LogException(e); RunSteps(); }
            }
        }

        /// <summary>
        /// After a career, in this order: the goodbye (and for the first wrestler "The Boots, Again"), the career on one page,
        /// the new wrestler, and then the room they start in. Their debut is a week away.
        /// </summary>
        void AddRetirementSteps(List<Action<Action>> steps, bool seenInTheRing)
        {
            var hall = Career.Save.HallOfFame;
            var who = hall[hall.Count - 1];
            // Nothing else of that week is reported: it belonged to somebody whose career is over.
            Career.ClearMissedEvents();
            Career.AcknowledgeTierIntro();
            _weekBefore = null;
            _weekLog.Clear();
            LastWeekDeltas.Clear();
            LastReport = null;
            steps.Add(next => StoryPlayer.Goodbye(this, who, seenInTheRing, next));
            steps.Add(next => Router.PushModal(CareerSummaryPage.Build(this, CareerSummary.Of(Career.Save, who), next)));
            steps.Add(ShowNewRookie);
        }

        /// <summary>The next wrestler, before their first week.</summary>
        void ShowNewRookie(Action next) => next();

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
            else
            {
                Busy = false;
                if (!(Router.Current is BookScreen)) ShowHome(); // a replay watched from a page stays on it
            }
        }
    }
}
