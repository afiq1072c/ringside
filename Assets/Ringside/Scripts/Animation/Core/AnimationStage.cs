using System;
using System.Collections.Generic;

namespace Ringside.Animation
{
    /// <summary>One attacker move aimed at a defender. The defender's selling sequence starts on the attacker's hit frame.</summary>
    public sealed class Exchange
    {
        public PoseAnimatorCore Attacker, Defender;
        public MoveSequence Move, Sell;
        /// <summary>False = whiff/countered: no sell, no hit-stop, no squash.</summary>
        public bool Landed;
        public int HitStopFrames;
        public bool ImpactFired;
        /// <summary>Free slot for the presentation layer (e.g. the sim event).</summary>
        public object Tag;
    }

    /// <summary>
    /// Steps every wrestler's <see cref="PoseAnimatorCore"/> on one shared frame clock and owns the
    /// GLOBAL hit-stop timer: when any landed hit frame fires, the whole stage freezes for
    /// <see cref="Exchange.HitStopFrames"/> frames (Balance.HitStopFrames by default). Selling: the
    /// defender's sell sequence is started by the attacker's hit frame and begins moving on the
    /// first frame after the freeze.
    /// </summary>
    public sealed class AnimationStage
    {
        readonly List<PoseAnimatorCore> _animators = new List<PoseAnimatorCore>();
        readonly Dictionary<PoseAnimatorCore, Exchange> _active = new Dictionary<PoseAnimatorCore, Exchange>();
        readonly List<Exchange> _pendingImpacts = new List<Exchange>();

        public int HitStopLeft { get; private set; }
        public long Frame { get; private set; }
        public IReadOnlyList<PoseAnimatorCore> Animators => _animators;

        /// <summary>Fires after the stage processed an impact (sell started, hit-stop armed). Presentation hooks juice here.</summary>
        public event Action<Exchange> OnImpact;

        public PoseAnimatorCore Add(PoseAnimatorCore a)
        {
            if (!_animators.Contains(a))
            {
                _animators.Add(a);
                a.Impact += HandleImpact;
            }
            return a;
        }

        public void Remove(PoseAnimatorCore a)
        {
            if (_animators.Remove(a)) a.Impact -= HandleImpact;
            _active.Remove(a);
        }

        /// <summary>Attacker plays <paramref name="move"/>; on its hit frame the defender plays <paramref name="sell"/> (if landed).</summary>
        public Exchange PlayExchange(PoseAnimatorCore attacker, PoseAnimatorCore defender, MoveSequence move, MoveSequence sell, bool landed, int hitStopFrames = Balance.HitStopFrames)
        {
            var ex = new Exchange { Attacker = attacker, Defender = defender, Move = move, Sell = sell, Landed = landed, HitStopFrames = hitStopFrames };
            Add(attacker);
            if (defender != null) Add(defender);
            _active[attacker] = ex;
            attacker.Play(move);
            return ex;
        }

        /// <summary>Freeze the stage for at least <paramref name="frames"/> frames.</summary>
        public void TriggerHitStop(int frames)
        {
            if (frames > HitStopLeft) HitStopLeft = frames;
        }

        public void ClearHitStop() => HitStopLeft = 0;

        /// <summary>Advance one frame. Returns false if the frame was eaten by hit-stop (nothing moved).</summary>
        public bool Step()
        {
            Frame++;
            for (int i = 0; i < _animators.Count; i++) _animators[i].TickShake();
            if (HitStopLeft > 0) { HitStopLeft--; return false; }
            for (int i = 0; i < _animators.Count; i++) _animators[i].Advance();
            if (_pendingImpacts.Count > 0)
            {
                // Resolve impacts after every animator advanced, so the order of the list never matters.
                var list = _pendingImpacts.ToArray();
                _pendingImpacts.Clear();
                foreach (var ex in list) ResolveImpact(ex);
            }
            return true;
        }

        void HandleImpact(PoseAnimatorCore a)
        {
            if (_active.TryGetValue(a, out var ex) && ex.Move == a.Current && !ex.ImpactFired)
            {
                ex.ImpactFired = true;
                _pendingImpacts.Add(ex);
            }
        }

        static float ShakeFor(int hitStop) =>
            hitStop >= Balance.HitStopFramesFinisher ? Balance.DefenderShakeFinisher
            : hitStop >= Balance.HitStopFramesHeavy ? Balance.DefenderShakeHeavy
            : hitStop >= Balance.HitStopFrames ? Balance.DefenderShakeMedium : Balance.DefenderShakeLight;

        void ResolveImpact(Exchange ex)
        {
            _active.Remove(ex.Attacker);
            if (ex.Landed)
            {
                ex.Attacker.Squash(Balance.SquashAmount);
                if (ex.Defender != null)
                {
                    if (ex.Sell != null) { ex.Defender.Play(ex.Sell); ex.Defender.Advance(); } // snap into the hurt pose now, held through hit-stop
                    ex.Defender.Shake(ex.HitStopFrames, ShakeFor(ex.HitStopFrames));
                    ex.Defender.Squash(Balance.SquashAmount * Balance.DefenderSquashFactor);
                }
                if (ex.HitStopFrames > 0) TriggerHitStop(ex.HitStopFrames);
            }
            OnImpact?.Invoke(ex);
        }
    }
}
