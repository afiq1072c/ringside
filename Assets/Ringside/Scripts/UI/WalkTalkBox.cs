using System;
using System.Collections.Generic;
using Ringside.Walk;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// The speech box of the walkable rooms: a quiet, see-through card along the bottom of the screen, so the two who
    /// are talking stay in view. Text runs out quickly (a press shows it all); answers are picked with arrows, stick,
    /// numbers or the mouse. It reads keys and pad itself.
    /// </summary>
    public sealed class WalkTalkBox : VisualElement
    {
        public const float HeadSize = 84f;
        const float Guard = 0.2f, LettersPerSecond = 90f, Repeat = 0.3f;

        readonly GameRoot _app;
        readonly Action<WalkTalkBox, WalkChoice> _choose;
        readonly VisualElement _card, _left, _head, _words;
        readonly ScrollView _list;
        readonly Label _name, _sizer, _text;
        readonly List<(WalkChoice choice, Button button)> _rows = new List<(WalkChoice, Button)>();
        string _full = "";
        float _since, _nextStep;
        int _sel, _letters, _stick, _columns = 1;
        bool _closed;

        /// <summary>Puts the box up. <paramref name="choose"/> gets every answer given; it closes the box or says more.</summary>
        public static WalkTalkBox Open(GameRoot app, WalkTalk talk, VisualElement head, Action<WalkTalkBox, WalkChoice> choose)
        {
            var box = new WalkTalkBox(app, choose);
            box.Say(talk, head);
            app.Router.PushModal(box, true);
            app.Router.SetDismiss(box, box.Close);
            UiSound.Play(UiSfx.Open, 0.35f);
            return box;
        }

        WalkTalkBox(GameRoot app, Action<WalkTalkBox, WalkChoice> choose)
        {
            _app = app;
            _choose = choose;
            name = "WalkTalk";
            AddToClassList(PadNav.OwnPadClass);
            UiKit.Fill(this);
            style.justifyContent = Justify.FlexEnd;
            style.alignItems = Align.Center;
            RegisterCallback<PointerDownEvent>(_ => Reveal());

            var card = _card = UiKit.Card(new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.93f), 14);
            UiKit.Border(card, 3, UiKit.Paper);
            card.style.flexDirection = FlexDirection.Row;
            card.style.maxWidth = 1640;
            card.style.height = Length.Percent(32); card.style.marginBottom = 10;
            Add(card);

            var left = _left = UiKit.Row();
            left.style.flexWrap = Wrap.NoWrap; left.style.alignItems = Align.FlexStart;
            left.style.flexShrink = 0; left.style.overflow = Overflow.Hidden;
            _head = new VisualElement { pickingMode = PickingMode.Ignore };
            _head.style.flexShrink = 0;
            left.Add(_head);
            _words = UiKit.Column();
            _words.style.flexGrow = 1; _words.style.flexShrink = 1; _words.style.paddingRight = 14;
            _name = UiKit.Text("", 17, UiKit.Ink, true);
            _name.style.backgroundColor = UiKit.Yellow;
            _name.style.alignSelf = Align.FlexStart;
            UiKit.Radius(_name, 6);
            _name.style.paddingLeft = _name.style.paddingRight = 10; _name.style.marginBottom = 6;
            _words.Add(_name);
            // The unseen copy of the whole line keeps the box still while the visible one runs out.
            var line = new VisualElement();
            _sizer = UiKit.Text("", 21, UiKit.Paper);
            _sizer.style.visibility = Visibility.Hidden;
            _text = UiKit.Text("", 21, UiKit.Paper);
            _text.style.position = Position.Absolute; _text.style.left = 0; _text.style.right = 0; _text.style.top = 0;
            line.Add(_sizer); line.Add(_text);
            _words.Add(line);
            left.Add(_words);
            card.Add(left);

            _list = UiKit.Scroll();
            _list.contentContainer.style.flexDirection = FlexDirection.Row;
            _list.contentContainer.style.flexWrap = Wrap.Wrap;
            card.Add(_list);

            RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _words.RegisterCallback<GeometryChangedEvent>(_ => Fit());

            schedule.Execute(Tick).Every(0);
        }

        /// <summary>Where the card begins, measured from the top of the screen (NaN before it has been laid out).</summary>
        public float Top => _card.layout.y;

        public string Speaker => _name.text;

        /// <summary>A new line in the same box.</summary>
        public void Say(WalkTalk talk, VisualElement head)
        {
            _head.Clear();
            if (head != null) { _head.Add(head); _head.style.marginRight = 12; }
            else _head.style.marginRight = 0;
            _name.text = talk.Speaker;
            _name.style.display = talk.Speaker.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _full = _sizer.text = talk.Text;
            _text.text = "";
            _letters = 0;
            _since = Time.realtimeSinceStartup;

            _list.Clear();
            _rows.Clear();
            var choices = talk.Choices.Count > 0 ? talk.Choices : new List<WalkChoice> { new WalkChoice { Label = "Leave" } };
            _columns = choices.Count > 4 ? 3 : choices.Count > 2 ? 2 : 1; // side by side, so nothing hides below the edge
            // Many answers take room from the words, so that all of them fit.
            _card.style.width = Length.Percent(_columns == 3 ? 96 : 92);
            _left.style.width = Length.Percent(_columns == 3 ? 28 : 38);
            for (int i = 0; i < choices.Count; i++) Row(choices[i], i);
            _sel = Mathf.Clamp(talk.Default, 0, _rows.Count - 1);
            if (!_rows[_sel].choice.Enabled) _sel = Mathf.Max(0, _rows.FindIndex(r => r.choice.Enabled));
            Mark();
        }

        /// <summary>The card is as high as the words and the answers need: a third of the screen at least, 55% at most.</summary>
        void Fit()
        {
            float screen = layout.height;
            float need = _words.layout.height;
            foreach (var (_, button) in _rows) need = Mathf.Max(need, button.parent.layout.yMax);
            need += _card.layout.height - _list.layout.height; // the card's own edge
            if (float.IsNaN(screen) || float.IsNaN(need)) return;
            _card.style.height = Mathf.Clamp(need + 4f, screen * 0.32f, screen * 0.55f); // a little spare, or a scrollbar shows
        }

        void Row(WalkChoice c, int i)
        {
            var row = UiKit.Row();
            row.style.flexWrap = Wrap.NoWrap;
            row.style.width = Length.Percent(100f / _columns); row.style.paddingRight = 8;
            var number = UiKit.Text(i < 9 ? (i + 1).ToString() : "", 15, UiKit.Yellow, true);
            number.style.width = 18; number.style.flexShrink = 0;
            row.Add(number);
            var b = UiKit.Button("", () => { if (Ready) Pick(i); }, UiKit.Paper, UiKit.Ink, 17);
            b.focusable = false; // the box moves its own outline, so Enter can't press twice
            b.style.flexGrow = 1; b.style.flexShrink = 1; b.style.alignItems = Align.Stretch;
            b.style.flexDirection = FlexDirection.Column;
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            if (_columns == 3) b.style.paddingLeft = b.style.paddingRight = 10;
            b.style.minHeight = 40; b.style.paddingTop = b.style.paddingBottom = 4; b.style.marginBottom = 5;
            var label = UiKit.Text(c.Label, 17, UiKit.Ink, true);
            label.pickingMode = PickingMode.Ignore;
            b.Add(label);
            if (c.Detail.Length > 0)
            {
                var detail = UiKit.Text(c.Detail, 14, UiKit.Ink);
                detail.pickingMode = PickingMode.Ignore;
                b.Add(detail);
            }
            UiKit.SetEnabled(b, c.Enabled);
            b.RegisterCallback<PointerEnterEvent>(_ => { if (c.Enabled) { _sel = i; Mark(); } });
            row.Add(b);
            row.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _list.Add(row);
            _rows.Add((c, b));
        }

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            _app.Router.CloseModal(this, true);
        }

        /// <summary>A moment after a line appears: the press that brought it up must not answer it.</summary>
        bool Ready => !_closed && Time.realtimeSinceStartup >= _since + Guard;

        bool Told => _letters >= _full.Length;

        void Reveal()
        {
            if (Told) return;
            _letters = _full.Length;
            _text.text = _full;
        }

        void Pick(int i)
        {
            if (i < 0 || i >= _rows.Count || !_rows[i].choice.Enabled) return;
            _choose(this, _rows[i].choice);
        }

        void Mark()
        {
            for (int i = 0; i < _rows.Count; i++)
                UiKit.SetButtonBorder(_rows[i].button, i == _sel ? UiKit.Focus : UiKit.Ink, i == _sel ? 4 : 2);
            var at = _rows[_sel].button;
            at.schedule.Execute(() => { if (at.panel != null) _list.ScrollTo(at); }).StartingIn(20);
        }

        void Step(int by)
        {
            // Down from the right of an uneven last row lands on that row's only answer.
            if (by > 1 && _sel + by >= _rows.Count && _sel / by < (_rows.Count - 1) / by) by = _rows.Count - 1 - _sel;
            for (int i = _sel + by; i >= 0 && i < _rows.Count; i += by)
            {
                if (!_rows[i].choice.Enabled) continue;
                _sel = i;
                Mark();
                UiSound.Play(UiSfx.Hover, 0.5f);
                return;
            }
        }

        void Tick()
        {
            if (_closed || panel == null) return;
            float now = Time.realtimeSinceStartup;
            if (!Told)
            {
                int n = Motion.Reduced ? _full.Length : Mathf.Min(_full.Length, (int)((now - _since) * LettersPerSecond));
                if (n != _letters) { _letters = n; _text.text = _full.Substring(0, n); }
            }
            if (_app.Router.TopModal != this) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            // The stick steps once, then again while held.
            float y = pad != null ? pad.leftStick.ReadValue().y : 0f;
            if (pad != null && Mathf.Abs(y) < 0.5f) y = pad.dpad.ReadValue().y;
            int stick = y > 0.5f ? -1 : y < -0.5f ? 1 : 0;
            int move = 0, across = 0;
            if (stick != 0 && (stick != _stick || now >= _nextStep)) { move = stick * _columns; _nextStep = now + (stick != _stick ? Repeat : Repeat * 0.5f); }
            _stick = stick;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) move = -_columns;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) move = _columns;
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) across = -1;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) across = 1;
            }
            if (!Ready) return;
            if (pad != null && pad.buttonEast.wasPressedThisFrame) { Close(); return; }
            if (pad != null && pad.dpad.left.wasPressedThisFrame) across = -1;
            if (pad != null && pad.dpad.right.wasPressedThisFrame) across = 1;
            if (across != 0) Step(across);
            else if (move != 0) Step(move);

            bool confirm = (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            int number = -1;
            if (kb != null)
                for (int i = 0; i < 9 && i < _rows.Count; i++)
                    if (kb[Key.Digit1 + i].wasPressedThisFrame) number = i;
            if (!confirm && number < 0) return;
            if (!Told && number < 0) { Reveal(); return; } // a number is a clear answer already
            UiSound.Play(UiSfx.Click);
            Pick(number >= 0 ? number : _sel);
        }
    }
}
