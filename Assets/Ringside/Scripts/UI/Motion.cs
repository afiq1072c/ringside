using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>A running schedule-driven tween. Complete() jumps to the end state (and runs its callback once); Kill() just stops.</summary>
    public sealed class Tween
    {
        internal IVisualElementScheduledItem Item;
        internal Action<float> Apply;
        internal Action OnDone;
        public bool Done { get; private set; }

        public void Complete()
        {
            if (Done) return;
            Done = true;
            Item?.Pause();
            try { Apply?.Invoke(1f); } catch (Exception e) { Debug.LogException(e); }
            var d = OnDone; OnDone = null;
            try { d?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
        }

        public void Kill()
        {
            Done = true;
            Item?.Pause();
            OnDone = null;
        }
    }

    /// <summary>
    /// Manager-UI motion: tiny tween engine on VisualElement.schedule (runs in real time, ignores Time.timeScale),
    /// easing curves and ready-made effects (fade/slide in, floaters, bursts, shake, count-up, confetti).
    /// Every effect ends in its final, fully visible state; with Settings "Reduce motion" they all jump there at once.
    /// </summary>
    public static class Motion
    {
        public static bool Reduced
        {
            get
            {
                var g = GameRoot.Instance;
                return g != null && g.Settings != null && g.Settings.ReduceMotion;
            }
        }

        // ------------------------------------------------------------------ input lock (no double clicks mid-transition)

        static float _lockUntil;

        public static void LockInput(float ms)
        {
            if (Reduced) return;
            _lockUntil = Mathf.Max(_lockUntil, Time.realtimeSinceStartup + ms / 1000f);
        }

        /// <summary>
        /// True during a screen/modal transition. A lock can never outlast its longest legal length: with domain reload
        /// off, the static survives between Play sessions while the clock restarts, which would otherwise freeze every button.
        /// </summary>
        public static bool InputLocked
        {
            get
            {
                float now = Time.realtimeSinceStartup;
                if (_lockUntil - now > Balance.UiInputLockMaxSeconds) _lockUntil = 0f;
                return now < _lockUntil;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _lockUntil = 0f; }

        // ------------------------------------------------------------------ easing

        public static float Linear(float t) => t;
        public static float OutCubic(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float InCubic(float t) => t * t * t;
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        // ------------------------------------------------------------------ the tween

        /// <summary>Animate apply(eased 0..1) over ms on host's scheduler. apply(0) runs right away (initial state).</summary>
        public static Tween Run(VisualElement host, float ms, Action<float> apply, Action done = null, Func<float, float> ease = null, float delayMs = 0f)
        {
            var tw = new Tween { Apply = apply, OnDone = done };
            if (host == null || ms <= 0f || Reduced) { tw.Complete(); return tw; }
            ease = ease ?? OutCubic;
            try { apply(ease(0f)); } catch (Exception e) { Debug.LogException(e); }
            float start = Time.realtimeSinceStartup + delayMs / 1000f;
            tw.Item = host.schedule.Execute(() =>
            {
                if (tw.Done) return;
                float t = (Time.realtimeSinceStartup - start) * 1000f / ms;
                if (t < 0f) return;
                if (t >= 1f) { tw.Complete(); return; }
                try { apply(ease(t)); } catch (Exception e) { Debug.LogException(e); tw.Complete(); }
            }).Every(0);
            return tw;
        }

        // ------------------------------------------------------------------ ready-made effects

        public static void SetTranslate(VisualElement e, float x, float y) => e.style.translate = new Translate(x, y);
        public static void SetScale(VisualElement e, float s) => e.style.scale = new Scale(new Vector3(s, s, 1f));
        public static void SetScale(VisualElement e, float x, float y) => e.style.scale = new Scale(new Vector3(x, y, 1f));

        /// <summary>Fade in while sliding from (dx, dy) to rest.</summary>
        public static Tween FadeSlideIn(VisualElement e, float dx, float dy, float ms, float delayMs = 0f, Action done = null, Func<float, float> ease = null)
        {
            return Run(e, ms, t =>
            {
                e.style.opacity = t;
                SetTranslate(e, dx * (1f - t), dy * (1f - t));
            }, () => { e.style.opacity = 1f; SetTranslate(e, 0, 0); done?.Invoke(); }, ease ?? OutCubic, delayMs);
        }

        /// <summary>Scale "pop": overshoot from `from` to 1.</summary>
        public static Tween Pop(VisualElement e, float from = 0.6f, float ms = 360f, float delayMs = 0f)
        {
            return Run(e, ms, t =>
            {
                float s = Mathf.LerpUnclamped(from, 1f, t);
                SetScale(e, s);
                e.style.opacity = Mathf.Clamp01(t * 3f);
            }, () => { SetScale(e, 1f); e.style.opacity = 1f; }, OutBack, delayMs);
        }

        /// <summary>Decaying random shake (translate). Ends at rest.</summary>
        public static Tween Shake(VisualElement e, float ms, float px)
        {
            var rng = new System.Random(e.GetHashCode());
            return Run(e, ms, t =>
            {
                float a = px * (1f - t);
                SetTranslate(e, (float)(rng.NextDouble() * 2 - 1) * a, (float)(rng.NextDouble() * 2 - 1) * a);
            }, () => SetTranslate(e, 0, 0), Linear);
        }

        /// <summary>Count a label from a to b (format gets the current integer).</summary>
        public static Tween Count(Label l, int from, int to, float ms, Func<int, string> format, float delayMs = 0f)
        {
            format = format ?? (v => v.ToString());
            return Run(l, ms, t => l.text = format(Mathf.RoundToInt(Mathf.Lerp(from, to, t))), () => l.text = format(to), OutCubic, delayMs);
        }

        /// <summary>A label that floats up from a world-space point and fades (e.g. "+$120", "+3 POWER").</summary>
        public static void Floater(VisualElement layer, Vector2 worldPoint, string text, Color color, int size = 26, float delayMs = 0f)
        {
            if (layer == null || layer.panel == null || Reduced) return;
            var l = UiKit.Text(text, size, color, true);
            UiKit.UseFont(l, UiKit.FontRole.Display);
            l.style.fontSize = Mathf.RoundToInt(size * Balance.UiDisplayFontScale);
            l.style.position = Position.Absolute;
            l.style.unityTextOutlineColor = UiKit.Ink;
            l.style.unityTextOutlineWidth = 1.5f;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.pickingMode = PickingMode.Ignore;
            var p = layer.WorldToLocal(worldPoint);
            l.style.left = p.x - 130; l.style.top = p.y - size;
            l.style.width = 260;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.opacity = 0;
            layer.Add(l);
            Run(l, Balance.UiFloaterMs, t =>
            {
                SetTranslate(l, 0, -Balance.UiFloaterRisePx * OutCubic(t));
                l.style.opacity = t < 0.15f ? t / 0.15f : t > 0.65f ? 1f - (t - 0.65f) / 0.35f : 1f;
                float s = t < 0.15f ? Mathf.Lerp(0.6f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.15f) / 0.2f));
                SetScale(l, s);
            }, () => l.RemoveFromHierarchy(), Linear, delayMs);
        }

        /// <summary>Little burst of particles + a flash ring at a world-space point.</summary>
        public static void Burst(VisualElement layer, Vector2 worldPoint, Color color, int count = -1, float delayMs = 0f)
        {
            if (layer == null || layer.panel == null || Reduced) return;
            if (count < 0) count = Balance.UiBurstParticles;
            var p = layer.WorldToLocal(worldPoint);
            var rng = new System.Random(Environment.TickCount);

            var ring = new VisualElement { pickingMode = PickingMode.Ignore };
            ring.style.position = Position.Absolute;
            ring.style.left = p.x - 30; ring.style.top = p.y - 30; ring.style.width = 60; ring.style.height = 60;
            UiKit.Border(ring, 5, Color.white);
            UiKit.Radius(ring, 30);
            layer.Add(ring);
            Run(ring, 420f, t => { SetScale(ring, Mathf.Lerp(0.2f, 1.8f, t)); ring.style.opacity = 1f - t; }, () => ring.RemoveFromHierarchy(), OutCubic, delayMs);

            for (int i = 0; i < count; i++)
            {
                var d = new VisualElement { pickingMode = PickingMode.Ignore };
                float sz = 6 + (float)rng.NextDouble() * 7;
                d.style.position = Position.Absolute;
                d.style.left = p.x - sz / 2; d.style.top = p.y - sz / 2; d.style.width = sz; d.style.height = sz;
                d.style.backgroundColor = i % 3 == 0 ? Color.white : i % 3 == 1 ? color : UiKit.Yellow;
                UiKit.Radius(d, i % 2 == 0 ? sz / 2 : 1);
                d.style.rotate = new Rotate(45);
                layer.Add(d);
                float ang = (float)(i / (double)count * Math.PI * 2 + rng.NextDouble() * 0.4);
                float dist = 50 + (float)rng.NextDouble() * 50;
                float dx = Mathf.Cos(ang) * dist, dy = Mathf.Sin(ang) * dist;
                Run(d, 520f + (float)rng.NextDouble() * 200f, t =>
                {
                    SetTranslate(d, dx * t, dy * t + 30f * t * t);
                    d.style.opacity = 1f - t;
                }, () => d.RemoveFromHierarchy(), OutCubic, delayMs);
            }
        }

        /// <summary>Confetti rain over a full-screen layer: one scheduler drives every piece; removes itself when done.</summary>
        public static void Confetti(VisualElement layer, int pieces, float seconds)
        {
            if (layer == null || Reduced) return;
            var host = UiKit.Fill(new VisualElement { name = "Confetti", pickingMode = PickingMode.Ignore });
            host.style.overflow = Overflow.Hidden;
            layer.Add(host);
            Color[] colors = { UiKit.Yellow, UiKit.Red, UiKit.Blue, UiKit.Green, UiKit.Paper, UiKit.Orange, UiKit.Purple, UiKit.Teal };
            var rng = new System.Random(Environment.TickCount);
            var bits = new List<(VisualElement e, float x, float vy, float sway, float phase, float spin, float delay)>();
            for (int i = 0; i < pieces; i++)
            {
                var e = new VisualElement { pickingMode = PickingMode.Ignore };
                e.style.position = Position.Absolute;
                e.style.width = 7 + (float)rng.NextDouble() * 6;
                e.style.height = 11 + (float)rng.NextDouble() * 9;
                e.style.backgroundColor = colors[i % colors.Length];
                UiKit.Radius(e, 2);
                e.style.left = Length.Percent((float)rng.NextDouble() * 100f);
                e.style.top = -30;
                host.Add(e);
                bits.Add((e, 0, 260f + (float)rng.NextDouble() * 320f, 20f + (float)rng.NextDouble() * 40f,
                          (float)rng.NextDouble() * 6.28f, -400f + (float)rng.NextDouble() * 800f, (float)rng.NextDouble() * 0.9f));
            }
            Run(host, seconds * 1000f, t =>
            {
                float time = t * seconds;
                foreach (var b in bits)
                {
                    float lt = Mathf.Max(0, time - b.delay);
                    b.e.style.translate = new Translate(Mathf.Sin(lt * 3f + b.phase) * b.sway, lt * b.vy);
                    b.e.style.rotate = new Rotate(b.spin * lt);
                    b.e.style.opacity = t > 0.8f ? (1f - t) / 0.2f : 1f;
                }
            }, () => host.RemoveFromHierarchy(), Linear);
        }

        /// <summary>Stagger the children of a container in: each fades + rises, one after the other.</summary>
        public static void Stagger(VisualElement container)
        {
            if (container == null || Reduced) return;
            int i = 0;
            foreach (var child in container.Children())
            {
                if (i >= Balance.UiStaggerMaxItems) break;
                FadeSlideIn(child, 0, Balance.UiStaggerRisePx, Balance.UiStaggerMs, i * Balance.UiStaggerStepMs);
                i++;
            }
        }

        /// <summary>A bar fill (Length percent) animating from a to b (0..1).</summary>
        public static Tween FillBar(VisualElement fill, float from01, float to01, float ms, float delayMs = 0f)
        {
            return Run(fill, ms, t => fill.style.width = Length.Percent(Mathf.Clamp01(Mathf.Lerp(from01, to01, t)) * 100f),
                () => fill.style.width = Length.Percent(Mathf.Clamp01(to01) * 100f), OutCubic, delayMs);
        }
    }
}
