using Ringside.Animation;
using UnityEngine;

namespace Ringside.Presentation.Art
{
    /// <summary>
    /// Swaps the head sprite between expressions. By default the face follows the pose being played
    /// (windup/strike = strain, selling/down = hurt, celebrate/taunt = cheer); <see cref="Show"/> forces an
    /// expression for a while (hit, sell, celebration events from MatchDirector).
    /// </summary>
    public sealed class CartoonFace : MonoBehaviour
    {
        LookSpec _spec;
        SpriteRenderer _head;
        PoseAnimator _anim;
        Expression _shown = Expression.Neutral, _forced;
        float _forcedLeft;

        public Expression Current => _shown;

        public void Init(LookSpec spec, SpriteRenderer head)
        {
            _spec = spec;
            _head = head;
            _shown = Expression.Neutral;
        }

        /// <summary>Hold <paramref name="e"/> for <paramref name="seconds"/> (real time), then go back to pose-driven.</summary>
        public void Show(Expression e, float seconds)
        {
            _forcedLeft = _forced == e ? Mathf.Max(_forcedLeft, seconds) : seconds;
            _forced = e;
            Set(e);
        }

        void LateUpdate()
        {
            if (_head == null || _spec == null) return;
            if (_forcedLeft > 0f)
            {
                _forcedLeft -= Time.deltaTime;
                Set(_forced);
                return;
            }
            Set(FromPose());
        }

        void Set(Expression e)
        {
            if (e == _shown || _head == null) return;
            var s = SpriteFactory.Head(_spec, e);
            if (s == null) return;
            _head.sprite = s;
            _shown = e;
        }

        Expression FromPose()
        {
            if (_anim == null) _anim = GetComponentInParent<PoseAnimator>();
            var core = _anim != null ? _anim.Core : null;
            if (core == null) return Expression.Neutral;
            switch (CurrentPoseName(core))
            {
                case PoseNames.Windup: case PoseNames.Strike: case PoseNames.Kick: case PoseNames.Aerial:
                case PoseNames.GrappleStart: case PoseNames.GrappleHold:
                    return Expression.Angry;
                case PoseNames.HitReact: case PoseNames.Stagger: case PoseNames.Thrown: case PoseNames.Down: case PoseNames.GetUp:
                    return Expression.Hurt;
                case PoseNames.Celebrate: case PoseNames.Taunt:
                    return Expression.Cheer;
                default:
                    return Expression.Neutral;
            }
        }

        /// <summary>Pose the animator is blending toward right now (held pose when idle).</summary>
        static string CurrentPoseName(PoseAnimatorCore core)
        {
            var seq = core.Current;
            if (seq == null || seq.Keys.Count == 0) return core.HeldPoseName;
            int f = core.SequenceFrame;
            foreach (var k in seq.Keys)
            {
                f -= k.Frames;
                if (f < 0) return k.PoseName;
            }
            return seq.Keys[seq.Keys.Count - 1].PoseName;
        }
    }
}
