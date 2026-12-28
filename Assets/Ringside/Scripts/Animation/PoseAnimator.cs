using Ringside.Animation.Pixel;
using UnityEngine;

namespace Ringside.Animation
{
    /// <summary>
    /// Unity side of the pose animator: owns a <see cref="PoseAnimatorCore"/>, copies its final pose
    /// into the <see cref="WrestlerRig"/> joints (box rig) OR shows the sprite for its current pose name
    /// on a <see cref="PixelWrestlerView"/> (pixel mode), and moves the root (home position + move lunges +
    /// knockback slide + walking). Frames are advanced by whoever owns the shared <see cref="AnimationStage"/>
    /// (MatchDirector) at fixed 60 fps x match speed; a PoseAnimator that isn't on a stage (SelfDrive)
    /// advances itself at 60 fps. Wrestler bodies are NEVER tweened: only this component moves them.
    /// </summary>
    public sealed class PoseAnimator : MonoBehaviour
    {
        public PoseAnimatorCore Core { get; private set; }
        /// <summary>Box rig (null in pixel mode).</summary>
        public WrestlerRig Rig { get; private set; }
        /// <summary>Pixel sprite view (null in box-rig mode).</summary>
        public PixelWrestlerView Pixel { get; private set; }
        int _facing = 1;
        /// <summary>+1 faces right, -1 faces left. Turning round keeps the feet where they are: a lunge already
        /// travelled is not mirrored to the other side of the home position.</summary>
        public int Facing
        {
            get => _facing;
            set
            {
                if (value == _facing) return;
                if (Core != null) HomeX += Core.RootX * (_facing - value) * Scale;
                _facing = value;
            }
        }
        /// <summary>Rig units -> world units for lunges/shake (and the transform scale of the box rig).</summary>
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
        /// <summary>Pixel mode: show this sprite instead of the animator's pose (entrances, grapple lock).</summary>
        public string SpriteOverride;
        /// <summary>Pixel mode: raise the body (not the shadow) by this many pixels.</summary>
        public int LiftPx;
        /// <summary>Pixel mode: show the ground shadow (a carried body shares the carrier's).</summary>
        public bool ShowShadow = true;
        /// <summary>Pixel mode: facing in the ring's depth axis. Down/Up show the front/back view of sprites that have one.</summary>
        public PixelDepth Depth = PixelDepth.Side;
        public bool Visible = true;
        /// <summary>Pixel mode: what hurts. He holds it while he stands and limps on it (None = he is fine).</summary>
        public Ringside.Sim.BodyPart Hurts;

        readonly Pose _final = new Pose("final");
        float _knockLeft; int _knockFramesLeft;
        float _selfAccum;
        bool _walking; long _walkFrames;
        string _lastBase; long _heldFrames, _frames;

        public void Init(PoseLibrary lib, WrestlerRig rig, string id)
        {
            Rig = rig;
            Core = new PoseAnimatorCore(lib, id);
            Apply();
        }

        /// <summary>Pixel mode: a single sprite per pose instead of the box rig.</summary>
        public void InitPixel(PoseLibrary lib, PixelWrestlerView view, string id)
        {
            Pixel = view;
            Core = new PoseAnimatorCore(lib, id);
            Apply();
        }

        public bool IsWalking => _walking;

        /// <summary>The pixel sprite this animator shows now, sub-frames included (computed, no side effects).</summary>
        public string PixelSpriteNow
        {
            get
            {
                if (SpriteOverride != null) return SpriteOverride;
                string b = _walking && !Core.IsPlaying ? null : Core.DisplayPoseName;
                return b == null ? PixelPoseMap.WalkFrame(_walkFrames) : PixelPoseMap.Animate(PixelPoseMap.SpriteFor(b), b == _lastBase ? _heldFrames : 0);
            }
        }
        /// <summary>Sprite currently shown (pixel mode).</summary>
        public string ShownSprite => Pixel != null ? Pixel.CurrentSprite : Core?.DisplayPoseName;

        public Vector3 FeetPosition => transform.position;
        /// <summary>Approximate chest point in world space (for impact FX).</summary>
        public Vector3 ChestPosition => Pixel != null
            ? transform.position + new Vector3(0, (26f + LiftPx) / Balance.PixelPPU, 0)
            : transform.position + new Vector3(0, 1.7f * Scale, 0);

        public void SetSortingBase(int order)
        {
            if (Rig != null) Rig.SetSortingBase(order);
            if (Pixel != null) Pixel.SetSortingBase(order);
        }

        /// <summary>Fold the lunge offset into the home position (no visual jump) before starting a new move.</summary>
        public void Rebase()
        {
            float before = HomeX;
            HomeX += Core.RootX * Facing * Scale;
            Core.HoldRoot();
            HomeX = KeepInBounds(before, HomeX);
        }

