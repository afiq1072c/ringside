using System;

namespace Ringside.Animation
{
    /// <summary>
    /// Fire Pro-style pose-to-pose animator for one wrestler. Pure C#, frame-stepped (60 fps frames).
    /// Plays a <see cref="MoveSequence"/>: each keyframe lerps every part from the pose it started at
    /// to the keyframe's pose with easing, so after a keyframe's frames the pose is 100% applied.
    /// Fires <see cref="Impact"/> exactly once per Play, on the sequence's hit frame.
    /// Juice on top of the base pose (see <see cref="WriteFinalPose"/>): torso squash on impact,
    /// stretch during windup keyframes, idle breathing. Never touches UnityEngine; the Unity
    /// PoseAnimator copies <see cref="WriteFinalPose"/> into transforms.
    /// </summary>
    public sealed class PoseAnimatorCore
    {
        PoseLibrary _lib;
        readonly Pose _base = new Pose("base");
        readonly Pose _from = new Pose("from");
        MoveSequence _seq;
        int _keyIndex, _keyFrame, _seqFrame, _hitFrame;
        bool _impactFired;
        float _keyRootStart, _keyT;
        float _squashAmp; int _squashLeft;
        long _frameCount;

        /// <summary>Fires once when the playing sequence reaches its hit frame.</summary>
        public event Action<PoseAnimatorCore> Impact;
        /// <summary>Fires when a sequence's last keyframe completes.</summary>
        public event Action<PoseAnimatorCore, MoveSequence> SequenceFinished;

        public string Id;
        public PoseLibrary Library { get => _lib; set => _lib = value ?? new PoseLibrary(); }
        public Pose BasePose => _base;
        public MoveSequence Current => _seq;
        public bool IsPlaying => _seq != null;
        /// <summary>Frames elapsed in the current sequence (1-based after the first Advance).</summary>
        public int SequenceFrame => _seqFrame;
        public bool ImpactFired => _impactFired;
        /// <summary>Accumulated forward travel from move lunges (rig units). The owner re-bases it to 0 when it moves the root.</summary>
        public float RootX { get; set; }
        public string HeldPoseName { get; private set; } = PoseNames.Idle;
        string _fromPoseName = PoseNames.Idle;
        float _keyEased;

        /// <summary>
        /// The pose name a single-sprite view should show now: the current keyframe's pose once its blend is
        /// at least half way (snap keys: immediately), else the pose it is blending from; the held pose when idle.
        /// </summary>
        public string DisplayPoseName
        {
            get
            {
                if (_seq == null) return HeldPoseName;
                return _keyEased >= 0.5f ? _seq.Keys[_keyIndex].PoseName : _fromPoseName;
            }
        }
        public long FrameCount => _frameCount;

        public PoseAnimatorCore(PoseLibrary lib, string id = "")
        {
            _lib = lib ?? new PoseLibrary();
            Id = id;
            SetPose(PoseNames.Idle);
        }

        /// <summary>Snap to a pose immediately (no blend), stopping any sequence.</summary>
        public void SetPose(string name)
        {
            _seq = null;
            _base.CopyFrom(_lib.Get(name));
            _from.CopyFrom(_base);
            HeldPoseName = name;
            _fromPoseName = name;
            _keyEased = 0f;
        }

        /// <summary>Blend to a pose over <paramref name="frames"/> frames.</summary>
        public void BlendTo(string name, int frames, EaseType ease = EaseType.EaseInOut) => Play(MoveSequence.Single(name, frames, ease));

        /// <summary>Start a sequence from the current pose. Restarting re-arms the impact.</summary>
        public void Play(MoveSequence seq)
        {
            if (seq == null || seq.Keys.Count == 0) return;
            _fromPoseName = DisplayPoseName;
            _keyEased = 0f;
            _seq = seq;
            _keyIndex = 0; _keyFrame = 0; _seqFrame = 0; _keyT = 0;
            _hitFrame = seq.HitFrame;
            _impactFired = false;
            _from.CopyFrom(_base);
            _keyRootStart = RootX;
        }

        /// <summary>Zero the travel so far without it coming back: the playing sequence's lunge carries on from here.
        /// (Setting <see cref="RootX"/> alone does not stick, the next frame works it out again from the keyframe.)</summary>
        public void HoldRoot() { _keyRootStart -= RootX; RootX = 0f; }

        public void Stop() { if (_seq != null) HeldPoseName = DisplayPoseName; _seq = null; _from.CopyFrom(_base); }

