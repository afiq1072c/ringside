using UnityEngine;

namespace Ringside.Animation
{
    /// <summary>
    /// Unity side of the pose animator: owns a <see cref="PoseAnimatorCore"/>, copies its final pose
    /// into the <see cref="WrestlerRig"/> joints, and moves the root (home position + move lunges +
    /// knockback slide + walking), with facing via scale.x. Frames are advanced by whoever owns the
    /// shared <see cref="AnimationStage"/> (MatchDirector) at fixed 60 fps x match speed; a PoseAnimator
    /// that isn't on a stage (SelfDrive) advances itself at 60 fps.
    /// Wrestler bodies are NEVER tweened: only this component moves them.
    /// </summary>
    public sealed class PoseAnimator : MonoBehaviour
    {
        public PoseAnimatorCore Core { get; private set; }
        public WrestlerRig Rig { get; private set; }
        /// <summary>+1 faces right, -1 faces left.</summary>
        public int Facing = 1;
        public float Scale = 1f;
        /// <summary>World x of the feet before lunge offset.</summary>
        public float HomeX;
        public float BaseY;
        /// <summary>Where to walk when not busy (null = stay).</summary>
        public float? WalkTarget;
        public float WalkSpeedPerFrame = Balance.WalkSpeed / Balance.AnimFramesPerSecond;
        public bool SelfDrive;
        /// <summary>Optional clamp for HomeX (ring ropes).</summary>
        public float MinX = float.NegativeInfinity, MaxX = float.PositiveInfinity;

        readonly Pose _final = new Pose("final");
        float _knockLeft; int _knockFramesLeft;
        float _selfAccum;

        public void Init(PoseLibrary lib, WrestlerRig rig, string id)
        {
            Rig = rig;
            Core = new PoseAnimatorCore(lib, id);
            Apply();
        }

        public Vector3 FeetPosition => transform.position;
        /// <summary>Approximate chest point in world space (for impact FX).</summary>
        public Vector3 ChestPosition => transform.position + new Vector3(0, 1.7f * Scale, 0);

        /// <summary>Fold the lunge offset into the home position (no visual jump) before starting a new move.</summary>
        public void Rebase()
        {
            HomeX += Core.RootX * Facing * Scale;
            Core.RootX = 0f;
            HomeX = Mathf.Clamp(HomeX, MinX, MaxX);
        }

        /// <summary>Slide <paramref name="worldDx"/> units (sign = direction) over Balance.KnockbackFrames with ease-out.</summary>
        public void Knockback(float worldDx)
        {
            _knockLeft += worldDx;
            _knockFramesLeft = Balance.KnockbackFrames;
        }

        /// <summary>One animation frame of root motion (call only on frames the stage actually advanced).</summary>
        public void FrameTick()
        {
            if (_knockFramesLeft > 0)
            {
                float step = _knockLeft * (2f / (_knockFramesLeft + 1)); // ease-out: big first, small last
                HomeX += step; _knockLeft -= step; _knockFramesLeft--;
                if (_knockFramesLeft == 0) { HomeX += _knockLeft; _knockLeft = 0; }
            }
            else if (WalkTarget.HasValue && !Core.IsPlaying)
            {
                HomeX = Mathf.MoveTowards(HomeX, WalkTarget.Value, WalkSpeedPerFrame);
            }
            HomeX = Mathf.Clamp(HomeX, MinX, MaxX);
        }

        public void Snap(float x, float y)
        {
            HomeX = x; BaseY = y; WalkTarget = null; _knockLeft = 0; _knockFramesLeft = 0;
            if (Core != null) Core.RootX = 0;
            Apply();
        }

        /// <summary>Copy pose + root into transforms.</summary>
        public void Apply()
        {
            if (Core == null) return;
            Core.WriteFinalPose(_final);
            // SPRITE SWAP POINT: a sprite rig consumes the same per-part pose here.
            Rig.ApplyPose(_final);
            transform.localPosition = new Vector3(HomeX + (Core.RootX + Core.ShakeOffset) * Facing * Scale, BaseY, 0f);
            transform.localScale = new Vector3(Facing * Scale, Scale, 1f);
        }

        void Update()
        {
            if (!SelfDrive || Core == null) return;
            _selfAccum += Time.deltaTime * Balance.AnimFramesPerSecond;
            int guard = 0;
            while (_selfAccum >= 1f && guard++ < 8) { _selfAccum -= 1f; Core.Advance(); FrameTick(); }
            Apply();
        }
    }
}
