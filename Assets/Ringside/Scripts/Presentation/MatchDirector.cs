using System;
using System.Collections;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Data;
using Ringside.Quality;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Presents a match: owns a <see cref="MatchSimulator"/>, steps it on a beat per tick (MatchPacing / speed),
    /// buffers each tick's events and turns them into pose-to-pose animation (attacker move, defender sells on
    /// the hit frame), juice (hit-stop, flash, speed lines, shake, punch-zoom scaled by crowd), commentary,
    /// momentum bars, clock, crowd, audio, tags. The sim never knows it is being watched.
    ///
    /// Entry: <see cref="Play"/>. Skip to result is first-class (RunToEnd, then results/highlights).
    /// </summary>
    public sealed partial class MatchDirector : MonoBehaviour
    {
        // ================================================================== public API

        public static MatchDirector Instance { get; private set; }
        /// <summary>The last finished match (config incl. seed, result, quality, highlight indices, interventions). Save this.</summary>
        public static MatchSummary LastSummary { get; private set; }
        /// <summary>Fires when a match finishes (before the results panel), live or skipped.</summary>
        public static event Action<MatchSummary> MatchPresented;

        public static MatchDirector Ensure()
        {
            if (Instance == null)
            {
                Instance = FindAnyObjectByType<MatchDirector>();
                if (Instance == null) Instance = new GameObject("MatchDirector").AddComponent<MatchDirector>();
            }
            return Instance;
        }

        /// <summary>Build the stage and play the match. <paramref name="onFinished"/> runs after Continue on the results panel (or at the end if ShowResultsPanel is false).</summary>
        public static void Play(MatchConfig cfg, MatchPresentationOptions opts, Action<MatchResult> onFinished) =>
            Ensure().PlayInternal(cfg, opts ?? new MatchPresentationOptions(), onFinished);

        public bool IsPlaying => _running;
        public bool IsHighlights => _highlightMode;
        public float Speed => _speed;
        public MatchSimulator Simulator => _sim;

        public void SetSpeed(float speed)
        {
            _speed = MatchSpeeds.Normalize(speed);
            MatchTime.Speed = PlayRate;
            _hud?.SetSpeed(_speed);
        }

        /// <summary>Skip: run the sim to the end instantly and go to the result (in highlights: end the reel).</summary>
        public void SkipToResult() { if (_running) _skipRequested = true; }

        /// <summary>Re-run the last match: same config + seed + recorded interventions.</summary>
        public void Replay()
        {
            var s = LastSummary;
            if (s == null || s.Config == null) return;
            ResultsPanel.Hide();
            var opts = (s.Options ?? new MatchPresentationOptions()).CloneForReplay(s.Interventions);
            opts.Speed = _speed; // the speed bar's current pick
            PlayInternal(s.Config, opts, _onFinished);
        }

        /// <summary>Highlights of the last match.</summary>
        public void WatchHighlights(Action onDone = null)
        {
            var s = LastSummary;
            if (s == null || s.Config == null) return;
            ResultsPanel.Hide();
            PlayHighlights(s.Config, s.HighlightIndices, s.Quality, s.Interventions, onDone ?? ShowResults);
        }

        /// <summary>Remove the match world and HUD (camera stays).</summary>
        public void Teardown()
        {
            StopAllCoroutines();
            _running = false;
            _highlightMode = false;
            _audio?.StopAll();
            MatchTime.Speed = 1f;
            _hud?.Destroy(); _hud = null;
            _lock = null; _inEntrance = false; _refCount = null;
            _ref = null; _refView = null; _refRoot = null; _pinCount = null;
            ResetHardcore();
            if (_world != null) Destroy(_world.gameObject);
            _world = null; _stage = null; _sim = null;
            for (int i = 0; i < 4; i++) _views[i] = null;
        }

        // ================================================================== state

        sealed class WrestlerView
        {
            public int Slot, Team;
            public WrestlerSnapshot W;
            public PoseAnimator Anim;
            public PoseAnimatorCore Core => Anim.Core;
            public bool InRing;
            public WrestlerLook Look;
            /// <summary>Where the body is on screen (follows the sim's RingLocation once the travel has played).</summary>
            public RingLocation Loc;
            /// <summary>Scripted travel (outside action, lock-up approach); null when the pose animator drives.</summary>
            public Animation.Pixel.PixelPath Path;
            public int PathFrame;
        }

        sealed class ImpactInfo
        {
            public WrestlerView Atk, Def;
            public MoveDef Move;
            public bool Finisher;
            public MatchEvent Counter;
            /// <summary>The named move that answers a blocked finisher (MatchDirector.Sequences), null for any other move.</summary>
            public MatchEvent Answer;
            public string SellName;
            /// <summary>Outside spot type (Dive, FloorBrawl, BarricadeWhip, ApronSpot) or null for in-ring moves.</summary>
            public MatchEventType? Spot;
            /// <summary>The sim said the move landed (the lock-up shove goes to the loser).</summary>
            public bool Landed;
            /// <summary>The tick it belongs to (0 = not a tick's main move).</summary>
            public int Tick;
        }

        readonly WrestlerView[] _views = new WrestlerView[4];
        readonly List<MatchEvent> _buffer = new List<MatchEvent>();
        readonly int[] _legal = { 0, 2 };
        Transform _world;
        CameraRig _cam;
        IArenaView _arena;
        MatchAudio _audio;
        ImpactFx _fx;
        MatchHud _hud;
        AnimationStage _stage;
        MatchSimulator _sim;
        MatchConfig _cfg;
        MatchPresentationOptions _opts;
        Action<MatchResult> _onFinished;
        MatchCommentator _commentator;
        List<RecordedIntervention> _recorded = new List<RecordedIntervention>();
        float _speed = Balance.SpeedNormal, _frameAccum;
        bool _running, _skipRequested, _highlightMode, _scripted;

        AnimationDatabase Db => AnimationDataLoader.Database;

        void Awake()
        {
            if (Instance == null) Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ================================================================== setup

        void PlayInternal(MatchConfig cfg, MatchPresentationOptions opts, Action<MatchResult> onFinished)
        {
            ResultsPanel.Hide();
            BuildStage(cfg, opts);
            _onFinished = onFinished;
            _recorded = new List<RecordedIntervention>();
            if (opts.ReplayInterventions != null)
            {
                foreach (var iv in opts.ReplayInterventions)
                {
                    _sim.ScheduleIntervention(iv.Tick, iv.Team, iv.Kind, iv.Arg);
                    _recorded.Add(iv);
                }
            }
            PrepareCut(opts.ReplayInterventions);
            _commentator.Context.Story = _cut.Story;
            _shownMoves.RealHolds = _cut.Clinic;
            _hud.SetMode(opts.ReplayInterventions != null ? "REPLAY" : "");
            _hud.ShowControls(true);
            SetSpeed(opts.ResolveSpeed(cfg));
            _running = true;
            StartCoroutine(LiveLoop());
        }

        void BuildStage(MatchConfig cfg, MatchPresentationOptions opts)
        {
            Teardown();
            _cfg = cfg;
            _steelOut = cfg.Stipulation == MatchStipulation.Hardcore;
            _opts = opts;
            _skipRequested = false;
            _scripted = false;
            _bellRung = false; _comebackMusic = false; _skipEntrance = false; _inEntrance = false; _lock = null;
            _frameAccum = 0;
            _clockScale = MatchPacing.ClockScaleFor(_opts.ResolveIsBig(_cfg), _cfg); MatchPacing.CurrentScale = _clockScale; _signatureAnim = null; _signatureActor = -1;

            _world = new GameObject("MatchWorld").transform;
            _world.SetParent(transform, false);
            _pixel = opts.PixelArt;
            _cam = CameraRig.Ensure();
            _cam.SetPixelMode(_pixel);
            _cam.FocusPx = null;
            _cam.SnapTo(0f);
            EnsureLight();
            if (_pixel) { _pixArena = PixelArenaView.Build(_world, cfg.Tier, cfg.Seed, cfg.Venue); _pixArena.SetStory(opts.StoryCorner); _arena = _pixArena; }
            else { _pixArena = null; _arena = ArenaView.Build(_world, cfg.Tier, cfg.Seed); }
            _cam.SetBackground(_arena.SkyColor);
            StartBigNight();
            _audio = MatchAudio.Ensure(transform);
            _fx = new GameObject("ImpactFx").AddComponent<ImpactFx>();
            _fx.transform.SetParent(_world, false);
            _pfx = new GameObject("PixelFx").AddComponent<PixelFx>();
            _pfx.transform.SetParent(_world, false);
            _refCount = _pixel ? PixelRefCount.Build(_world, _cam.transform) : null;

            _stage = new AnimationStage();
            _stage.OnImpact += HandleImpact;

            _sim = new MatchSimulator(cfg);
            _sim.OnEvent += e => _buffer.Add(e);
            _buffer.Clear();
            _commentator = new MatchCommentator(cfg, opts);
            _shownMoves = new ShownMoves();
            _legal[0] = 0; _legal[1] = 2;

            for (int slot = 0; slot < 4; slot++)
            {
                var w = _sim.Wrestler(slot);
                if (w == null) continue;
                var look = opts.Looks != null && slot < opts.Looks.Length && opts.Looks[slot] != null ? opts.Looks[slot] : WrestlerLook.FromName(w.Name, w.Archetype);
                var go = new GameObject("Wrestler " + slot + " " + w.Name);
                go.transform.SetParent(_world, false);
                var anim = go.AddComponent<PoseAnimator>();
                if (_pixel)
                {
                    // SPRITE VIEW: one procedural pixel sprite per pose name, palette-swapped from the look.
                    anim.InitPixel(Db.For(w.Archetype), PixelWrestlerView.Build(go.transform, PixelSprites.LookFrom(look, w.Archetype, w.Name)), w.Name);
                    anim.WalkSpeedPerFrame = Balance.WalkSpeed * Balance.PixelMotionScale / Balance.AnimFramesPerSecond;
                }
                else
                {
                    var rig = WrestlerRig.Build(go.transform, w.Name, look, 0);
                    anim.Init(Db.For(w.Archetype), rig, w.Name);
                }
                _stage.Add(anim.Core);
                _views[slot] = new WrestlerView { Slot = slot, Team = MatchSimulator.TeamOf(slot), W = w, Anim = anim, Look = look };
            }
            BuildReferee();
            PlaceAll(spread: true);

            _hud = new MatchHud
            {
                OnSpeed = PickSpeed, OnSkip = SkipToResult, OnSkipEntrance = SkipEntrance,
            };
            if (!_highlightMode) _hud.Pause = new MatchPauseMenu(PickSpeed, () => _speed, SkipToResult);
            _hud.SetNames(TeamName(0), TeamName(1));
            _hud.SetTitle(TitleText());
            _hud.SetClock(0);
            ShowFallScore(0, 0);
            _audio.StartCrowd((float)Balance.BaseCrowd[Mathf.Clamp(cfg.Tier, 0, 3)] / 100f * 0.5f);
        }

        static void EnsureLight()
        {
            // URP 2D: sprites use the unlit material, but a global light keeps any default (lit) sprite visible too.
            if (FindAnyObjectByType<UnityEngine.Rendering.Universal.Light2D>() != null) return;
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
            light.intensity = 1f;
        }

        string TeamName(int team)
        {
            var list = team == 0 ? _cfg.TeamA : _cfg.TeamB;
            return list.Count == 2 ? list[0].Name + " & " + list[1].Name : list[0].Name;
        }

        string TitleText()
        {
            string rules = _cfg.Stipulation == MatchStipulation.TwoOutOfThreeFalls ? "  |  2 OUT OF 3 FALLS"
                         : _cfg.Stipulation == MatchStipulation.Hardcore ? "  |  HARDCORE"
                         : _cfg.Stipulation == MatchStipulation.IronMan ? "  |  IRON MAN" : "";
            if (!string.IsNullOrEmpty(_opts.MatchTitle)) return _opts.MatchTitle + rules;
            string stakes = _opts.ResolveIsTitle(_cfg) ? "TITLE MATCH" : _cfg.Stakes == Stakes.Grudge ? "GRUDGE MATCH" :
                _cfg.Stakes == Stakes.TournamentLate || _cfg.Stakes == Stakes.TournamentEarly ? "TOURNAMENT" : _cfg.IsTag ? "TAG TEAM MATCH" : "SINGLES MATCH";
            string[] tiers = { "BACKYARD", "INDIES", "TV", "THE DOME" };
            return tiers[Mathf.Clamp(_cfg.Tier, 0, 3)] + "  |  " + stakes + rules;
        }

        /// <summary>Put legal wrestlers in the ring and partners on the apron. Spread = opening positions.</summary>
        void PlaceAll(bool spread)
        {
            for (int team = 0; team < 2; team++)
            {
                int side = team == 0 ? -1 : 1;
                for (int i = 0; i < 2; i++)
                {
                    int slot = team * 2 + i;
                    var v = _views[slot];
                    if (v == null) continue;
                    var simLoc = _pixel && _sim != null ? _sim.Location(slot) : RingLocation.InRing;
                    if (slot == _legal[team] && simLoc == RingLocation.Floor) PutOnFloor(v, side * Spacing / 2f);
                    else if (slot == _legal[team] && simLoc == RingLocation.Apron) PutOnFrontApron(v, side * Spacing / 2f);
                    else if (slot == _legal[team]) PutInRing(v, side * (spread ? Spacing : Spacing / 2f));
                    else PutOnApron(v);
                    v.Core.SetPose(PoseNames.Idle);
                    v.Core.RootX = 0;
                    v.Anim.Facing = -side;
                    v.Anim.Apply();
                }
            }
            PlaceReferee();
        }

        void PutInRing(WrestlerView v, float x)
        {
            v.InRing = true;
            v.Loc = RingLocation.InRing; v.Path = null;
            v.Anim.SpriteOverride = null; v.Anim.LiftPx = 0;
            v.Anim.MinX = -RingHalf; v.Anim.MaxX = RingHalf;
            v.Anim.Scale = _pixel ? Balance.PixelMotionScale : Balance.WrestlerScale;
            v.Anim.Snap(Mathf.Clamp(x, -RingHalf, RingHalf), FloorY);
            v.Anim.SetSortingBase(v.Team == 0 ? 100 : 160);
        }

        void PutOnApron(WrestlerView v)
        {
            v.InRing = false;
            v.Loc = RingLocation.Apron; v.Path = null;
            v.Anim.SpriteOverride = null; v.Anim.LiftPx = 0;
            if (_pixel) { PutPartnerOnApron(v); return; }
            float x = (v.Team == 0 ? -1 : 1) * (_pixel ? Balance.PixelApronX : Balance.ApronOffsetX);
            v.Anim.MinX = x; v.Anim.MaxX = x;
            v.Anim.Scale = _pixel ? Balance.PixelMotionScale : Balance.ApronScale;
            v.Anim.Snap(x, _pixel ? FloorY : Balance.RingFloorY + Balance.ApronOffsetY);
            v.Anim.Facing = v.Team == 0 ? 1 : -1;
            v.Anim.SetSortingBase(v.Team == 0 ? -200 : -170); // behind the ropes
        }

        WrestlerView View(int slot) => slot >= 0 && slot < 4 ? _views[slot] : null;
        WrestlerView Legal(int team) => _views[_legal[team]];

        // ================================================================== frame loop

        void Update()
        {
            if (_stage == null) return;
            if (_bellRung && _running && !_highlightMode && !_skipRequested) _watched1x += Time.deltaTime * _speed;
            _frameAccum += Time.deltaTime * Balance.AnimFramesPerSecond * PlayRate;
            int steps = 0;
            while (_frameAccum >= 1f && steps < 32)
            {
                _frameAccum -= 1f; steps++;
                if (_stage.Step())
                {
                    for (int i = 0; i < 4; i++) { _views[i]?.Anim.FrameTick(); if (_views[i]?.Path != null) _views[i].PathFrame++; }
                    _pfx?.FrameTick();
                    _pixArena?.FrameTick();
                    _tagFrame++;
                    for (int t = 0; t < 2; t++) if (_cheer[t] > 0) _cheer[t]--;
                    _refCount?.FrameTick();
                    TickReferee();
                }
            }
            if (_frameAccum > 1f) _frameAccum = 1f;

            if (_inEntrance) UpdateEntranceInput();
            else UpdateBlocking();
            UpdateGrappleLock();
            if (_pixel && !_inEntrance) UpdatePartners();
            BeginMovesFrame();
            for (int i = 0; i < 4; i++) ApplyPath(_views[i]);
            EndMovesFrame();
            for (int i = 0; i < 4; i++) _views[i]?.Anim.Apply();
            ApplyReferee();
            ApplyWeapons();
            PlaceMoveCaption();

            var a = Legal(0); var b = Legal(1);
            if (a != null && b != null) _cam.TargetX = Mathf.Clamp((a.Anim.HomeX + b.Anim.HomeX) * 0.5f, -2f, 2f);
            if (_pixel && !_inEntrance && a != null && b != null) FrameFight(a, b);

            if (_sim != null)
            {
                double crowd = _inEntrance ? _entranceCrowd : _sim.CurrentCrowd;
                _arena?.SetIntensity((float)crowd);
                _audio?.SetCrowd(crowd);
                if (_bellRung && _running && !_highlightMode && !_inEntrance)
                {
                    Music.SetMatchShape(MatchMusicMix.Level(crowd, _sim.CurrentBeat, _watched1x, !_opts.KeepMusicThroughEntrances));
                    // the turn: once per match the bed gives way to the comeback song (the Showdown keeps its own song)
                    if (!_comebackMusic && _sim.CurrentBeat >= MatchBeat.Comeback && _sim.LastTurn && !_opts.KeepMusicThroughEntrances) { _comebackMusic = true; Music.PlayComeback(); }
                }
                if (_hud != null)
                {
                    _hud.SetCrowd(crowd);
                    _hud.SetMomentum(_sim.Momentum(_sim.LegalSlot(0)), _sim.Momentum(_sim.LegalSlot(1)));
                    UpdateClock();
                    _hud.Tick();
                }
            }
        }

        /// <summary>Legal wrestlers face each other and drift back to exchange spacing when idle.</summary>
        void UpdateBlocking()
        {
            var a = Legal(0); var b = Legal(1);
            if (a == null || b == null) return;
            if (!a.Core.IsPlaying && a.Path == null) a.Anim.Facing = b.Anim.HomeX >= a.Anim.HomeX ? 1 : -1;
            if (!b.Core.IsPlaying && b.Path == null) b.Anim.Facing = a.Anim.HomeX > b.Anim.HomeX ? 1 : -1;
            if (_scripted || a.Path != null || b.Path != null || a.Loc != b.Loc) return;
            float center = (a.Anim.HomeX + b.Anim.HomeX) * 0.5f * 0.97f;
            float half = Spacing * 0.5f + _breath * Balance.BreathSpacing * 0.5f;
            if (_breath > 0f) center += Mathf.Sin(Time.time * 1.7f) * Balance.BreathDrift * _breath * 0.5f; // they circle, never stand and stare
            float lo = Mathf.Max(a.Anim.MinX, b.Anim.MinX), hi = Mathf.Min(a.Anim.MaxX, b.Anim.MaxX);
            if (hi - lo < Spacing) return;
            center = Mathf.Clamp(center, lo + half, hi - half);
            bool aLeft = a.Anim.HomeX <= b.Anim.HomeX;
            a.Anim.WalkTarget = center + (aLeft ? -half : half);
            b.Anim.WalkTarget = center + (aLeft ? half : -half);
        }

        /// <summary>
        /// Runs a presentation coroutine (and everything it yields into) so that an exception can't kill the match:
        /// Unity stops the whole coroutine chain on an exception, which froze the match on screen. The error is
        /// logged, the stage is reset to a clean picture and the match carries on with the next tick.
        /// </summary>
        IEnumerator Guarded(IEnumerator inner)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(inner);
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                object current;
                try
                {
                    if (!top.MoveNext()) { stack.Pop(); continue; }
                    current = top.Current;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    RecoverStage();
                    yield break;
                }
                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }
        }

        /// <summary>After a presentation error: drop any lock or scripted path and put everyone back where the sim says.</summary>
        void RecoverStage()
        {
            try
            {
                _scripted = false;
                SetShot(FightShot.Wide);
                if (_pixel) ReleaseGrapple();
                _lock = null;
                _stage.ClearHitStop();
                _refCount?.Hide();
                _pinCount = null;
                _hud.HideBanner();
                _hud.Submission.Hide();
                foreach (var v in _views) if (v != null) v.Path = null;
                if (_sim != null) { _legal[0] = _sim.LegalSlot(0); _legal[1] = _sim.LegalSlot(1); }
                PlaceAll(spread: false);
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        IEnumerator WaitScaled(float seconds1x)
        {
            float t = 0f;
            while (t < seconds1x && !_skipRequested)
            {
                t += Time.deltaTime * PlayRate;
                yield return null;
            }
        }

        IEnumerator WaitUntilIdle(PoseAnimatorCore core, float maxSeconds1x)
        {
            float t = 0f;
            while (core.IsPlaying && t < maxSeconds1x && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
        }

        float Real(float seconds1x) => seconds1x / Mathf.Max(0.01f, PlayRate);

        // ================================================================== live match

        IEnumerator LiveLoop()
        {
            bool ambush = OpensWithAmbush();
            _ambushFirst = ambush && _pixel;
            if (_opts.Entrances && _pixel && !_highlightMode) yield return EntranceSequence();
            if (_ambushFirst && !_skipRequested) yield return Guarded(AmbushSequence(AmbushIn(_cut.EventsAt(1))));
            if (!ambush) _hud.Banner(_cfg.IsTag ? "TAG TEAM!" : "FIGHT!", TeamName(0) + "  vs  " + TeamName(1), Color.white, Real(1.6f));
            if (!_bellRung) _audio.RingBell();
            _bellRung = true;
            _watched1x = 0f;
            if (_opts.KeepMusicThroughEntrances) Music.PlayShowdown(0.45f); // the Showdown song carries on under the final match
            else Music.PlayFightBed();
            if (!_highlightMode) Music.BeginMatchShaping(!_opts.KeepMusicThroughEntrances); // crowd first, then the bed follows the match
            if (_opts.ResolveIsTitle(_cfg)) _audio.Fanfare();
            if (ambush && !_ambushFirst) AmbushCall(AmbushIn(_cut.EventsAt(1)));
            else if (!ambush)
            {
                _hud.AddCommentary(OpeningLine(), UiKit.Gold);
                yield return WaitScaled(1.4f);
            }

            while (!_sim.IsOver)
            {
                if (_skipRequested) break;
                _buffer.Clear();
                _sim.Step();
                var events = new List<MatchEvent>(_buffer);
                if (!_sim.IsOver && !_cut.Shows(_sim.CurrentTick)) { _commentator.Note(events); continue; } // resolved off screen (FightCut)
                float tickStart = Time.time;
                yield return Guarded(PresentTick(events));
                if (_sim.IsOver) break;
                yield return HoldBeat(events, (Time.time - tickStart) * PlayRate);
            }
            if (!_sim.IsOver || _skipRequested) SkipToEnd();
            Finish();
        }

        string OpeningLine()
        {
            string arena = !string.IsNullOrEmpty(_opts.ArenaName) ? _opts.ArenaName : !string.IsNullOrEmpty(_cfg.ArenaName) ? _cfg.ArenaName : "";
            return "The bell rings" + (arena.Length > 0 ? " at " + arena : "") + "! " + TeamName(0) + " vs " + TeamName(1) + ".";
        }

        void SkipToEnd()
        {
            _buffer.Clear();
            if (!_sim.IsOver) _sim.RunToEnd();
            var r = _sim.Result;
            _hud.HideBanner();
            _lines.Clear(); _shownClock = -1; EndBigNight(); SetShot(FightShot.Wide);
            _stage.ClearHitStop();
            _refCount?.Hide();
            // Snap to the final picture.
            _legal[0] = _sim.LegalSlot(0); _legal[1] = _sim.LegalSlot(1);
            PlaceAll(spread: false);
            SyncFallScore();
            SyncHardcore();
            var winner = View(r.WinnerSlot); var loser = View(r.LoserSlot);
            loser?.Core.SetPose(PoseNames.Down);
            PlaceIrregularLoser(r, loser);
            winner?.Core.Play(Db.Moves.Move("Celebrate"));
            PlaceRefereeWithWinner(winner);
            foreach (var l in _commentator.LinesFor(LastEvents(r, 6), _sim.CurrentCrowd, null, 1)) _hud.AddCommentary(l.Text);
            _audio.RingBell();
            _arena.Pop(1f);
            _arena.Ovation(10f); // the whole house on its feet for the finish
        }

        static List<MatchEvent> LastEvents(MatchResult r, int n)
        {
            var list = new List<MatchEvent>();
            for (int i = Math.Max(0, r.Events.Count - n); i < r.Events.Count; i++) list.Add(r.Events[i]);
            return list;
        }

        /// <summary>Seconds of the match from the bell, converted to 1x (logged at the end so real length can be checked).</summary>
        float _watched1x;

        void Finish()
        {
            if (!_highlightMode) Debug.Log("[Ringside] MATCH LENGTH " + Mathf.RoundToInt(_watched1x) + " s at 1x (big=" + _opts.ResolveIsBig(_cfg) + ", clock " + MatchPacing.FormatClock(MatchPacing.ClockSeconds(_sim.CurrentTick, _clockScale)) + ")");
            // Win sting for the player's win; a loss just lets the music drop away.
            if (_sim.Result != null && _sim.Result.WinningTeam == _opts.PlayerTeam) Music.PlaySting(); else Music.PlayDefeat();
            _running = false;
            _skipRequested = false;
            var result = _sim.Result;
            QualityReport quality;
            try { quality = MatchQualityScorer.Score(_cfg, result, _opts.AvgPopularity); }
            catch (Exception e) { Debug.LogException(e); quality = new QualityReport { Stars = 1, DisplayStars = 1 }; }
            List<int> highlights;
            try { highlights = HighlightSelector.Select(result) ?? new List<int>(); }
            catch (Exception e) { Debug.LogException(e); highlights = new List<int>(); }

            LastSummary = new MatchSummary
            {
                Config = _cfg, Result = result, Quality = quality, HighlightIndices = highlights,
                Interventions = new List<RecordedIntervention>(_recorded), Options = _opts,
            };
            _hud.EndPlay();
            try { MatchPresented?.Invoke(LastSummary); } catch (Exception e) { Debug.LogException(e); }

            if (_opts.ShowResultsPanel) ShowResults();
            else _onFinished?.Invoke(result);
        }

        void ShowResults()
        {
            var s = LastSummary;
            if (s == null) return;
            ResultsPanel.Show(s,
                onHighlights: () => WatchHighlights(),
                onReplay: Replay,
                onContinue: () =>
                {
                    ResultsPanel.Hide();
                    var cb = _onFinished;
                    Teardown();
                    cb?.Invoke(s.Result);
                });
        }
        // ================================================================== one tick on screen

        IEnumerator PresentTick(List<MatchEvent> events)
        {
            yield return PresentTickBody(events);
            SayRest(); // whatever had no moment of its own
        }

        IEnumerator PresentTickBody(List<MatchEvent> events)
        {
            _pinSave = null; _intoHold = false; _tickFrom = Time.unscaledTime; _presenting = _sim.CurrentTick;
            var spoken = events;
            if (events.Exists(ev => ev.Type == MatchEventType.Kickout && ev.Detail == "ropes"))
                spoken = events.FindAll(ev => ev.Type != MatchEventType.NearFall && ev.Type != MatchEventType.Kickout); // a rope break, not a cover
            if (!_opts.ShowBlood) spoken = spoken.FindAll(ev => ev.Type != MatchEventType.Blood);
            if (_cfg.Stipulation == MatchStipulation.Hardcore) spoken = spoken.FindAll(ev => ev.Type != MatchEventType.RefCount); // no count-outs, no count
            _signatureAnim = null; _signatureActor = -1;
            _tickEvents = events;
            _tickStart1x = _watched1x;
            _beatFrames = _highlightMode ? 0 : Mathf.RoundToInt((float)_pacer.BeatFor(_sim.CurrentTick) * Balance.AnimFramesPerSecond);
            FrameTickShot(events);

            MatchEvent main = null, counter = null, nearFall = null, kickout = null, end = null, hotTag = null, doubleTeam = null, fall = null, fallStart = null, timeUp = null, overtime = null, pinSave = null, noFall = null;
            foreach (var e in events)
            {
                switch (e.Type)
                {
                    case MatchEventType.Interaction: if (main == null) main = e; break;
                    case MatchEventType.Counter: case MatchEventType.Reversal: if (counter == null) counter = e; break;
                    case MatchEventType.NearFall: if (nearFall == null) nearFall = e; break;
                    case MatchEventType.Kickout: if (kickout == null) kickout = e; break;
                    case MatchEventType.Pin: case MatchEventType.Submission: end = e; break;
                    case MatchEventType.CountOut: case MatchEventType.Disqualification: noFall = e; break;
                    case MatchEventType.PinSave: pinSave = e; break;
                    case MatchEventType.Fall: fall = e; break;
                    case MatchEventType.TimeLimit: timeUp = e; break;
                    case MatchEventType.Overtime: overtime = e; break;
                    case MatchEventType.FallStart: fallStart = e; break;
                    case MatchEventType.HotTag: hotTag = e; break;
                    case MatchEventType.DoubleTeam: doubleTeam = e; break;
                    case MatchEventType.Signature:
                        ShowSignature(e);
                        break;
                }
            }

            PlanLines(spoken, main);
            if (fallStart != null) { yield return FallStartSequence(fallStart); _hud.EndCommentaryBefore(Time.unscaledTime); } // its lines have been read
            int mainIdx = main != null ? events.IndexOf(main) : events.Count;
            if (HasOutside(events, 0, mainIdx)) yield return PresentOutside(events, 0, mainIdx);

            foreach (var e in events)
                if (e.Type == MatchEventType.Urgency) UrgencyCall(e);

            foreach (var e in events)
                if (e.Type == MatchEventType.NearTag) yield return NearTagSequence(e);

            foreach (var e in events)
                if (e.Type == MatchEventType.Tag)
                    yield return TagSequence(e, hotTag != null && hotTag.Detail != MatchSimulator.HotTagStopped);

            if (main == null || main.Exchange <= 0 || main.Link == 0) ReleaseAllLazy(); // a corner hold lasts only as long as its exchange
            if (main != null)
            {
                if (_pixel) yield return EnsureInRing(main);
                PrepareHardcore(events, main);
                if (_pixel && doubleTeam != null) yield return DoubleTeamAssist(doubleTeam);
                if (_pixel && IsTieUp(main.MoveName) && !SeqContinuing(main)) yield return LockupApproach(View(main.Actor), View(main.Target));
                bool finisher = main.MoveName == MoveCatalog.FinisherMoveId;
                if (_pixel) yield return SignalMove(main, finisher); // he calls for it, the other man sways on his feet
                if (finisher)
                {
                    var w = View(main.Actor)?.W;
                    _hud.HideCaption();
                    _hud.Banner(FinishName(View(main.Actor)).ToUpperInvariant() + "!", SurpriseOf(MatchSimulator.SurpriseStolen) != null ? View(main.Target)?.W?.Name + "'s own finisher" : w?.Name ?? "", UiKit.Gold, Real(1.3f));
                    _audio.Sting();
                    _arena.Pop(1f);
                    _arena.Ovation(2.5f);
                    _cam.PunchZoom(Balance.PunchZoomHeavy * Juice());
                }
                // a hold that ends it (or nearly does) goes on once and stays on: SubmissionScene plays it from the takedown
                _intoHold = finisher && main.Hit && pinSave == null && FinishIsHold(main) && ((end != null && end.Type == MatchEventType.Submission)
                    || (fall != null && fall.Detail == "submission") || (kickout != null && kickout.Detail == "ropes"));
                if (_intoHold) { _hud.EndCommentaryBefore(_tickFrom); _hud.HideCaption(); }
                else if (SeqHandles(events, main)) yield return PresentSequenceMove(events, main); // MatchDirector.Sequences: links flow
                else yield return PresentMove(main, counter); // MatchDirector.Moves: variant + set-up (whip, turnbuckle...), then the exchange
                if (finisher && !_intoHold) yield return WaitScaled(Balance.FinisherHoldSeconds);
            }

            FinishHardcore(events);
            if (_pixel && SurpriseOf(MatchSimulator.SurpriseDoubleDown) is MatchEvent both) { yield return DoubleDownSequence(both); yield break; } // MatchDirector.Stories

            if (main != null && HasOutside(events, mainIdx + 1, events.Count)) yield return PresentOutside(events, mainIdx + 1, events.Count);

            if (pinSave != null)
            {
                // saved: nothing else happens on the finish. Cut off: the pin below plays it as it goes through.
                if (pinSave.Detail != MatchSimulator.PinSaveCutOff)
                {
                    yield return PinSaveSequence(pinSave);
                    if (timeUp != null) yield return TimeLimitSequence(timeUp); // an iron man clock can run out on the save
                    if (overtime != null) OvertimeCall();
                    yield break;
                }
                _pinSave = pinSave;
            }
            if (noFall != null) { yield return IrregularSequence(noFall); yield break; } // MatchDirector.Irregular
            if (end != null) { yield return PinSequence(end, nearFall != null); SyncFallScore(); yield break; }
            if (fall != null) yield return FallSequence(fall);
            if (timeUp != null) { yield return TimeLimitSequence(timeUp); yield break; }
            if (overtime != null) OvertimeCall();
            if (fall != null) yield break;
            if (nearFall != null) yield return NearFallSequence(nearFall, kickout);
        }

        /// <summary>Collar-and-elbow style holds (the Grapple itself and chain holds drawn with it): no strike FX.</summary>
        static bool IsTieUp(string moveName) => moveName != null && MoveCatalog.FallbackSequence(moveName) == MoveCatalog.Grapple.Name;

        float Juice() => Mathf.Lerp(Balance.CrowdJuiceMin, Balance.CrowdJuiceMax, (float)(_sim?.CurrentCrowd ?? 50) / 100f);

        void StartExchange(MatchEvent main, MatchEvent counter, string sequence = null)
        {
            var atk = View(main.Actor); var def = View(main.Target);
            if (atk == null || def == null || (!atk.InRing && !_pixel)) return;
            var seq = SeqSustain(main, Db.Moves.Move(sequence ?? SequenceFor(main))); // a hold that goes on into the next link stays on
            var move = MoveCatalog.ByName(main.MoveName);
            bool finisher = main.MoveName == MoveCatalog.FinisherMoveId;
            if (_pixel && main.Hit && move != null && move.Kind == MoveKind.RestHold) seq = HoldOn(seq);
            string sellName = seq.Sell;
            int hitStop = finisher ? Balance.HitStopFramesFinisher : (move != null && move.Value >= Balance.HeavyHitValue) ? Balance.HitStopFramesHeavy
                        : move != null && move.Value <= 2 ? Balance.HitStopFramesLight : Balance.HitStopFrames;
            Begin(atk, def);
            bool weapon = move == MoveCatalog.ChairShot || move == MoveCatalog.TableSlam;
            string banner = finisher ? FinishName(atk) : weapon && main.Hit ? move.Name.ToUpperInvariant() : main.Hit && _signatureAnim != null && main.Actor == _signatureActor ? _signatureName : null;
            bool aerial = (move != null && move.Kind == MoveKind.Aerial) || ExtraMoves.IsDive(seq.Name);
            _shownMoves.Note(main.Actor, sequence ?? SequenceFor(main));
            CaptionMove(atk, def, seq.Name, MoveCaptions.Sub(main.Hit, aerial: aerial), move != null && move.Value >= Balance.HeavyHitValue, banner);
            if (move == MoveCatalog.TableSlam && _tableBreaking) sellName = ExtraMoves.SellWrecked; // he lies in the wreck
            var sell = main.Hit ? Db.Moves.Sell(sellName) : null;
            if (ExtraMoves.TargetDown(seq.Name)) sell = GroundSell.ForDowned(sell); // he is already on the mat: no pop up to his feet
            if (_pixel) seq = WindUp(seq, move, main);
            if (_pixel) sell = SellOut(sell, seq, main, hitStop);
            var ex = _stage.PlayExchange(atk.Core, def.Core, seq, sell, main.Hit, hitStop);
            var info = new ImpactInfo { Atk = atk, Def = def, Move = move, Finisher = finisher, Tick = _sim.CurrentTick, Counter = main.Hit ? null : counter, Answer = main.Hit ? null : SeqAnswerFor(main), SellName = sellName, Landed = main.Hit };
            ex.Tag = info;
            bool lockup = (move != null && move.Kind == MoveKind.RestHold) || IsTieUp(main.MoveName);
            if (_pixel && (main.Hit || lockup) && Animation.Pixel.PixelGrapplePairs.IsGrappleMove(seq)) LockGrapple(info);
        }

        void Begin(WrestlerView atk, WrestlerView def)
        {
            atk.Anim.Rebase(); def.Anim.Rebase();
            atk.Anim.Facing = def.Anim.HomeX >= atk.Anim.HomeX ? 1 : -1;
            if (!def.Core.IsPlaying) def.Anim.Facing = -atk.Anim.Facing;
            atk.Anim.SetSortingBase(SortFor(atk.Anim, 160));
            def.Anim.SetSortingBase(SortFor(def.Anim, 100));
        }

        void HandleImpact(Exchange ex)
        {
            if (!(ex.Tag is ImpactInfo info) || _sim == null) return;
            if (info.Tick == 0 || info.Tick == _sim.CurrentTick) SayAtImpact(); // (a move of the tick before can still land after the next one began)
            WeaponImpact(info);
            int dir = info.Atk.Anim.Facing;
            if (_pixel && info.Spot.HasValue) { OutsideImpact(info, ex.Landed, dir); return; }
            if (_pixel && info.Move != null && (info.Move.Kind == MoveKind.RestHold || IsTieUp(info.Move.Name))) { _audio.Impact(false); return; } // lock-up: hands on, no strike FX
            if (!ex.Landed)
            {
                info.Atk.Anim.Knockback(dir * Balance.WhiffStumble * KnockScale);
                if (info.Answer != null) StartCoroutine(AnswerAfterWhiff(info)); // the named answer to a blocked finisher
                else if (info.Counter != null) StartCoroutine(CounterAfterWhiff(info));
                return;
            }
            bool taunt = info.Move != null && (info.Move.Kind == MoveKind.Taunt || (info.Move.Kind == MoveKind.Chain && info.SellName == SellNames.None));
            if (taunt)
            {
                _arena.Pop(0.6f);
                _audio.Pop(0.6f);
                _cam.PunchZoom(Balance.PunchZoomLight);
                return;
            }
            float juice = Juice();
            bool heavy = info.Finisher || (info.Move != null && info.Move.Value >= Balance.HeavyHitValue);
            if (_pixel) { PixelImpact(info, heavy, juice, dir); return; }
            float shake = info.Finisher ? Balance.ShakeFinisher : heavy ? Balance.ShakeHeavy : (info.Move != null && info.Move.Value >= 3 ? Balance.ShakeMedium : Balance.ShakeLight);
            float zoom = info.Finisher ? Balance.PunchZoomFinisher : heavy ? Balance.PunchZoomHeavy : Balance.PunchZoomLight;
            _cam.Shake(shake * juice);
            _cam.PunchZoom(zoom * juice);
            _hud.Flash((info.Finisher ? Balance.ImpactFlashAlphaFinisher : Balance.ImpactFlashAlpha) * Mathf.Min(1f, juice), Balance.ImpactFlashSeconds + (info.Finisher ? 0.1f : 0f));
            _fx.SpeedLines(info.Def.Anim.ChestPosition, (heavy ? 1.2f : 0.8f) * juice, info.Finisher ? UiKit.Gold : new Color(1f, 0.5f, 0.3f));
            info.Def.Anim.Knockback(dir * KnockbackFor(info.SellName));
            _audio.Impact(heavy);
            if (heavy) _arena.Pop(info.Finisher ? 1f : 0.5f);
        }

        static float KnockbackFor(string sell)
        {
            switch (sell)
            {
                case SellNames.Knockdown: return Balance.KnockbackFinisher;
                case SellNames.Heavy: return Balance.KnockbackHeavy;
                case SellNames.Medium: return Balance.KnockbackMedium;
                case SellNames.Light: return Balance.KnockbackLight;
                default: return ExtraMoves.IsStandingSell(sell) ? Balance.KnockbackLight : 0f;
            }
        }

        /// <summary>The next exchange has begun: a late answer to the last one would cut into it (a "DUCK" over a landing finisher).</summary>
        bool TickIsOver(ImpactInfo info) => info.Tick > 0 && _presenting > info.Tick;
        int _presenting;

        IEnumerator CounterAfterWhiff(ImpactInfo info)
        {
            yield return WaitScaled(0.12f);
            float guard = 0f;
            while (_lock != null && guard < 2f && !_skipRequested) { guard += Time.deltaTime * PlayRate; yield return null; }
            if (_stage == null || _skipRequested || TickIsOver(info)) yield break;
            bool reversal = info.Counter.Type == MatchEventType.Reversal;
            var counterMove = reversal ? MoveCatalog.Clothesline : MoveCatalog.Punch;
            var seq = Db.Moves.Move(counterMove.Name);
            Begin(info.Def, info.Atk);
            CaptionMove(info.Def, info.Atk, seq.Name, MoveCaptions.Sub(true, reversal: reversal, counter: !reversal), reversal);
            var ex = _stage.PlayExchange(info.Def.Core, info.Atk.Core, seq, Db.Moves.Sell(seq.Sell), true, reversal ? Balance.HitStopFrames : Balance.HitStopFramesLight);
            ex.Tag = new ImpactInfo { Atk = info.Def, Def = info.Atk, Move = counterMove, SellName = seq.Sell, Tick = info.Tick }; // belongs to the whiffed move's tick, so it cannot release the next tick's lines
        }

        // ================================================================== big moments

        IEnumerator CoverSequence(WrestlerView atk, WrestlerView def)
        {
            _scripted = true;
            ReleaseLazy(atk); ReleaseLazy(def);
            // A dive's flight path (top rope, springboard, running start) or a grapple lock may still own the bodies:
            // let them land first. This was the freeze after a dive and a cover: the walk below read WalkTarget.Value
            // while ApplyPath cleared WalkTarget every frame of the still-running flight path, and the exception
            // killed the match coroutine (now also caught by Guarded, which would drop the count).
            if (atk.Path != null || def.Path != null) yield return WaitPaths(atk, def);
            float g = 0f;
            while (_lock != null && g < 1f && !_skipRequested) { g += Time.deltaTime * PlayRate; yield return null; }
            if (_lock != null) ReleaseGrapple();
            yield return WaitScaled(0.35f);
            def.Core.BlendTo(PoseNames.Down, 8, EaseType.EaseIn);
            if (_pixel) _ref?.BeginCount(Sx(def.Anim), Sy(def.Anim), def.Anim.Facing);
            atk.Anim.Rebase();
            int side = atk.Anim.HomeX <= def.Anim.HomeX ? -1 : 1;
            float target = Mathf.Clamp(def.Anim.HomeX + side * (_pixel ? Balance.PixelCoverOffset : 1.1f), atk.Anim.MinX, atk.Anim.MaxX);
            atk.Anim.WalkTarget = target;
            atk.Core.BlendTo(PoseNames.Idle, 6);
            float t = 0;
            while (Mathf.Abs(atk.Anim.HomeX - target) > 0.05f && t < 0.8f && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
            atk.Anim.WalkTarget = null;
            atk.Anim.Facing = -side;
            atk.Anim.Rebase();
            atk.Core.Play(Db.Moves.Move("Cover"));
        }

        IEnumerator NearFallSequence(MatchEvent nf, MatchEvent kickout)
        {
            var atk = View(nf.Actor); var def = View(nf.Target);
            if (atk == null || def == null) yield break;
            if (kickout != null && kickout.Detail == "ropes") { yield return SubmissionScene(atk, def, false); yield break; } // a submission finisher: struggle, then the rope break
            if (_pixel && SurpriseOf(MatchSimulator.SurpriseLimb) is MatchEvent limb) yield return LimbGivesOut(limb);
            yield return CoverSequence(atk, def);
            _audio.Gasp();
            SayFor(MatchEventType.NearFall);
            SetShot(FightShot.Close);
            if (!_highlightMode) Music.DropOut(); // hold its breath for the count
            _arena.Pop(0.5f);
            float step = CountStep;
            _arena.HandsUp(step * 4f + 1f); // hands up through the count
            var end = PinCount.ForNearFall(nf.Detail);
            yield return RefereeCount(end); // the referee's slaps, the banner on each one (bounded)
            bool finisherKickout = nf.Value >= 1;
            string sub = finisherKickout ? "OUT OF THE FINISHER!" : end == PinCountEnd.KickoutAtTwoNine ? "AT 2.9!" : def.W.Name;
            SayFor(MatchEventType.Kickout);
            SetShot(FightShot.Medium);
            if (_pixel && SurpriseOf(MatchSimulator.SurpriseAtOne) != null) { yield return DefiantKickout(atk, def); yield break; }
            _hud.Banner("KICKOUT!", sub, new Color(1f, 0.45f, 0.3f), Real(1.1f));
            Music.SlamBack(); // and land on the kick-out
            _cam.Shake(Balance.ShakeMedium * Juice());
            _arena.SettleCrowd();
            _arena.Pop(1f);
            _audio.Pop(1f);
            // The closer it was, the longer both of them stay down with it (and for whatever else the tick has left).
            int least = _highlightMode ? Balance.KickoutDownOne : finisherKickout ? Balance.KickoutDownFinisher : end == PinCountEnd.KickoutAtTwoNine ? Balance.KickoutDownClose : end == PinCountEnd.KickoutAtOne ? Balance.KickoutDownOne : Balance.KickoutDownTwo;
            int down = Mathf.Clamp(FramesLeft() - Balance.SellLeadFrames, least, least * 2);
            atk.Anim.Rebase(); def.Anim.Rebase();
            atk.Core.Play(GroundSell.Disbelief(down));
            atk.Anim.Knockback(-atk.Anim.Facing * Balance.KnockbackMedium * KnockScale);
            def.Core.Play(GroundSell.KickedOut(down));
            if (_ref != null && _ref.Mode == RefMode.Count) _ref.SignalKickout();
            _scripted = false;
            yield return WaitScaled(Balance.KickoutHoldSeconds + down / (float)Balance.AnimFramesPerSecond);
        }

        IEnumerator PinSequence(MatchEvent end, bool afterNearFall)
        {
            var winner = View(end.Actor); var loser = View(end.Target);
            if (winner == null || loser == null) yield break;
            bool submission = end.Type == MatchEventType.Submission;
            if (submission)
            {
                if (_pinSave != null) yield return PinSaveCutOffRun(_pinSave);
                yield return SubmissionScene(winner, loser, true); // MatchDirector.Submission: the hold, the struggle, the tap
            }
            else
            {
                yield return CoverSequence(winner, loser);
                _audio.Gasp();
                if (_pinSave != null) yield return PinSaveCutOffRun(_pinSave);
                SetShot(FightShot.Close);
                if (!_highlightMode) Music.DropOut(); // silence through the three; Finish() then plays the sting or lets it go
                yield return RefereeCount(PinCountEnd.Three);
            }
            SayRest();
            _ref?.CallForBell();
            _audio.RingBell();
            _arena.Pop(1f);
            _audio.Pop(1f);
            _cam.Shake(Balance.ShakeMedium);
            EndBigNight();
            SetShot(FightShot.Medium);
            _hud.Banner("WINNER!", TeamName(winner.Team), UiKit.Gold, Real(Balance.PinHoldSeconds));
            winner.Anim.Rebase();
            winner.Core.Play(Db.Moves.Move("Celebrate"));
            for (int i = 0; i < 4; i++)
                if (_views[i] != null && _views[i] != winner && _views[i].Team == winner.Team) _views[i].Core.Play(Db.Moves.Move("Celebrate"));
            loser.Core.SetPose(PoseNames.Down);
            _scripted = true;
            // The referee waves for the bell, then walks over and raises the winner's hand.
            float bell = Mathf.Min(Balance.PinHoldSeconds * 0.35f, 0.9f);
            yield return WaitScaled(bell);
            if (_ref != null) _ref.RaiseHand(Sx(winner.Anim), Sy(winner.Anim));
            yield return WaitScaled((Balance.PinHoldSeconds - bell) * 0.6f);
            SetShot(FightShot.Wide); // and out again: the whole house on its feet
            yield return WaitScaled((Balance.PinHoldSeconds - bell) * 0.4f);
            _scripted = false;
        }

        IEnumerator TagSequence(MatchEvent tag, bool hot)
        {
            var old = View(tag.Actor); var incoming = View(tag.Target);
            if (old == null || incoming == null) yield break;
            if (_pixel) { yield return PixelTagSequence(tag, old, incoming, hot); yield break; }
            int team = old.Team;
            int side = team == 0 ? -1 : 1;
            _scripted = true;
            old.Anim.Rebase();
            float corner = side * (RingHalf - 0.2f);
            old.Anim.WalkTarget = corner;
            old.Core.BlendTo(PoseNames.Idle, 4);
            float t = 0;
            while (Mathf.Abs(old.Anim.HomeX - corner) > 0.05f && t < 1.0f && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
            old.Anim.Facing = side; // face the corner for the hand slap
            old.Core.Play(Db.Moves.Move("Tag"));
            incoming.Core.Play(Db.Moves.Move("Tag"));
            yield return WaitScaled(0.25f);

            _legal[team] = tag.Target;
            PutOnApron(old);
            PutInRing(incoming, side * (RingHalf - 0.4f));
            incoming.Anim.Facing = -side;
            old.Core.SetPose(PoseNames.Idle);
            if (hot)
            {
                _hud.Banner("HOT TAG!", incoming.W.Name, new Color(1f, 0.45f, 0.2f), Real(1.1f));
                _cam.Shake(Balance.ShakeMedium * Juice());
                _cam.PunchZoom(Balance.PunchZoomHeavy * Juice());
                _arena.Pop(1f);
                _audio.Pop(1f);
                incoming.Core.Play(Db.Moves.Move("Taunt"));
            }
            _scripted = false;
            yield return WaitScaled(hot ? Balance.HotTagHoldSeconds : Balance.TagHoldSeconds);
        }

        // ================================================================== highlights reel

        /// <summary>Re-run the sim deterministically and show only the highlight moments (~30 s), then the stars.</summary>
        public void PlayHighlights(MatchConfig cfg, List<int> eventIndices, QualityReport report, List<RecordedIntervention> interventions, Action onDone,
            WrestlerLook[] looks = null)
        {
            ResultsPanel.Hide();
            var opts = new MatchPresentationOptions { ShowResultsPanel = false, Speed = Balance.HighlightPlaybackSpeed, Entrances = false };
            if (_opts != null && _cfg == cfg) { opts.CommentarySlots = _opts.CommentarySlots; opts.Looks = _opts.Looks; opts.ArenaName = _opts.ArenaName; opts.PixelArt = _opts.PixelArt; opts.StoryCorner = _opts.StoryCorner; opts.MatchTitle = _opts.MatchTitle; opts.IsTitle = _opts.IsTitle; }
            if (looks != null) opts.Looks = looks;
            BuildStage(cfg, opts);
            if (interventions != null) foreach (var iv in interventions) _sim.ScheduleIntervention(iv.Tick, iv.Team, iv.Kind, iv.Arg);
            _highlightMode = true;
            _hud.SetMode("HIGHLIGHTS");
            _hud.ShowControls(false);
            _hud.SetSkipLabel("Skip highlights");
            SetSpeed(Balance.HighlightPlaybackSpeed);
            _running = true;
            StartCoroutine(ReelLoop(cfg, eventIndices, report, interventions, onDone));
        }

        static List<int> HighlightTicks(MatchConfig cfg, List<int> indices, List<RecordedIntervention> interventions)
        {
            var probe = new MatchSimulator(cfg);
            if (interventions != null) foreach (var iv in interventions) probe.ScheduleIntervention(iv.Tick, iv.Team, iv.Kind, iv.Arg);
            var r = probe.RunToEnd();
            var ticks = new SortedSet<int>();
            if (indices != null) foreach (int i in indices) if (i >= 0 && i < r.Events.Count) ticks.Add(r.Events[i].Tick);
            if (ticks.Count == 0)
            {
                // Selector unavailable: finishers, near-falls, hot tags, then the finish.
                foreach (var e in r.Events)
                    if (e.Type == MatchEventType.Finisher || e.Type == MatchEventType.NearFall || e.Type == MatchEventType.HotTag) ticks.Add(e.Tick);
                while (ticks.Count > 7) ticks.Remove(ticks.Min);
                ticks.Add(r.Ticks);
            }
            return new List<int>(ticks);
        }

        IEnumerator ReelLoop(MatchConfig cfg, List<int> indices, QualityReport report, List<RecordedIntervention> interventions, Action onDone)
        {
            var ticks = HighlightTicks(cfg, indices, interventions);
            float perMoment = Mathf.Clamp(Balance.HighlightTargetSeconds / Mathf.Max(1, ticks.Count), 2.5f, 6f);
            _hud.Banner("HIGHLIGHTS", TeamName(0) + "  vs  " + TeamName(1), UiKit.Gold, Balance.HighlightCardSeconds * 1.5f);
            yield return WaitScaled(Balance.HighlightCardSeconds * 1.5f);

            for (int k = 0; k < ticks.Count && !_skipRequested; k++)
            {
                int target = ticks[k];
                int start = Mathf.Max(1, target - Balance.HighlightLeadInTicks);
                if (_sim.CurrentTick >= start) continue; // overlapping moments
                while (_sim.CurrentTick < start - 1 && !_sim.IsOver) { _buffer.Clear(); _sim.Step(); }
                _buffer.Clear();
                _legal[0] = _sim.LegalSlot(0); _legal[1] = _sim.LegalSlot(1);
                _stage.ClearHitStop();
                PlaceAll(spread: false);
                SyncFallScore();
                _scripted = false; _ref?.Watch(); _refCount?.Hide(); // a fall earlier in the reel leaves these set
                SyncHardcore();
                _hud.ClearCommentary();
                _hud.Banner("REPLAY " + (k + 1) + "/" + ticks.Count, "", new Color(0.7f, 0.85f, 1f), Balance.HighlightCardSeconds);
                yield return WaitScaled(Balance.HighlightCardSeconds);

                float spent = 0f;
                while (_sim.CurrentTick < target && !_sim.IsOver && !_skipRequested)
                {
                    _buffer.Clear();
                    _sim.Step();
                    float before = Time.time;
                    yield return Guarded(PresentTick(new List<MatchEvent>(_buffer)));
                    float rest = _sim.CurrentTick < target ? (float)Balance.SecondsPerTick * 0.6f : Mathf.Max(0.8f, perMoment - spent - Balance.HighlightCardSeconds);
                    yield return WaitScaled(rest);
                    spent += (Time.time - before) * PlayRate;
                }
            }

            _skipRequested = false;
            _hud.HideBanner();
            _hud.EndPlay();
            var stars = report != null ? report.DisplayStars : 0;
            var overlay = ResultsPanel.StarsCard(stars, "MATCH QUALITY");
            yield return new WaitForSeconds(Balance.HighlightOutroSeconds);
            overlay.RemoveFromHierarchy();
            _running = false;
            _highlightMode = false;
            onDone?.Invoke();
        }
    }
}
