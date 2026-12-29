using System;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Career;
using Ringside.Data;
using Ringside.Presentation;
using Ringside.Sim;
using Ringside.Walk;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// The walkable rooms, where the player lives between weeks: the wrestler walks side on through gym, locker room
    /// and office and spends the week at the things and people there; on show night the walk is down the corridor and through the curtain into the match.
    /// The screen reads keyboard, mouse and pad itself; everything that changes the career goes through GameRoot.
    /// </summary>
    public sealed partial class WalkScreen : UiScreen
    {
        /// <summary>After a box closes or a room changes, a press means nothing this long: one press never does two things.</summary>
        const float Guard = 0.2f;
        const float BedEvery = 0.25f;
        /// <summary>Standing still this long on show night brings up the arrow to the curtain.</summary>
        const float ArrowAfter = 4f;
        /// <summary>The rooms of quick travel, as they lie side by side.</summary>
        static readonly WalkPlace[] Rooms = { WalkPlace.Gym, WalkPlace.LockerRoom, WalkPlace.Office };
        static readonly string[] RoomKeys = { "1 Gym", "2 Locker room", "3 Office" };

        readonly WalkState _state = new WalkState();
        readonly WalkRenderer _renderer = new WalkRenderer();
        readonly PendingMatch _night;
        readonly Action _onCurtain, _onPoster;
        readonly WalkPlace _startPlace;
        readonly int? _startX;

        PixelLook _look, _walkLook;
        WalkAct _act;
        CareerAction _actAction;
        WalkSpot _clickSpot;
        float _time, _last, _guardUntil, _actStarted, _bedAt, _bedLevel = -1f, _stillSince;
        int _frame = -1;
        bool _entered, _gone, _moveFailed, _drawFailed;

        public WalkScreen(WalkPlace place = WalkPlace.LockerRoom, int? x = null)
        {
            _startPlace = place;
            _startX = x;
        }

        WalkScreen(PendingMatch pm, Action onCurtain, Action onPoster) : this(WalkPlace.Corridor)
        {
            _night = pm;
            _onCurtain = onCurtain;
            _onPoster = onPoster;
        }

        /// <summary>The corridor on show night. <paramref name="onCurtain"/> runs once, when the wrestler goes out;
        /// <paramref name="onPoster"/> when the fight poster is read (the walk is over then too).</summary>
        public static WalkScreen ShowNight(PendingMatch pm, Action onCurtain, Action onPoster) => new WalkScreen(pm, onCurtain, onPoster);

        public bool IsShowNight => _night != null;
        public WalkPlace Place => _entered ? _state.Room.Place : _startPlace;
        public int X => _entered ? Mathf.RoundToInt(_state.X) : _startX ?? WalkRooms.Get(_startPlace).EntryX;

        /// <summary>The spots of the room the wrestler is in, people included.</summary>
        public IReadOnlyList<WalkSpot> Spots => _state.Spots;

        CareerManager C => App.Career;

        /// <summary>Nothing slides or staggers in: the room is simply there.</summary>
        public override void OnShown() { }

        /// <summary>Esc: the game menu. It won't open while a week runs (show night), and Esc then does nothing.</summary>
        public override bool OnBack()
        {
            if (_act == null && !_gone) App.ShowGameMenu();
            return true;
        }

        /// <summary>The week has run: new faces and numbers around a wrestler who stays put, and what changed over their head.</summary>
        public void AfterWeek()
        {
            if (!_entered || IsShowNight || Root == null) return;
            StopAct();
            _look = PlayerLook();
            Dress();
            SetPeople();
            RoomMusic();
            RefreshHud();
            FloatDeltas();
            ShowNews();
        }

        // ------------------------------------------------------------------ rooms and people

        PixelLook PlayerLook()
        {
            var p = C.Player;
            return PixelSprites.LookFrom(WrestlerLook.Of(p), p.Archetype, p.Name);
        }

        /// <summary>The gold robe is for show nights, and for the moment it is bought.</summary>
        void Dress(bool robe = false) => _walkLook = robe || IsShowNight && C.Owns(Purchase.Entrance) ? _look.InRobe() : _look;

        void SetPeople()
        {
            _state.SetPeople(People(_state.Room.Place));
            MarkThings();
        }

        void MarkThings() => _state.Mark(WalkSpotKind.Locker, !IsShowNight && App.StoryNews);

        List<WalkPerson> People(WalkPlace place)
        {
            var people = IsShowNight ? WalkTalks.ShowNightPeople(C, _night) : WalkTalks.People(C, place);
            foreach (var w in people)
            {
                if (w.Look != null) continue;
                var look = WrestlerLook.FromName(w.Name, w.Archetype);
                // Nobody on the staff works in a wrestling mask.
                if (look.Head == HeadVariant.Mask && C.Save.World.Npc(w.Id) == null) look.Head = HeadVariant.ShortHair;
                var was = C.Save.HallOfFame.Find(h => h.HasLook && h.NpcId == w.Id); // somebody the player knows by sight
                if (was != null) look = WrestlerLook.FromChoice(was.Look, was.LookVariant);
                w.Look = PixelSprites.LookFrom(look, w.Archetype, w.Name);
            }
            return people;
        }

        void Enter(WalkPlace place, int? x)
        {
            var room = WalkRooms.Get(place);
            _state.Enter(room, People(place), x, (x ?? room.EntryX) < room.Width / 2);
            Dress();
            MarkThings();
            _clickSpot = null;
            _guardUntil = Time.realtimeSinceStartup + Guard;
            RoomMusic();
        }

        void RoomMusic()
        {
            Music.HubTier = C.Player.Tier;
            if (_state.Room.Place == WalkPlace.Gym) Music.PlayTraining(); else Music.PlayHub();
        }

        /// <summary>Into another room: the swap happens under the black of the dip.</summary>
        void Go(WalkPlace place, int? x)
        {
            Curtain.Dip(App.transform);
            UiSound.Play(UiSfx.Whoosh, 0.35f);
            Enter(place, x);
            App.TipsQuiet = false; // the player has moved on from the story
            RefreshHud();
        }

        // ------------------------------------------------------------------ keys and HUD buttons

        /// <summary>Nothing is open, no week is running and the wrestler is free.</summary>
        bool Free => !_gone && _act == null && !IsShowNight && !Blocked;

        void Travel(WalkPlace place)
        {
            if (Free && place != Place) Go(place, null);
        }

        /// <summary>One room to the left or right.</summary>
        void StepRoom(int by)
        {
            int at = Array.IndexOf(Rooms, Place) + by;
            if (at >= 0 && at < Rooms.Length) Travel(Rooms[at]);
        }

        void QuickWeek()
        {
            if (!Free || WarnFirst()) return;
            _clickSpot = null;
            App.DoQuickWeek();
        }

        /// <summary>A warning held back after a scene of the story is given before anything here can use the week.</summary>
        bool WarnFirst()
        {
            if (!App.TipsQuiet) return false;
            App.TipsQuiet = false;
            RefreshHud();
            if (string.IsNullOrEmpty(WalkTalks.Warning(C))) return false;
            UiSound.Play(UiSfx.Whoosh, 0.35f);
            return true;
        }

        void FaceFall()
        {
            if (Free && C.PendingFall != null) App.OpenFall(C.PendingFall);
        }

        // ------------------------------------------------------------------ the frame

        void Tick()
        {
            // A screen on its way out (or a career just closed) is left as it was.
            if (Time.frameCount == _frame || App.Career == null || App.Router.Current != this || !App.Router.Visible) return;
            _frame = Time.frameCount;
            float now = Time.realtimeSinceStartup;
            float dt = Mathf.Clamp(now - _last, 0f, 0.05f);
            _last = now;
            _time += dt;
            // A failure in a part being tried out must not freeze the screen: say so once and keep going.
            try { Move(now, dt); }
            catch (Exception e) { if (!_moveFailed) { _moveFailed = true; Debug.LogException(e); } }
            try { Lift(dt); Draw(); PlacePrompt(dt); PlaceArrow(now); }
            catch (Exception e) { if (!_drawFailed) { _drawFailed = true; Debug.LogException(e); } }
        }

        /// <summary>Something else has the player's attention: a card, a transition, the week running or a Fall.</summary>
        bool Blocked => App.Router.HasModal || Motion.InputLocked || (App.Busy && !IsShowNight) || FallEventScreen.Open != null;

        void Move(float now, float dt)
        {
            if (_gone) return;
            if (IsShowNight) Crowd(now);
            if (Blocked)
            {
                _guardUntil = now + Guard;
                _clickSpot = null;
                _state.Step(dt, 0f, false);
                return;
            }
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool ready = now >= _guardUntil;
            bool press = ready && ((kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) ||
                                   (pad != null && pad.buttonSouth.wasPressedThisFrame));
            if (_act != null)
            {
                _state.Step(dt, 0f, false);
                if (_act.Done(_time) || (press && now >= _actStarted + Guard)) FinishAct();
                return;
            }
            if (ready && pad != null && pad.startButton.wasPressedThisFrame) { App.ShowGameMenu(); return; }
            if (ready && IsShowNight && ((kb != null && kb.tabKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame)))
            {
                GoOut();
                return;
            }
            if (ready && !IsShowNight)
            {
                var was = Place;
                if (kb != null)
                {
                    if (kb.qKey.wasPressedThisFrame) { QuickWeek(); return; }
                    if (kb.digit1Key.wasPressedThisFrame) Travel(Rooms[0]);
                    else if (kb.digit2Key.wasPressedThisFrame) Travel(Rooms[1]);
                    else if (kb.digit3Key.wasPressedThisFrame) Travel(Rooms[2]);
                }
                if (pad != null)
                {
                    if (pad.buttonWest.wasPressedThisFrame) { QuickWeek(); return; }
                    if (pad.leftShoulder.wasPressedThisFrame) StepRoom(-1);
                    else if (pad.rightShoulder.wasPressedThisFrame) StepRoom(1);
                }
                if (Place != was) return;
            }

            float dir = 0f;
            bool run = false;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += 1f;
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }
            if (pad != null)
            {
                float x = pad.leftStick.ReadValue().x;
                if (Mathf.Abs(x) < 0.3f) x = pad.dpad.ReadValue().x;
                if (Mathf.Abs(x) >= 0.3f) dir = Mathf.Clamp(x, -1f, 1f);
                run |= pad.leftTrigger.ReadValue() > 0.4f || pad.rightTrigger.ReadValue() > 0.4f;
            }
            if (dir != 0f) _clickSpot = null;
            _state.Step(dt, dir, run);

            // Simply walking into the curtain goes out too.
            if (IsShowNight && dir > 0f && _state.X >= CurtainX) { GoOut(); return; }
            if (press && _state.Near != null) Use(_state.Near);
            else if (_clickSpot != null && _state.Arrived)
            {
                var spot = _clickSpot;
                _clickSpot = null;
                if (Mathf.Abs(_state.X - spot.X) <= spot.Reach) Use(spot);
            }
        }

        /// <summary>A click on the picture: walk there, and use what was clicked on arrival.</summary>
        void Click(int roomX)
        {
            if (_gone || _act != null || Blocked) return;
            var spot = _state.SpotAt(roomX);
            if (spot != null) { GoTo(spot); return; }
            _clickSpot = null;
            _state.WalkTo(roomX);
        }

        /// <summary>Walk to a spot and use it on arrival.</summary>
        public void GoTo(WalkSpot spot)
        {
            if (spot == null || _gone || _act != null || Blocked) return;
            _clickSpot = spot;
            _state.WalkTo(spot.X);
        }

        // ------------------------------------------------------------------ what the button does

        void Use(WalkSpot spot)
        {
            _clickSpot = null;
            _guardUntil = Time.realtimeSinceStartup + Guard;
            switch (spot.Kind)
            {
                case WalkSpotKind.Door: Go(spot.To, spot.ToX); return;
                case WalkSpotKind.Bench: case WalkSpotKind.Calendar: if (!IsShowNight && WarnFirst()) return; break;
                case WalkSpotKind.Curtain: if (IsShowNight) GoOut(); return;
                case WalkSpotKind.Poster: if (IsShowNight) ReadPoster(); return;
                case WalkSpotKind.Locker: App.ShowPage(WalkPage.You); return;
                case WalkSpotKind.Trophies: App.ShowPage(WalkPage.History); return;
            }
            if (spot.PersonId.Length > 0)
            {
                // From the far side, or half in front of them: first walk to where you'd stand to talk.
                if (Mathf.Abs(_state.X - spot.X) > 6f) { _state.WalkTo(spot.X); _clickSpot = spot; return; }
                _state.Face(spot);
            }
            var talk = IsShowNight ? WalkTalks.ShowNight(C, _night, spot.PersonId) : WalkTalks.For(C, spot);
            if (talk == null) return;
            WalkTalkBox.Open(App, talk, Head(talk, spot), (box, choice) => Choose(box, spot, choice));
        }

        /// <summary>The face in the speech box, when it is about a wrestler (staff and things have none).</summary>
        VisualElement Head(WalkTalk talk, WalkSpot spot)
        {
            var p = C.Player;
            string speaker = talk.Speaker.Length > 0 ? talk.Speaker : C.Save.World.Npc(spot.PersonId)?.Name;
            if (speaker == p.Name) return WrestlerPortrait.Head(WrestlerLook.Of(p), p.Archetype, p.Name, WalkTalkBox.HeadSize);
            var n = C.Save.World.Roster.Find(w => w.Name == speaker);
            return n == null ? null : WrestlerPortrait.Head(WrestlerLook.FromName(n.Name, n.Archetype), n.Archetype, n.Name, WalkTalkBox.HeadSize);
        }

        void Choose(WalkTalkBox box, WalkSpot spot, WalkChoice choice)
        {
            if (choice.Do == WalkDo.More && choice.Next != null)
            {
                box.Say(choice.Next, Head(choice.Next, spot));
                return;
            }
            if (choice.Do == WalkDo.HirePhysio || choice.Do == WalkDo.HireCoach || choice.Do == WalkDo.Buy || choice.Do == WalkDo.BuySchool) { Pay(box, spot, choice); return; }
            box.Close();
            switch (choice.Do)
            {
                case WalkDo.GoSee: _state.WalkTo(choice.X); break;
                case WalkDo.Act: Act(spot, choice.Action); break;
                case WalkDo.OpenPage: App.ShowPage(choice.Page); break;
                case WalkDo.QuickWeek: App.DoQuickWeek(); break;
                case WalkDo.SkipTime: App.DoSkip(choice.Weeks); break;
                case WalkDo.WatchTape: WatchTape(); break;
            }
        }

        void WatchTape()
        {
            var matches = C.Save.MatchHistory;
            // The match leaves its own music behind.
            if (matches.Count > 0) App.WatchHighlights(matches[matches.Count - 1], RoomMusic);
        }

        /// <summary>Money changes hands: it is seen to go, the thing stands in the room at once, and whoever sold it says so.</summary>
        void Pay(WalkTalkBox box, WalkSpot spot, WalkChoice choice)
        {
            int had = C.Player.Money;
            bool school = choice.Do == WalkDo.BuySchool, big = choice.Do == WalkDo.Buy || school;
            bool paid = choice.Do == WalkDo.HirePhysio ? C.HirePhysio() : choice.Do == WalkDo.HireCoach ? C.HireCoach() : school ? C.BuySchool() : C.Buy(choice.Buys);
            if (!paid) { box.Close(); return; }
            UiSound.Play(UiSfx.Coin, 0.7f);
            App.Autosave();
            _renderer.Own = WalkTalks.Keepsakes(C);
            if (choice.Do == WalkDo.Buy && choice.Buys == Purchase.Entrance) Dress(true); // tried on, there and then
            SetPeople();
            RefreshHud();
            if (big) { UiSound.Play(UiSfx.Fanfare, 0.6f); Flash(); }
            if (_picture?.panel != null)
            {
                // Behind the shoulder: the picture is lifted while people talk, so over the head is off the screen.
                var at = ToPanel(_state.X + (_state.FacingRight ? -80f : 80f), WalkRooms.FeetY - 110);
                at.x = Mathf.Clamp(at.x, 140f, Mathf.Max(140f, _picture.layout.width - 140f));
                at.y = Mathf.Max(at.y, 120f);
                Motion.Floater(App.Router.FxLayer, _picture.LocalToWorld(at), "-" + UiFormat.Money(had - C.Player.Money), UiKit.Yellow, big ? 34 : 24);
            }
            var said = WalkTalks.Paid(C, choice, box.Speaker);
            box.Say(said, Head(said, spot));
        }

        void Act(WalkSpot spot, CareerAction a)
        {
            if (a == null) return;
            if (a.Type == CareerActionType.StartFinalRun)
            {
                // The hub asks first; so does the walk.
                App.Router.Confirm("Start the farewell run?", a.Description, "Start it", () => App.DoAction(a));
                return;
            }
            bool acted = spot.Kind == WalkSpotKind.Bench
                ? a.Type == CareerActionType.Rest || a.Type == CareerActionType.Rehab
                : (a.Type == CareerActionType.Train || a.Type == CareerActionType.Presence) &&
                  (spot.Kind == WalkSpotKind.Weights || spot.Kind == WalkSpotKind.Ropes || spot.Kind == WalkSpotKind.Sparring);
            // With a Fall waiting the week goes to the Fall, so there is nothing to act out.
            if (!acted || Motion.Reduced || C.PendingFall != null) { App.DoAction(a); return; }
            _actAction = a;
            _actStarted = Time.realtimeSinceStartup;
            _act = WalkAct.Begin(spot.Kind, _time);
            _state.Act = true;
            UiSound.Play(spot.Kind == WalkSpotKind.Bench ? UiSfx.Close : UiSfx.Train, 0.6f);
        }

        void StopAct()
        {
            _act = null;
            _actAction = null;
            _state.Act = false;
        }

        void FinishAct()
        {
            var a = _actAction;
            StopAct();
            _guardUntil = Time.realtimeSinceStartup + Guard;
            App.DoAction(a);
        }

        // ------------------------------------------------------------------ show night

        static int CurtainX
        {
            get
            {
                foreach (var s in WalkRooms.Corridor.Spots)
                    if (s.Kind == WalkSpotKind.Curtain) return s.X;
                return WalkRooms.Corridor.MaxX;
            }
        }

        /// <summary>The house gets louder the nearer the curtain is.</summary>
        void Crowd(float now)
        {
            if (now < _bedAt) return;
            _bedAt = now + BedEvery;
            float level = Mathf.Lerp(0.12f, 0.75f, Mathf.InverseLerp(_state.Room.MinX, CurtainX, _state.X));
            if (Mathf.Abs(level - _bedLevel) < 0.02f) return;
            _bedLevel = level;
            Music.PlayCrowdBed(level, 0.4f);
        }

        void StopCrowd()
        {
            if (_bedLevel < 0f) return;
            _bedLevel = -1f;
            Music.StopCrowdBed();
        }

        /// <summary>The walk is over: no more input, no prompt, no crowd from here.</summary>
        void EndWalk()
        {
            _gone = true;
            _clickSpot = null;
            StopCrowd();
            HidePrompt();
        }

        void ReadPoster()
        {
            EndWalk();
            _onPoster?.Invoke();
        }

        /// <summary>One last question at the curtain (how to fight), then out. Closing the box stays backstage.</summary>
        void GoOut()
        {
            if (_gone || Blocked) return;
            var talk = WalkTalks.Plans(_night);
            if (talk == null) { Leave(); return; }
            WalkTalkBox.Open(App, talk, null, (box, choice) =>
            {
                int i = talk.Choices.IndexOf(choice);
                if (i >= 0) _night.Config.PlanA = GamePlans.All[i];
                box.Close();
                Leave();
            });
        }

        void Leave()
        {
            if (_gone) return;
            EndWalk();
            UiSound.Play(UiSfx.Whoosh, 0.6f);
            FadeOut(() => _onCurtain?.Invoke());
        }
    }
}