        /// <summary>The bounds stop a body going further out; one that is already outside them (a run into the
        /// ropes, the tag corner) is never yanked back in. <see cref="FrameTick"/> walks it back.</summary>
        float KeepInBounds(float from, float to) => Mathf.Clamp(to, Mathf.Min(MinX, from), Mathf.Max(MaxX, from));

        /// <summary>Slide <paramref name="worldDx"/> units (sign = direction) over Balance.KnockbackFrames with ease-out.</summary>
        public void Knockback(float worldDx)
        {
            _knockLeft += worldDx;
            _knockFramesLeft = Balance.KnockbackFrames;
        }

        public void CancelKnockback() { _knockLeft = 0; _knockFramesLeft = 0; }

        /// <summary>One animation frame of root motion (call only on frames the stage actually advanced).</summary>
        public void FrameTick()
        {
            bool walked = false;
            float start = HomeX;
            if (_knockFramesLeft > 0)
            {
                float step = _knockLeft * (2f / (_knockFramesLeft + 1)); // ease-out: big first, small last
                HomeX += step; _knockLeft -= step; _knockFramesLeft--;
                if (_knockFramesLeft == 0) { HomeX += _knockLeft; _knockLeft = 0; }
            }
            else if (WalkTarget.HasValue && !Core.IsPlaying)
            {
                float before = HomeX;
                HomeX = Mathf.MoveTowards(HomeX, WalkTarget.Value, WalkSpeedPerFrame * (Hurts == Ringside.Sim.BodyPart.Leg ? Balance.LimpSpeed : 1f));
                walked = Mathf.Abs(HomeX - before) > 1e-4f;
            }
            HomeX = KeepInBounds(start, HomeX);
            if ((HomeX < MinX || HomeX > MaxX) && !Core.IsPlaying)
            {
                HomeX = Mathf.MoveTowards(HomeX, Mathf.Clamp(HomeX, MinX, MaxX), Balance.PixelWalkPxPerFrame / Balance.PixelPPU);
                walked = true;
            }
            _walking = walked;
            if (walked) _walkFrames++;
            _heldFrames++; _frames++;
            Pixel?.FrameTick();
        }

        public void Snap(float x, float y)
        {
            HomeX = x; BaseY = y; WalkTarget = null; _knockLeft = 0; _knockFramesLeft = 0; _walking = false;
            if (Core != null) Core.RootX = 0;
            Apply();
        }

        /// <summary>Copy pose + root into transforms.</summary>
        public void Apply()
        {
            if (Core == null) return;
            if (Pixel != null) { ApplyPixel(); return; }
            Core.WriteFinalPose(_final);
            // SPRITE SWAP POINT: a sprite rig consumes the same per-part pose here.
            Rig.ApplyPose(_final);
            transform.localPosition = new Vector3(HomeX + (Core.RootX + Core.ShakeOffset) * Facing * Scale, BaseY, 0f);
            transform.localScale = new Vector3(Facing * Scale, Scale, 1f);
        }

        /// <summary>World x of the feet including the lunge (pixel mode draws this, snapped).</summary>
        public float FeetX => HomeX + Core.RootX * Facing * Scale;

        void ApplyPixel()
        {
            transform.localScale = Vector3.one;
            // Whole pixels only: no sub-pixel jitter.
            transform.localPosition = new Vector3(PixelLayout.Snap(FeetX), PixelLayout.Snap(BaseY), 0f);
            int shake = Mathf.Clamp(Mathf.RoundToInt(Core.ShakeOffset * Balance.PixelDefenderShakePxPerUnit), -Balance.PixelDefenderShakeMaxPx, Balance.PixelDefenderShakeMaxPx);
            if (shake == 0 && Mathf.Abs(Core.ShakeOffset) > 1e-4f) shake = Core.ShakeOffset > 0 ? 1 : -1;
            string sprite = SpriteOverride;
            if (sprite == null)
            {
                string b = _walking && !Core.IsPlaying ? null : Core.DisplayPoseName;
                if (b != _lastBase) { _lastBase = b; _heldFrames = 0; }
                sprite = b == null ? PixelPoseMap.WalkFrame(_walkFrames) : PixelPoseMap.Animate(PixelPoseMap.SpriteFor(b), _heldFrames);
            }
            if (Depth == PixelDepth.Side) sprite = PixelPoseMap.Nursing(sprite, Hurts, SpriteOverride == null ? _walkFrames : _frames, SpriteOverride == null ? _heldFrames : _frames);
            sprite = PixelDirections.Directional(sprite, Depth);
            Pixel.SetVisible(Visible);
            if (Visible) Pixel.Show(sprite, Facing, LiftPx, shake, ShowShadow);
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
