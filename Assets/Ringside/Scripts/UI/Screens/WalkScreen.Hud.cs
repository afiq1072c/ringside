using System;
using System.Runtime.InteropServices;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Walk;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>The walk screen's picture and the little that lies over it: prompt, week and money, key hints.</summary>
    public sealed partial class WalkScreen
    {
        /// <summary>Rows above the feet where the prompt and the week's changes sit: just over a wrestler's head.</summary>
        const int OverHead = 188;

        VisualElement _picture, _image, _prompt, _alert;
        Label _promptText, _room, _numbers;
        Texture2D _texture;
        PixelCanvas _canvas;
        Color32[] _pixels;
        /// <summary>Where the picture lies in the panel: its corner and the size of one of its pixels.</summary>
        float _left, _top, _scale = 1f, _promptX = float.NaN;

        protected override void Build(VisualElement root)
        {
            if (C == null) return;
            root.style.backgroundColor = Color.black;
            root.style.overflow = Overflow.Hidden;
            root.AddToClassList(PadNav.OwnPadClass);
            PixelMotionAssets.EnsureLoaded();
            _look = PlayerLook();
            if (!_entered)
            {
                Enter(_startPlace, _startX);
                _entered = true;
            }

            _picture = UiKit.Fill(new VisualElement { name = "WalkPicture" });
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
            _image.style.left = _left; _image.style.top = _top;
            _image.style.width = iw; _image.style.height = ih;
        }

        void Draw()
        {
            if (_texture == null) return;
            _canvas = _renderer.Render(_state, _look, _time, C.Player.Tier, _act, _canvas);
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
        Vector2 ToPanel(float roomX, float y) => new Vector2(_left + (roomX - _state.CameraX) * _scale, _top + y * _scale);

        // ------------------------------------------------------------------ week, money, hints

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

        void BuildHud(VisualElement root)
        {
            var where = Plate();
            where.style.position = Position.Absolute; where.style.left = 14; where.style.top = 12;
            _room = Small("", 18, UiKit.Yellow, true);
            _numbers = Small("");
            where.Add(_room); where.Add(_numbers);
            root.Add(where);

            if (!IsShowNight)
            {
                var keys = Plate();
                keys.style.position = Position.Absolute; keys.style.right = 14; keys.style.bottom = 12;
                var hint = Small("", 14);
                InputHints.Bind(hint, () => InputHints.For("[1] Gym  ·  [2] Locker room  ·  [Esc] Menu", "[Start] Menu"));
                keys.Add(hint);
                root.Add(keys);
            }

            // A real button in the corner: the way out for the mouse (and the test bot).
            var corner = IsShowNight
                ? UiKit.Button("", GoOut, UiKit.Paper, null, 16)
                : UiKit.Button("Back to menus", () => { if (_act == null && !App.Busy) App.ShowHome(); }, UiKit.Paper, null, 16);
            if (IsShowNight) InputHints.Bind(corner, () => InputHints.For("Skip to the ring  [Tab]", "Skip to the ring  [Y]"));
            corner.focusable = false; // Space and Enter belong to the room
            corner.style.position = Position.Absolute; corner.style.right = 14; corner.style.top = 12; corner.style.marginRight = 0;
            root.Add(corner);

            var middle = Strip(root);
            middle.style.top = 12;
            if (IsShowNight)
            {
                var tonight = Plate();
                string arena = string.IsNullOrEmpty(_night.ArenaName) ? "" : " at " + _night.ArenaName;
                tonight.Add(Small("Tonight: " + _night.OpponentName + arena, 18, UiKit.Paper, true));
                middle.Add(tonight);
                return;
            }
            _alert = Plate();
            _alert.style.marginTop = 46;
            _alert.Add(Small("Someone wants you in the locker room", 15, UiKit.Yellow, true));
            middle.Add(_alert);
        }

        void RefreshHud()
        {
            if (_numbers == null || C == null) return;
            var p = C.Player;
            _room.text = _state.Room.Name;
            _numbers.text = UiFormat.Week(C.Week) + "  ·  " + UiFormat.Money(p.Money) + "  ·  Wear " + p.Wear + "/" + Balance.WearMax;
            _numbers.style.color = p.Wear >= Balance.UiWearDanger ? UiKit.Orange : UiKit.Paper;
            if (_alert != null) _alert.style.display = Place == WalkPlace.Gym && WalkTalks.RoomAlert(C, WalkPlace.LockerRoom) ? DisplayStyle.Flex : DisplayStyle.None;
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

        /// <summary>Over the wrestler's head, gliding after them.</summary>
        void PlacePrompt(float dt)
        {
            var near = _state.Near;
            if (near == null || _gone || _act != null || Blocked) { HidePrompt(); return; }
            _prompt.style.display = DisplayStyle.Flex;
            if (_promptText.text != near.Label) _promptText.text = near.Label;
            var at = ToPanel(_state.X, WalkRooms.FeetY - OverHead);
            float width = _prompt.layout.width;
            if (float.IsNaN(width)) width = 0f;
            float x = Mathf.Clamp(at.x - width * 0.5f, 8f, Mathf.Max(8f, _picture.layout.width - width - 8f));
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
