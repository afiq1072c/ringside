using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// The tension cue of a submission hold (afiq, 21 Dec: "submission should last longer so you feel the struggle and pain"):
    /// a "SUBMISSION" tag with a struggle meter that fills as the man in the hold wears down, and a line under it that
    /// follows the story ("fights for the ropes", "the referee asks"). The text pulses with the cranks. The director sets
    /// the meter every frame while the hold is on; it hides at the outcome beat.
    /// </summary>
    public sealed class SubmissionCue
    {
        readonly VisualElement _box, _fill;
        readonly Label _title, _line;
        bool _on;

        /// <summary>It sits low, right above the two booth lines: up by the banner it covered the referee whenever a hold was on near the back ropes.</summary>
        const float Bottom = 132f;

        public SubmissionCue(VisualElement root)
        {
            _box = UiKit.Column(Align.Center);
            _box.style.position = Position.Absolute;
            _box.style.left = 0; _box.style.right = 0; _box.style.bottom = Bottom;
            _box.style.display = DisplayStyle.None;
            _title = UiKit.Label("SUBMISSION", 34, new Color(1f, 0.45f, 0.3f), true);
            _title.style.unityTextAlign = TextAnchor.MiddleCenter;
            _title.style.unityTextOutlineColor = UiKit.Ink;
            _title.style.unityTextOutlineWidth = 2;
            var bar = UiKit.Bar(360, 16, new Color(0.95f, 0.35f, 0.22f), out _fill);
            bar.style.marginTop = 2;
            // no outline: on letters this thin it eats the white and leaves dark grey, and the plate is contrast enough
            _line = UiKit.Label("", 26, Color.white, true);
            _line.style.unityTextAlign = TextAnchor.MiddleCenter;
            _line.style.marginTop = 2;
            // a dark plate: orange text is lost over the crowd, white over the mat
            var plate = UiKit.Column(Align.Center);
            plate.style.backgroundColor = new Color(0.05f, 0.04f, 0.08f, 0.9f);
            plate.style.paddingLeft = 28; plate.style.paddingRight = 28; plate.style.paddingTop = 2; plate.style.paddingBottom = 6;
            plate.style.minWidth = 460; // it keeps its width while the line under the meter changes
            plate.Add(_title); plate.Add(bar); plate.Add(_line);
            _box.Add(plate);
            _box.pickingMode = PickingMode.Ignore;
            root.Add(_box);
        }

        public bool Visible => _on;

        /// <param name="tension01">How worn down the man in the hold is (0..1).</param>
        /// <param name="pulse01">1 on a crank, fading to 0 between them: the title swells with it.</param>
        public void Set(float tension01, float pulse01, string line)
        {
            if (!_on) { _on = true; _box.style.display = DisplayStyle.Flex; UiKit.Pop(_box, 0.2f); }
            UiKit.SetBar(_fill, tension01);
            _title.style.fontSize = Mathf.Lerp(33f, 38f, Mathf.Clamp01(pulse01));
            _title.style.color = Color.Lerp(new Color(1f, 0.55f, 0.35f), new Color(1f, 0.25f, 0.18f), Mathf.Clamp01(tension01));
            if (_line.text != line) _line.text = line ?? "";
        }

        public void Hide()
        {
            if (!_on) return;
            _on = false;
            _box.style.display = DisplayStyle.None;
        }
    }
}
