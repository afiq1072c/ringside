using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Career;
using Ringside.Data;
using Ringside.Walk;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>The walk screen's picture and what lies over it: who and when, goal and warnings, buttons, tips, prompt.
    /// The panel is 768 high at 16:9 and heads reach about 220 of that: the top plates stay above, the rest below the feet.</summary>
    public sealed partial class WalkScreen
    {
        /// <summary>Rows above the feet where the prompt and the week's changes sit: just over a wrestler's head.</summary>
        const int OverHead = 188, HighestHead = 78;
        const int NewsMs = 6000, NewsLetters = 120;
        /// <summary>Kinds of career log entry worth telling after a week.</summary>
        static readonly string[] Notable = { "MATCH", "TITLE", "MILESTONE", "TIER_", "FALL", "INJUR", "RECOVERED", "TOURNAMENT", "SHOWDOWN", "GOAL_", "CONTRACT", "RELEASE", "RIVALRY", "FEUD" };

        VisualElement _picture, _image, _prompt, _goalPlate, _warnPlate, _fallPlate, _newsPlate, _tipPlate, _travel, _arrow, _column, _bill, _notes, _corner;
        Label _promptText, _room, _who, _numbers, _wear, _hurt, _goal, _warn, _fall, _news, _tip;
        IVisualElementScheduledItem _newsHide;
        Texture2D _texture;
        PixelCanvas _canvas;
        Color32[] _pixels;
        /// <summary>Where the picture lies in the panel: its corner and the size of one of its pixels.</summary>
        float _left, _top, _scale = 1f, _lift, _promptX = float.NaN;

        protected override void Build(VisualElement root)
        {
            if (C == null) return;
            root.style.backgroundColor = Color.black;
            root.style.overflow = Overflow.Hidden;
            root.AddToClassList(PadNav.OwnPadClass);
            PixelMotionAssets.EnsureLoaded();
            _look = PlayerLook();
            Dress();
            _renderer.Own = WalkTalks.Keepsakes(C);
            if (!_entered)
            {
                Enter(_startPlace, _startX);
                if (IsShowNight && _night.Config?.TeamB != null && _night.Config.TeamB.Count > 0)
                {
                    var them = _night.Config.TeamB[0];
                    _renderer.Poster = WalkScenery.NightPoster(_look, PixelSprites.LookFrom(WrestlerLook.FromName(them.Name, them.Archetype), them.Archetype, them.Name), _night.IsTitleMatch);
                }
                _entered = true;
            }

            _picture = UiKit.Fill(new VisualElement { name = "WalkPicture" });
            _picture.style.backgroundColor = UiKit.Ink; // below the picture while it is lifted
            _image = new VisualElement { pickingMode = PickingMode.Ignore };
            _image.style.position = Position.Absolute;
            _picture.Add(_image);
            _picture.RegisterCallback<GeometryChangedEvent>(_ => Cover());
            _picture.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0) Click(_state.CameraX + Mathf.RoundToInt((e.localPosition.x - _left) / _scale));
            });
            _picture.RegisterCallback<AttachToPanelEvent>(_ => StartPicture());
            _picture.RegisterCallback<DetachFromPanelEvent>(_ => StopPicture());
            root.Add(_picture);

            BuildHud(root);
            BuildPrompt(root);
            RefreshHud();
        }

        // ------------------------------------------------------------------ the picture

        void StartPicture()
        {
            _texture = new Texture2D(WalkRooms.ViewWidth, WalkRooms.Height, TextureFormat.RGBA32, false)
                { name = "Walk", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _image.style.backgroundImage = Background.FromTexture2D(_texture);
            _image.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            _last = Time.realtimeSinceStartup;
            _picture.schedule.Execute(Tick).Every(0); // every frame: a key press lasts one
        }

        void StopPicture()
        {
            StopCrowd();
            if (_texture == null) return;
            UnityEngine.Object.Destroy(_texture);
            _texture = null;
        }

        /// <summary>Scaled to cover the screen. What has to be cut off is mostly taken from the top: the feet stay in.</summary>
        void Cover()
        {
            float w = _picture.layout.width, h = _picture.layout.height;
            if (float.IsNaN(w) || float.IsNaN(h) || w <= 1f || h <= 1f) return;
            _scale = Mathf.Max(w / WalkRooms.ViewWidth, h / WalkRooms.Height);
            float iw = WalkRooms.ViewWidth * _scale, ih = WalkRooms.Height * _scale;
            _left = (w - iw) * 0.5f;
            _top = (h - ih) * 0.75f;
            _image.style.left = _left; _image.style.top = _top - _lift;
            _image.style.width = iw; _image.style.height = ih;
        }

        /// <summary>While people talk the picture moves up, so the box covers the floor and not their legs. Heads stay on
        /// the screen.</summary>
        void Lift(float dt)
        {
            float want = 0f;
            if (App.Router.TopModal is WalkTalkBox box && box.Top > 0f)
                want = Mathf.Clamp(_top + (WalkRooms.FeetY + 8) * _scale - box.Top, 0f, Mathf.Max(0f, _top + HighestHead * _scale - _picture.layout.height * 0.07f));
            if (Mathf.Abs(want - _lift) < 0.5f) { if (_lift == want) return; _lift = want; }
            else _lift = Motion.Reduced ? want : Mathf.Lerp(_lift, want, 1f - Mathf.Exp(-10f * dt));
            _image.style.top = _top - _lift;
        }

        void Draw()
        {
            if (_texture == null) return;
            _canvas = _renderer.Render(_state, _walkLook, _time, C.Player.Tier, _act, _canvas);
            int w = _canvas.Width, h = _canvas.Height;
            if (_pixels == null) _pixels = new Color32[w * h];
            // Rgba and Color32 have the same four bytes: copy whole rows, turned over (texture rows run bottom-up).
            var source = MemoryMarshal.Cast<Rgba, Color32>(new ReadOnlySpan<Rgba>(_canvas.Pixels));
            for (int y = 0; y < h; y++) source.Slice(y * w, w).CopyTo(new Span<Color32>(_pixels, (h - 1 - y) * w, w));
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
            _image.MarkDirtyRepaint();
        }

        /// <summary>A spot of the room in the panel: room column, picture row.</summary>
        Vector2 ToPanel(float roomX, float y) => new Vector2(_left + (roomX - _state.CameraX) * _scale, _top - _lift + y * _scale);

        // ------------------------------------------------------------------ the HUD

        static VisualElement Plate()
        {
            var p = new VisualElement { pickingMode = PickingMode.Ignore };
            p.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.78f);
            UiKit.Radius(p, 8);
            p.style.paddingLeft = p.style.paddingRight = 12;
            p.style.paddingTop = p.style.paddingBottom = 6;
            return p;
        }

        static Label Small(string text, int size = 15, Color? color = null, bool bold = false)
        {
            var l = UiKit.Text(text, size, color ?? UiKit.Paper, bold);
            l.pickingMode = PickingMode.Ignore;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            return l;
        }

        static VisualElement Strip(VisualElement root)
        {
            var s = new VisualElement { pickingMode = PickingMode.Ignore };
            s.style.position = Position.Absolute;
            s.style.left = s.style.right = 0;
            s.style.alignItems = Align.Center;
            root.Add(s);
            return s;
        }

        /// <summary>One wrapping line on a plate of its own under the top left one, hidden until it has something to say.</summary>
        static VisualElement Line(VisualElement column, out Label text, Color color, Color? bg = null)
        {
            var p = Plate();
            p.style.marginTop = 4;
            if (bg.HasValue) p.style.backgroundColor = bg.Value;
            text = Small("", 15, color, true);
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.flexShrink = 1;
            p.Add(text);
            Show(p, false);
            column.Add(p);
            return p;
        }

        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        static void Say(VisualElement plate, Label label, string text)
        {
            label.text = text ?? "";
            Show(plate, !string.IsNullOrEmpty(text));
        }

        static VisualElement Box(VisualElement parent)
        {
            var b = new VisualElement { pickingMode = PickingMode.Ignore };
            parent.Add(b);
            return b;
        }

        /// <summary>A HUD button: the mouse's way (and the test bot's). Space, Enter and E belong to the room.</summary>
        static Button HudButton(VisualElement parent, Func<string> text, Action click, Color bg, bool small = false)
        {
            var b = UiKit.Button(text(), click, bg, null, small ? 14 : 16);
            InputHints.Bind(b, text);
            b.focusable = false;
            b.style.marginBottom = 0;
            if (small)
            {
                b.style.minHeight = 32;
                b.style.paddingTop = b.style.paddingBottom = 3;
                b.style.paddingLeft = b.style.paddingRight = 10;
            }
            parent.Add(b);
            return b;
        }

        void BuildHud(VisualElement root)
        {
            var column = _column = Box(root);
            column.style.position = Position.Absolute; column.style.left = 14; column.style.top = 12;
            column.style.maxWidth = 520; column.style.alignItems = Align.FlexStart;
            var where = Plate();
            _room = Small("", 18, UiKit.Yellow, true);
            _who = Small("", 15, UiKit.Paper, true);
            _numbers = Small("");
            where.Add(_room); where.Add(_who); where.Add(_numbers);
            var body = Box(where);
            body.style.flexDirection = FlexDirection.Row;
            _wear = Small("");
            _hurt = Small("", 15, UiKit.Orange, true);
            _hurt.style.marginLeft = 12;
            body.Add(_wear); body.Add(_hurt);
            column.Add(where);
            _notes = Box(column);
            _notes.style.alignItems = Align.FlexStart;

            var corner = _corner = Box(root);
            corner.style.position = Position.Absolute; corner.style.right = 14; corner.style.top = 12;
            corner.style.flexDirection = FlexDirection.Row;

            var bottom = Strip(root);
            bottom.style.bottom = 8;
            _tipPlate = Plate();
            _tipPlate.style.maxWidth = 620;
            _tip = Small("");
            _tip.style.whiteSpace = WhiteSpace.Normal;
            _tip.style.unityTextAlign = TextAnchor.MiddleCenter;
            _tipPlate.Add(_tip);
            bottom.Add(_tipPlate);

            if (IsShowNight)
            {
                HudButton(corner, () => InputHints.For("Skip to the ring  [Tab]", "Skip to the ring  [Y]"), GoOut, UiKit.Paper).style.marginRight = 0;
                var middle = Strip(root);
                middle.style.top = 12;
                var tonight = Plate();
                string arena = string.IsNullOrEmpty(_night.ArenaName) ? "" : " at " + _night.ArenaName;
                string bill = _night.IsFinalMatch ? "The final match: " : _night.IsTitleMatch ? (_night.PlayerIsChampion ? "Title defense: " : "Title match: ") : _night.IsGrudge ? "Grudge match: " : "Tonight: ";
                tonight.Add(Small(bill + _night.OpponentName + arena, 18, UiKit.Paper, true));
                middle.Add(tonight);
                _bill = tonight;

                // Above the heads at the right edge: the way to go.
                _arrow = UiKit.Headline(">>>", 72);
                _arrow.pickingMode = PickingMode.Ignore;
                _arrow.style.position = Position.Absolute; _arrow.style.right = 40; _arrow.style.top = 110;
                Show(_arrow, false);
                root.Add(_arrow);
                _stillSince = Time.realtimeSinceStartup;
                return;
            }

            _goalPlate = Line(_notes, out _goal, UiKit.Paper);
            _warnPlate = Line(_notes, out _warn, UiKit.Ink, UiKit.Orange);
            _fallPlate = Line(_notes, out _fall, UiKit.Paper, UiKit.Red);
            _fallPlate.style.flexDirection = FlexDirection.Row; _fallPlate.style.alignItems = Align.Center;
            var face = HudButton(_fallPlate, () => "Face it", FaceFall, UiKit.Yellow, true);
            face.style.marginLeft = 10; face.style.marginRight = 0;
            _newsPlate = Line(_notes, out _news, UiKit.Yellow);

            HudButton(corner, () => InputHints.For("Quick week  [Q]", "Quick week  [X]"), QuickWeek, UiKit.Yellow);
            HudButton(corner, () => InputHints.For("Menu  [Esc]", "Menu  [Start]"), () => { if (_act == null && !_gone) App.ShowGameMenu(); }, UiKit.Paper)
                .style.marginRight = 0;

            var travel = Box(root);
            travel.style.position = Position.Absolute; travel.style.right = 14; travel.style.bottom = 8;
            travel.style.flexDirection = FlexDirection.Row; travel.style.alignItems = Align.Center;
            var shoulders = Plate();
            shoulders.style.marginRight = 8;
            var hint = Small("", 14);
            InputHints.Bind(hint, () => InputHints.For("", "LB / RB"));
            shoulders.Add(hint);
            shoulders.schedule.Execute(() => Show(shoulders, InputHints.PadActive)).Every(200);
            Show(shoulders, InputHints.PadActive);
            travel.Add(shoulders);
            _travel = Box(travel);
            _travel.style.flexDirection = FlexDirection.Row;
        }

        /// <summary>On coming into a room and after anything that changes the career: none of this is asked every frame.</summary>
        void RefreshHud()
        {
            if (_numbers == null || C == null) return;
            var p = C.Player;
            _room.text = _state.Room.Name;
            _who.text = p.Name + "  ·  " + UiFormat.TierName(p.Tier);
            _numbers.text = UiFormat.Week(C.Week) + "  ·  " + UiFormat.Money(p.Money) + "  ·  Popularity " + p.CurrentPopularity();
            _wear.text = "Wear " + p.Wear + "/" + Balance.WearMax;
            _wear.style.color = p.Wear >= Balance.UiWearDanger ? UiKit.Red : p.Wear >= Balance.UiWearWarn ? UiKit.Orange : UiKit.Paper;
            _hurt.text = C.IsInjured ? "Injured: " + p.Injury.WeeksRemaining + (p.Injury.WeeksRemaining == 1 ? " week" : " weeks") : "";
            Show(_hurt, C.IsInjured);

            // A first match's walk is explained even straight after the story.
            bool quiet = App.TipsQuiet && !(IsShowNight && p.Matches == 0);
            Say(_tipPlate, _tip, quiet ? null : WalkTalks.Tip(C, _state.Room.Place));
            if (IsShowNight) return;

            Say(_goalPlate, _goal, WalkTalks.Goal(C));
            Say(_warnPlate, _warn, App.TipsQuiet ? null : WalkTalks.Warning(C)); // not over the last words of the story: see WarnFirst
            var fall = C.PendingFall;
            Say(_fallPlate, _fall, fall == null ? null : string.IsNullOrEmpty(fall.Title) ? "The Fall" : fall.Title);

            _travel.Clear();
            for (int i = 0; i < Rooms.Length; i++)
            {
                var place = Rooms[i];
                string label = RoomKeys[i];
                var cell = Box(_travel); // a button with a child no longer sizes itself to its text: the mark hangs on the box
                var b = HudButton(cell, () => label, () => Travel(place), place == Place ? UiKit.Yellow : UiKit.PaperDim, true);
                if (i == Rooms.Length - 1) b.style.marginRight = 0;
                if (!WalkTalks.RoomAlert(C, place) && !(place == WalkPlace.LockerRoom && App.StoryNews)) continue;
                var mark = Small("!", 15, UiKit.Ink, true);
                mark.style.position = Position.Absolute; mark.style.right = 2; mark.style.top = -20;
                mark.style.backgroundColor = UiKit.Yellow;
                UiKit.Border(mark, 2, UiKit.Ink);
                UiKit.Radius(mark, 10);
                mark.style.paddingLeft = mark.style.paddingRight = 6;
                cell.Add(mark);
            }
        }

        /// <summary>The one thing from the week worth telling, for a few seconds.</summary>
        void ShowNews()
        {
            List<CareerLogEntry> log = App.LastReport?.Log;
            var entry = log?.FindLast(e => Array.Exists(Notable, k => e.Type.Contains(k)));
            string text = entry?.Detail ?? "";
            if (text.Length > NewsLetters)
            {
                int cut = text.LastIndexOf(' ', NewsLetters);
                text = text.Substring(0, cut > 0 ? cut : NewsLetters) + "...";
            }
            Say(_newsPlate, _news, text);
            _newsHide?.Pause();
            _newsHide = _newsPlate.schedule.Execute(() => Show(_newsPlate, false));
            _newsHide.ExecuteLater(NewsMs);
        }

        /// <summary>Show night: an arrow to the curtain for a player who stands about.</summary>
        void PlaceArrow(float now)
        {
            if (_arrow == null) return;
            if (_state.Moving || _gone || Blocked) _stillSince = now;
            bool on = now - _stillSince >= ArrowAfter;
            Show(_arrow, on);
            if (!on || Motion.Reduced) return;
            float wave = Mathf.Sin(_time * 4f);
            Motion.SetTranslate(_arrow, wave * 8f, 0f);
            _arrow.style.opacity = 0.8f + 0.2f * wave;
        }

        // ------------------------------------------------------------------ the prompt

        void BuildPrompt(VisualElement root)
        {
            _prompt = Plate();
            _prompt.style.position = Position.Absolute; _prompt.style.left = 0; _prompt.style.top = 0;
            _prompt.style.flexDirection = FlexDirection.Row; _prompt.style.alignItems = Align.Center;
            var cap = Small("", 17, UiKit.Ink, true);
            cap.style.backgroundColor = UiKit.Yellow;
            UiKit.Radius(cap, 5);
            cap.style.paddingLeft = cap.style.paddingRight = 8; cap.style.marginRight = 8;
            InputHints.Bind(cap, () => InputHints.For("E", "A"));
            _prompt.Add(cap);
            _promptText = Small("", 18, UiKit.Paper, true);
            _prompt.Add(_promptText);
            HidePrompt();
            root.Add(_prompt);
        }

        void HidePrompt()
        {
            if (_prompt != null) _prompt.style.display = DisplayStyle.None;
            _promptX = float.NaN;
        }

        /// <summary>While a box is open the picture is up, heads and all: only the name and money plate stays, on the side
        /// where the wrestler isn't.</summary>
        void MakeWay()
        {
            bool open = App.Router.HasModal;
            Show(_notes, !open);
            Show(_corner, !open);
            bool right = open && ToPanel(_state.X, 0f).x < _picture.layout.width * 0.5f;
            _column.style.left = right ? new StyleLength(StyleKeyword.Auto) : 14f;
            _column.style.right = right ? 14f : new StyleLength(StyleKeyword.Auto);
        }

        /// <summary>Over the wrestler's head, gliding after them.</summary>
        void PlacePrompt(float dt)
        {
            Show(_tipPlate, !App.Router.HasModal && !string.IsNullOrEmpty(_tip.text));
            if (_bill != null) Show(_bill, !App.Router.HasModal); // heads come up there
            MakeWay();
            if (_travel != null) Show(_travel, !App.Router.HasModal); // a talk box takes the bottom of the screen
            var near = _state.Near;
            if (near == null || _gone || _act != null || Blocked) { HidePrompt(); return; }
            _prompt.style.display = DisplayStyle.Flex;
            string label = near.Kind == WalkSpotKind.Curtain && C.Player.Tier <= 0 ? "Go out to the ring" : near.Label; // a bed sheet, in the yard
            if (_promptText.text != label) _promptText.text = label;
            var at = ToPanel(_state.X, WalkRooms.FeetY - OverHead);
            float width = _prompt.layout.width;
            if (float.IsNaN(width)) width = 0f;
            // Beside the plates at the top left, never on them or on the wrestler's face.
            var plates = _column.layout;
            float min = !float.IsNaN(plates.xMax) && at.y < plates.yMax + 6f ? plates.xMax + 8f : 8f;
            float x = Mathf.Max(min, Mathf.Clamp(at.x - width * 0.5f, 8f, Mathf.Max(8f, _picture.layout.width - width - 8f)));
            _promptX = float.IsNaN(_promptX) || Motion.Reduced ? x : Mathf.Lerp(_promptX, x, 1f - Mathf.Exp(-18f * dt));
            Motion.SetTranslate(_prompt, _promptX, Mathf.Max(8f, at.y));
        }

        // ------------------------------------------------------------------ effects

        /// <summary>What the week changed, over the wrestler's head. With reduced motion it stands still for a moment.</summary>
        void FloatDeltas()
        {
            var deltas = App.LastWeekDeltas;
            if (deltas.Count == 0 || _picture?.panel == null) return;
            var head = ToPanel(_state.X, WalkRooms.FeetY - OverHead);
            if (!Motion.Reduced)
            {
                var world = _picture.LocalToWorld(head);
                for (int i = 0; i < deltas.Count; i++)
                    Motion.Floater(App.Router.FxLayer, world, deltas[i].text, deltas[i].color, 24, i * 260f);
                return;
            }
            var list = Plate();
            list.style.position = Position.Absolute; list.style.left = head.x - 90; list.style.width = 180;
            list.style.bottom = _picture.layout.height - head.y; list.style.alignItems = Align.Center;
            foreach (var (text, color) in deltas) list.Add(Small(text, 18, color, true));
            Root.Add(list);
            list.schedule.Execute(() => list.RemoveFromHierarchy()).StartingIn(3000);
        }

        /// <summary>The room lights up for a moment: something big has just arrived.</summary>
        void Flash()
        {
            if (Motion.Reduced) return;
            var white = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            white.style.backgroundColor = new Color(1f, 0.94f, 0.72f);
            white.style.opacity = 0.75f;
            Root.Add(white);
            Motion.Run(white, 700f, t => white.style.opacity = 0.75f * (1f - t), white.RemoveFromHierarchy, Motion.Linear);
        }

        /// <summary>To black on the way out; whatever comes next dips back up from it.</summary>
        void FadeOut(Action done)
        {
            var black = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            black.style.backgroundColor = Color.black;
            black.style.opacity = 0f;
            Root.Add(black);
            Motion.Run(black, 350f, t => black.style.opacity = t, done, Motion.Linear);
        }
    }
}
