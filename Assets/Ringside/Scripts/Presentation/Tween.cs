using System;
using System.Collections.Generic;
using UnityEngine;
#if RINGSIDE_DOTWEEN
using DG.Tweening;
#endif

namespace Ringside.Presentation
{
    /// <summary>
    /// Tiny tween helper for CAMERA and UI only (never wrestler bodies: those are pose-driven).
    /// Uses DOTween when the RINGSIDE_DOTWEEN define is set, otherwise a built-in Update loop.
    /// </summary>
    public sealed class Tween : MonoBehaviour
    {
        sealed class Job { public float Duration, Time; public Action<float> OnUpdate; public Action OnDone; public bool Unscaled; public object Owner; }

        static Tween _runner;
        readonly List<Job> _jobs = new List<Job>();

        static Tween Runner
        {
            get
            {
                if (_runner == null)
                {
                    var go = new GameObject("RingsideTweens");
                    _runner = go.AddComponent<Tween>();
                }
                return _runner;
            }
        }

        /// <summary>Calls onUpdate(t) with t going 0..1 over duration seconds, then onDone. Owner lets you cancel.</summary>
        public static void Value(float duration, Action<float> onUpdate, Action onDone = null, object owner = null, bool unscaled = true)
        {
#if RINGSIDE_DOTWEEN
            var t = DOVirtual.Float(0f, 1f, Mathf.Max(0.0001f, duration), v => onUpdate?.Invoke(v)).SetEase(Ease.Linear).SetUpdate(unscaled);
            if (owner != null) t.SetId(owner);
            if (onDone != null) t.OnComplete(() => onDone());
#else
            Runner._jobs.Add(new Job { Duration = Mathf.Max(0.0001f, duration), OnUpdate = onUpdate, OnDone = onDone, Unscaled = unscaled, Owner = owner });
            onUpdate?.Invoke(0f);
#endif
        }

        public static void Kill(object owner)
        {
            if (owner == null) return;
#if RINGSIDE_DOTWEEN
            DOTween.Kill(owner);
#else
            if (_runner != null) _runner._jobs.RemoveAll(j => j.Owner == owner);
#endif
        }

        public static float EaseOutBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1f; float u = t - 1f; return 1f + c3 * u * u * u + c1 * u * u; }
        public static float EaseOut(float t) { float u = 1f - t; return 1f - u * u * u; }

        void Update()
        {
            for (int i = 0; i < _jobs.Count; i++)
            {
                var j = _jobs[i];
                j.Time += j.Unscaled ? UnityEngine.Time.unscaledDeltaTime : UnityEngine.Time.deltaTime;
                float t = Mathf.Clamp01(j.Time / j.Duration);
                try { j.OnUpdate?.Invoke(t); } catch (Exception e) { Debug.LogException(e); }
                if (t >= 1f)
                {
                    _jobs.RemoveAt(i--);
                    try { j.OnDone?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                }
            }
        }
    }
}
