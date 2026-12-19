using System.Collections.Generic;
using Ringside;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>Composes one 480x270 frame the way the Unity scene layers it (background, crowd, ring back, wrestlers, ring front, fx).</summary>
    sealed class Scene
    {
        public struct Actor { public PixelCanvas Sprite; public float Sx, Sy; public bool Flip; public bool Shadow; public float ShadowY; public int Order; }
        public PixelArenaLayers Arena;
        public int CrowdFrame, CamX, CamY;
        public Rgba? TitantronTint;
        public readonly List<Actor> Actors = new List<Actor>();
        public readonly List<Actor> Fx = new List<Actor>();
        static readonly PixelCanvas ShadowSprite = PixelWrestlerPainter.Shadow();

        static PixelCanvas Tint(PixelCanvas src, Rgba t)
        {
            var o = new PixelCanvas(src.Width, src.Height);
            for (int i = 0; i < src.Pixels.Length; i++)
            {
                var p = src.Pixels[i]; if (p.A == 0) continue;
                o.Pixels[i] = new Rgba((byte)(p.R * t.R / 255), (byte)(p.G * t.G / 255), (byte)(p.B * t.B / 255), p.A);
            }
            return o;
        }

        public PixelCanvas Render()
        {
            int mx = Balance.PixelArenaMarginX, my = Balance.PixelArenaMarginY;
            var c = new PixelCanvas(Arena.Width, Arena.Height);
            c.Clear(Arena.Sky);
            c.Draw(Arena.Background, 0, 0);
            if (Arena.Titantron != null) c.Draw(Tint(Arena.Titantron, TitantronTint ?? Rgba.Hex(0x9C1420)), 0, 0);
            c.Draw(Arena.Crowd[CrowdFrame % Arena.Crowd.Length], 0, 0);
            c.Draw(Arena.RingBack, 0, 0);
            foreach (var a in Actors) if (a.Shadow) c.Draw(ShadowSprite, (int)a.Sx - 11 + mx, (int)(a.ShadowY == 0 ? a.Sy : a.ShadowY) - 3 + my);
            var sorted = new List<Actor>(Actors); sorted.Sort((p, q) => p.Order.CompareTo(q.Order));
            foreach (var a in sorted)
            {
                int left = (int)a.Sx - 32, top = (int)a.Sy - (Balance.PixelCellFootRow + 1);
                c.Draw(a.Sprite, left + mx, top + my, a.Flip);
            }
            c.Draw(Arena.RingFront, 0, 0);
            c.Draw(Arena.Lights, 0, 0);
            foreach (var f in Fx) c.Draw(f.Sprite, (int)f.Sx - f.Sprite.Width / 2 + mx, (int)f.Sy - f.Sprite.Height / 2 + my, f.Flip);
            return c.Crop(mx + CamX, my + CamY, Balance.PixelRefWidth, Balance.PixelRefHeight);
        }
    }
}
