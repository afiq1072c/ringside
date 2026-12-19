using System.Collections.Generic;
using Ringside.Animation;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>World-space impact juice: radiating speed lines + an impact star burst. Pooled rects, Update-driven.</summary>
    public sealed class ImpactFx : MonoBehaviour
    {
        sealed class Fx { public SpriteRenderer Sr; public Vector3 From, Dir; public float Length, Width, Age, Life; public bool Burst; public Color Color; }

        readonly List<Fx> _live = new List<Fx>();
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        const int SortingOrder = 900;

        public void SpeedLines(Vector3 at, float strength, Color tint)
        {
            int n = Mathf.RoundToInt(Balance.SpeedLineCount * Mathf.Clamp(strength, 0.4f, 1.6f));
            for (int i = 0; i < n; i++)
            {
                float ang = (i + Random.value * 0.6f) / n * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0);
                Spawn(new Fx
                {
                    From = at + dir * (0.35f + Random.value * 0.3f), Dir = dir,
                    Length = Balance.SpeedLineLength * (0.5f + Random.value * 0.7f) * strength,
                    Width = 0.07f + 0.05f * strength, Life = Balance.SpeedLineSeconds * (0.8f + Random.value * 0.5f),
                    Color = i % 3 == 0 ? tint : Color.white,
                }, false);
            }
            Spawn(new Fx { From = at, Dir = Vector3.right, Length = 1.4f * strength, Width = 1.4f * strength, Life = Balance.SpeedLineSeconds, Color = new Color(1f, 0.95f, 0.6f) }, true);
        }

        void Spawn(Fx fx, bool burst)
        {
            fx.Burst = burst;
            fx.Sr = _pool.Count > 0 ? _pool.Pop() : PrimitiveSprites.Make(transform, "fx", Vector2.zero, Vector2.one, Color.white, SortingOrder, false);
            fx.Sr.sprite = burst ? PrimitiveSprites.Circle : PrimitiveSprites.Square;
            fx.Sr.sortingOrder = burst ? SortingOrder - 1 : SortingOrder;
            fx.Sr.gameObject.SetActive(true);
            _live.Add(fx);
            Place(fx, 0f);
        }

        void Place(Fx fx, float t)
        {
            var tr = fx.Sr.transform;
            float a = 1f - t;
            if (fx.Burst)
            {
                float s = fx.Length * Mathf.Lerp(0.3f, 1.2f, Tween.EaseOut(t));
                tr.position = fx.From;
                tr.localScale = new Vector3(s, s, 1);
                tr.rotation = Quaternion.identity;
            }
            else
            {
                float len = fx.Length * Tween.EaseOut(Mathf.Min(1f, t * 1.6f));
                tr.position = fx.From + fx.Dir * (len * 0.5f + t * 0.4f);
                tr.rotation = Quaternion.FromToRotation(Vector3.right, fx.Dir);
                tr.localScale = new Vector3(Mathf.Max(0.01f, len), fx.Width * a, 1);
            }
            var c = fx.Color; c.a = a * (fx.Burst ? 0.8f : 1f);
            fx.Sr.color = c;
        }

        void Update()
        {
            float dt = MatchTime.DeltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var fx = _live[i];
                fx.Age += dt;
                float t = fx.Age / fx.Life;
                if (t >= 1f)
                {
                    fx.Sr.gameObject.SetActive(false);
                    _pool.Push(fx.Sr);
                    _live.RemoveAt(i);
                    continue;
                }
                Place(fx, t);
            }
        }
    }
}
