using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Presentation.Art;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// World-space impact juice, pooled and Update-driven: comic star burst + radiating speed spikes on a hit,
    /// sweat drops flying off the defender's head, dust puffs on slams and landings. Uses the procedural
    /// cartoon sprites (falls back to flat rects/circles when cartoon art is off).
    /// SPRITE SWAP POINT: the four FX sprites come from SpriteFactory (StarBurst, SpeedSpike, SweatDrop, DustPuff).
    /// </summary>
    public sealed class ImpactFx : MonoBehaviour
    {
        enum Kind { Line, Burst, Particle }

        sealed class Fx
        {
            public SpriteRenderer Sr;
            public Kind Kind;
            public Vector3 Pos, Vel, Dir;
            public float Gravity, Rot, RotVel, Length, Width, ScaleFrom, ScaleTo, Age, Life, Drag;
            public Color Color;
        }

        readonly List<Fx> _live = new List<Fx>();
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        const int SortingOrder = 900;

        static bool Cartoon => SpriteFactory.Enabled;

        /// <summary>Hit: radiating speed lines + a spinning star burst at <paramref name="at"/>.</summary>
        public void SpeedLines(Vector3 at, float strength, Color tint)
        {
            int n = Mathf.RoundToInt(Balance.SpeedLineCount * Mathf.Clamp(strength, 0.4f, 1.6f));
            for (int i = 0; i < n; i++)
            {
                float ang = (i + Random.value * 0.6f) / n * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0);
                Spawn(new Fx
                {
                    Kind = Kind.Line,
                    Pos = at + dir * (0.45f + Random.value * 0.3f), Dir = dir,
                    Length = Balance.SpeedLineLength * (0.5f + Random.value * 0.7f) * strength,
                    Width = (Cartoon ? Balance.ArtSpeedLineWidth : 0.07f) * (0.7f + 0.4f * strength),
                    Life = Balance.SpeedLineSeconds * (0.8f + Random.value * 0.5f),
                    Color = i % 3 == 0 ? tint : Color.white,
                }, Cartoon ? SpriteFactory.SpeedSpike : PrimitiveSprites.Square, SortingOrder);
            }
            bool gold = tint.r > 0.9f && tint.g > 0.7f && tint.b < 0.4f;
            var burstColor = Cartoon ? ArtColor(gold ? Balance.ArtStarBurstFinisherColor : Balance.ArtStarBurstColor) : new Color(1f, 0.95f, 0.6f);
            float size = (Cartoon ? Balance.ArtStarBurstSize : 1.4f) * strength;
            Spawn(new Fx
            {
                Kind = Kind.Burst, Pos = at, ScaleFrom = size * 0.35f, ScaleTo = size,
                Rot = Random.Range(0f, 360f), RotVel = Balance.ArtStarBurstSpin * (Random.value < 0.5f ? -1f : 1f),
                Life = Balance.SpeedLineSeconds * 1.4f, Color = burstColor,
            }, Cartoon ? SpriteFactory.StarBurst : PrimitiveSprites.Circle, SortingOrder - 1);
        }

        /// <summary>Sweat flying off a head that just got hit, away from the attacker (<paramref name="awayDir"/> = +1 right).</summary>
        public void Sweat(Vector3 head, int awayDir, float strength = 1f)
        {
            if (!Cartoon) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(Balance.ArtSweatDrops * Mathf.Clamp(strength, 0.6f, 1.8f)));
            for (int i = 0; i < n; i++)
            {
                var v = new Vector3(awayDir * Random.Range(1.2f, 2.8f), Random.Range(2.0f, 3.6f), 0f) * Mathf.Clamp(strength, 0.7f, 1.4f);
                Spawn(new Fx
                {
                    Kind = Kind.Particle, Pos = head + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0f, 0.25f), 0f), Vel = v,
                    Gravity = 11f, ScaleFrom = Random.Range(0.8f, 1.15f), ScaleTo = 0.6f,
                    Rot = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90f, Life = Balance.ArtSweatSeconds * Random.Range(0.8f, 1.2f), Color = Color.white,
                }, SpriteFactory.SweatDrop, SortingOrder + 2);
            }
        }

        /// <summary>Dust kicked up at floor level (slams, bumps, landings). <paramref name="tint"/> follows the floor.</summary>
        public void Dust(Vector3 feet, float strength, Color tint)
        {
            int n = strength >= 1f ? Balance.ArtDustPuffsHeavy : Balance.ArtDustPuffs;
            for (int i = 0; i < n; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float sp = Random.Range(0.8f, 2.4f) * Mathf.Clamp(strength, 0.6f, 1.5f);
                Spawn(new Fx
                {
                    Kind = Kind.Particle, Pos = feet + new Vector3(side * Random.Range(0.1f, 0.6f), 0.05f, 0f),
                    Vel = new Vector3(side * sp, Random.Range(0.2f, 0.9f), 0f), Drag = 3.5f,
                    ScaleFrom = Balance.ArtDustSize * 0.45f * strength, ScaleTo = Balance.ArtDustSize * Random.Range(0.9f, 1.3f) * Mathf.Max(0.7f, strength),
                    Rot = Random.Range(-15f, 15f), RotVel = side * Random.Range(-40f, 40f),
                    Life = Balance.ArtDustSeconds * Random.Range(0.8f, 1.25f), Color = tint,
                }, Cartoon ? SpriteFactory.DustPuff : PrimitiveSprites.Circle, SortingOrder - 5);
            }
        }

        static Color ArtColor(float[] c) => c != null && c.Length >= 3 ? new Color(c[0], c[1], c[2], 1f) : Color.white;

        void Spawn(Fx fx, Sprite sprite, int order)
        {
            fx.Sr = _pool.Count > 0 ? _pool.Pop() : PrimitiveSprites.Make(transform, "fx", Vector2.zero, Vector2.one, Color.white, order, false);
            fx.Sr.sprite = sprite;
            fx.Sr.sortingOrder = order;
            fx.Sr.gameObject.SetActive(true);
            _live.Add(fx);
            Place(fx, 0f, 0f);
        }

        void Place(Fx fx, float t, float dt)
        {
            var tr = fx.Sr.transform;
            float a = 1f - t;
            switch (fx.Kind)
            {
                case Kind.Burst:
                {
                    float s = Mathf.Lerp(fx.ScaleFrom, fx.ScaleTo, Tween.EaseOut(Mathf.Min(1f, t * 2.2f)));
                    if (t > 0.6f) s *= Mathf.Lerp(1f, 0.6f, (t - 0.6f) / 0.4f);
                    fx.Rot += fx.RotVel * dt;
                    tr.position = fx.Pos;
                    tr.localScale = new Vector3(s, s, 1);
                    tr.rotation = Quaternion.Euler(0, 0, fx.Rot);
                    a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                    break;
                }
                case Kind.Line:
                {
                    float len = fx.Length * Tween.EaseOut(Mathf.Min(1f, t * 1.6f));
                    if (Cartoon)
                    {
                        // Spike sprite: pivot at its base, 1 unit long; it shoots outward and thins out.
                        tr.position = fx.Pos + fx.Dir * (t * 0.6f);
                        tr.rotation = Quaternion.FromToRotation(Vector3.right, fx.Dir);
                        tr.localScale = new Vector3(Mathf.Max(0.01f, len), fx.Width * a, 1);
                    }
                    else
                    {
                        tr.position = fx.Pos + fx.Dir * (len * 0.5f + t * 0.4f);
                        tr.rotation = Quaternion.FromToRotation(Vector3.right, fx.Dir);
                        tr.localScale = new Vector3(Mathf.Max(0.01f, len), fx.Width * a, 1);
                    }
                    break;
                }
                default:
                {
                    if (dt > 0f)
                    {
                        fx.Vel.y -= fx.Gravity * dt;
                        if (fx.Drag > 0f) fx.Vel *= Mathf.Exp(-fx.Drag * dt);
                        fx.Pos += fx.Vel * dt;
                        fx.Rot += fx.RotVel * dt;
                    }
                    float s = Mathf.Lerp(fx.ScaleFrom, fx.ScaleTo, Tween.EaseOut(t));
                    tr.position = fx.Pos;
                    tr.rotation = Quaternion.Euler(0, 0, fx.Rot);
                    tr.localScale = new Vector3(s, s, 1);
                    a = t < 0.5f ? 1f : 1f - (t - 0.5f) / 0.5f;
                    break;
                }
            }
            var c = fx.Color; c.a = a * fx.Color.a;
            fx.Sr.color = c;
        }

        void Update()
        {
            float dt = Time.deltaTime;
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
                Place(fx, t, dt);
            }
        }
    }
}
