using Ringside.Animation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// The move-name caption (pixel view): every move that plays pops a small "SUPLEX" / "LARIAT" tag under the two
    /// wrestlers' feet, in the attacker's team colour, so a viewer always knows what he just saw. Names come from the
    /// sequence that plays (<see cref="MoveCaptions"/>); a finisher or signature already named by the HUD banner only
    /// gets the physical move when it adds something. The tag sits on the mat under the pair (never over a lifted body)
    /// and follows them while it is up.
    /// </summary>
    public sealed partial class MatchDirector
    {
        WrestlerView _captionA, _captionB;
        /// <summary>When the tick on screen began (unscaled): anything said before it is about an earlier move.</summary>
        float _tickFrom;
        /// <summary>The named signature the banner is showing this tick (so the caption does not repeat it).</summary>
        string _signatureName;

        /// <summary>Caption the move <paramref name="sequence"/> that <paramref name="atk"/> plays on <paramref name="def"/>.</summary>
        void CaptionMove(WrestlerView atk, WrestlerView def, string sequence, string sub, bool heavy, string banner = null)
        {
            if (!_pixel || _hud == null || atk == null || _skipRequested || _inEntrance) return;
            _hud.EndCommentaryBefore(_tickFrom); // the booth is done with the last move
            string text = MoveCaptions.For(sequence, banner);
            if (text == null) { _hud.HideCaption(); return; } // the banner names this one: the last move's label must not stay over it
            Color accent = banner != null ? UiKit.Gold : atk.Team == 0 ? UiKit.TeamA : UiKit.TeamB;
            _captionA = atk; _captionB = def;
            _hud.MoveCaption(text, sub, accent, heavy || banner != null, Real(Balance.MoveCaptionSeconds));
            PlaceMoveCaption();
        }

        /// <summary>Every frame: keep the caption under the pair it names.</summary>
        void PlaceMoveCaption()
        {
            if (_hud == null || !_hud.CaptionVisible || _captionA == null || _cam == null || _cam.Cam == null) return;
            var panel = _hud.Root.panel;
            if (panel == null) return;
            var a = _captionA.Anim.FeetPosition;
            var b = _captionB != null ? _captionB.Anim.FeetPosition : a;
            var world = new Vector3((a.x + b.x) * 0.5f, Mathf.Min(a.y, b.y) - Balance.MoveCaptionBelowPx / (float)Balance.PixelPPU, 0f);
            _hud.PlaceCaption(RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, _cam.Cam));
        }
    }
}