        /// <summary>Torso squash punch (scale x up, y down), decaying over Balance.SquashFrames.</summary>
        public void Squash(float amount)
        {
            _squashAmp = amount;
            _squashLeft = Balance.SquashFrames;
        }

        /// <summary>Advance one 60 fps frame. Hit-stop is handled by <see cref="AnimationStage"/> (it simply doesn't call this).</summary>
        int _shakeLeft, _shakeTotal; float _shakeAmp;
        /// <summary>Jitter this wrestler side to side for <paramref name="frames"/> frames (runs during hit-stop).</summary>
        public void Shake(int frames, float amplitude) { _shakeLeft = _shakeTotal = Math.Max(0, frames); _shakeAmp = amplitude; }
        /// <summary>Called every stage frame, hit-stop included.</summary>
        public void TickShake() { if (_shakeLeft > 0) _shakeLeft--; }
        /// <summary>Current horizontal shake offset (rig units): alternates every 2 frames, shrinking to 0.</summary>
        public float ShakeOffset => _shakeLeft <= 0 || _shakeTotal <= 0 ? 0f
            : _shakeAmp * _shakeLeft / _shakeTotal * (((_shakeLeft / 2) % 2 == 0) ? 1f : -1f);

        public void Advance()
        {
            _frameCount++;
            if (_squashLeft > 0) _squashLeft--;
            if (_seq == null) return;

            var seq = _seq;
            var key = seq.Keys[_keyIndex];
            _keyFrame++; _seqFrame++;
            _keyT = Math.Min(1f, (float)_keyFrame / key.Frames);
            float t = Easing.Apply(key.Ease, _keyT);
            _keyEased = t;
            _base.SetLerp(_from, _lib.Get(key.PoseName), t);
            RootX = _keyRootStart + key.Lunge * Easing.Apply(EaseType.EaseOut, _keyT); // travel stays smooth even when the pose snaps

            if (!_impactFired && _hitFrame > 0 && _seqFrame >= _hitFrame)
            {
                _impactFired = true;
                Impact?.Invoke(this);
                if (_seq != seq) return; // a handler started another sequence
            }

            if (_keyFrame >= key.Frames)
            {
                _from.CopyFrom(_base);
                _keyRootStart = RootX;
                _fromPoseName = key.PoseName;
                _keyIndex++; _keyFrame = 0; _keyT = 0; _keyEased = 0f;
                if (_keyIndex >= seq.Keys.Count)
                {
                    HeldPoseName = key.PoseName;
                    _seq = null;
                    SequenceFinished?.Invoke(this, seq);
                }
            }
        }

        /// <summary>Current torso scale multipliers from squash/stretch/breathing (1,1 = none).</summary>
        public void TorsoJuice(out float sx, out float sy)
        {
            sx = 1f; sy = 1f;
            if (_squashLeft > 0)
            {
                float s = _squashAmp * _squashLeft / Balance.SquashFrames;
                sx *= 1f + s; sy *= 1f - s;
            }
            if (_seq != null && _seq.Keys[_keyIndex].Stretch)
            {
                float k = Balance.StretchAmount * _keyT;
                sx *= 1f - k; sy *= 1f + k;
            }
            float b = Balance.IdleBreathAmount * (float)Math.Sin(2.0 * Math.PI * _frameCount / Balance.IdleBreathPeriodFrames);
            sy *= 1f + b;
        }

        /// <summary>
        /// Base pose + juice. The torso's scale changes and the head/arms ride on the squashed torso
        /// (their joint height above the pelvis scales with the torso), so the body stays connected.
        /// </summary>
        public void WriteFinalPose(Pose output)
        {
            output.CopyFrom(_base);
            TorsoJuice(out float jx, out float jy);
            var torso = output[PartId.Torso];
            torso.SX *= jx; torso.SY *= jy;
            output[PartId.Torso] = torso;
            if (Math.Abs(jy - 1f) > 1e-6f)
            {
                RideTorso(output, PartId.Head, torso, jy);
                RideTorso(output, PartId.ArmL, torso, jy);
                RideTorso(output, PartId.ArmR, torso, jy);
            }
        }

        static void RideTorso(Pose p, PartId id, PartPose torso, float factor)
        {
            // Stretch the joint's offset from the pelvis along the torso's own up axis.
            double r = torso.Rot * Math.PI / 180.0;
            float ux = (float)-Math.Sin(r), uy = (float)Math.Cos(r);
            var part = p[id];
            float dx = part.X - torso.X, dy = part.Y - torso.Y;
            float along = dx * ux + dy * uy;
            part.X += ux * along * (factor - 1f);
            part.Y += uy * along * (factor - 1f);
            p[id] = part;
        }
    }
}
