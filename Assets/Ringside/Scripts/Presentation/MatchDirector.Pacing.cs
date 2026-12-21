using System;
using System.Collections;
using System.Collections.Generic;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Match pacing on screen (MatchPacing / Balance.Pacing.cs), the speed bar's player picks, and the
    /// wrestler's named signature move (SignatureMoves): its banner and the animation it plays.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>Fires when the player picks a speed on the speed bar or with keys 1/2/3 (the UI remembers it).</summary>
        public static event Action<float> SpeedPicked;

        MatchPacer _pacer = new MatchPacer();
        double _paceScale = Balance.PaceScaleTitle;
        double _clockScale = Balance.PaceScaleTitle;
        /// <summary>Animation id of the named signature landing this tick (null when none).</summary>
        string _signatureAnim;
        int _signatureActor = -1;

        /// <summary>The play rate: the speed bar's pick times Balance.PlayRate1x. Every animation, hold and wait that follows the
        /// match speed multiplies its time by this, so 1x is a single factor slower while 2x and 3x keep their ratios.</summary>
        float PlayRate => _speed * (float)Balance.PlayRate1x;

        /// <summary>Speed bar / keyboard: set the speed and remember it.</summary>
        void PickSpeed(float speed)
        {
            SetSpeed(speed);
            try { SpeedPicked?.Invoke(_speed); } catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Wait out the rest of this tick's beat after its scripted sequences took <paramref name="spent1x"/> seconds (1x).</summary>
        IEnumerator HoldBeat(List<MatchEvent> events, float spent1x)
        {
            yield return WaitScaled((float)_pacer.HoldAfter(events, spent1x));
        }

        /// <summary>Signature event: banner with the wrestler's own move name, and remember which animation it plays.</summary>
        void ShowSignature(MatchEvent e)
        {
            var w = View(e.Actor)?.W;
            string name = !string.IsNullOrEmpty(e.Detail) ? e.Detail : SignatureMoves.NameFor(w);
            _signatureActor = e.Actor;
            _signatureName = name;
            _signatureAnim = SignatureMoves.AnimFor(name, w != null ? w.Archetype : Archetype.Powerhouse);
            _hud.Banner(name.ToUpperInvariant() + "!", "SIGNATURE  ·  " + (w?.Name ?? _commentator.Context.NameOf(e.Actor)), new Color(1f, 0.6f, 0.2f), Real(1.1f));
        }

        /// <summary>The sequence the main move plays: the named signature's animation when it is the signature, else the move's own.</summary>
        string SequenceFor(MatchEvent main)
        {
            if (main.Hit && _signatureAnim != null && main.Actor == _signatureActor) return _signatureAnim;
            return main.MoveName;
        }
    }
}
