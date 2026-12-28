using System.Collections.Generic;
using Ringside;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>Composes one 480x270 frame the way the Unity scene layers it (background, crowd, ring back, wrestlers, ring front, fx).</summary>
    sealed class Scene
    {
        public struct Actor { public PixelCanvas Sprite; public float Sx, Sy; public bool Flip; public bool Shadow; public float ShadowY; public int Order; public bool Front; }
        public PixelArenaLayers Arena;
        public int CrowdFrame, CamX, CamY, BarricadeDy, RefCount;
        public Rgba? TitantronTint;
        /// <summary>How bright the hall is (1 = as painted).</summary>
        public float House = 1f;
        /// <summary>Rope contacts this frame (null = leave the ropes as painted).</summary>
        public List<RopeFlex> Ropes;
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

        /// <summary>The dark hall's layers never change during a film: each is made once.</summary>
        static readonly Dictionary<(PixelCanvas Of, int What), PixelCanvas> Dimmed = new Dictionary<(PixelCanvas Of, int What), PixelCanvas>();

        PixelCanvas Dim(PixelCanvas src) => House >= 1f ? src : Dim(src, House);

        static PixelCanvas Dim(PixelCanvas src, float light)
        {
            var key = (src, (int)(light * 255f));
            return Dimmed.TryGetValue(key, out var c) ? c : Dimmed[key] = Tint(src, PixelArenaPainter.HouseTint(light));
        }

        PixelCanvas Shade()
        {
            var key = (Arena.RingBack, -10);
            return Dimmed.TryGetValue(key, out var c) ? c : Dimmed[key] = PixelArenaPainter.RingShade(Arena);
        }

        PixelCanvas PhonesNow()
        {
            var key = (Arena.Crowd[0], -1 - CrowdFrame % 2);
            return Dimmed.TryGetValue(key, out var c) ? c : Dimmed[key] = PixelArenaPainter.Phones(Arena, CrowdFrame % 2);
        }

        /// <summary>The whole arena art with everyone in it (the camera then shows part of it).</summary>
        public PixelCanvas RenderArena()
        {
            int mx = Balance.PixelArenaMarginX, my = Balance.PixelArenaMarginY;
            var c = new PixelCanvas(Arena.Width, Arena.Height);
            c.Clear(Arena.Sky);
            c.Draw(Dim(Arena.Background), 0, 0);
            if (Arena.Titantron != null) c.Draw(Tint(Arena.Titantron, TitantronTint ?? Rgba.Hex(0x9C1420)), 0, 0);
            c.Draw(Dim(Arena.Crowd[CrowdFrame % Arena.Crowd.Length]), 0, 0);
            if (House < 1f) c.Draw(PhonesNow(), 0, 0);
            c.Draw(Arena.RingBack, 0, 0);
            if (House < 1f) c.Draw(Shade(), 0, 0);
            if (Ropes != null) PixelArenaPainter.PaintRopes(Arena, Ropes);
            int rx = PixelRopes.OriginX + mx, ry = PixelRopes.OriginY + my;
            c.Draw(Arena.RopesBack, rx, ry);
            foreach (var a in Actors) if (a.Shadow) c.Draw(ShadowSprite, (int)a.Sx - 11 + mx, (int)(a.ShadowY == 0 ? a.Sy : a.ShadowY) - 3 + my);
            var sorted = new List<Actor>(Actors); sorted.Sort((p, q) => p.Order.CompareTo(q.Order));
            void DrawActors(bool front)
            {
                foreach (var a in sorted)
                {
                    if (a.Front != front) continue;
                    // Feet origin of the canvas (painted cells: column 32, the foot row; baked frames carry their own).
                    int left = (int)a.Sx - (a.Flip ? a.Sprite.Width - a.Sprite.OriginX : a.Sprite.OriginX), top = (int)a.Sy - (a.Sprite.OriginY + 1);
                    c.Draw(a.Sprite, left + mx, top + my, a.Flip);
                }
            }
            DrawActors(false);
            c.Draw(Arena.RopesFront, rx, ry);
            c.Draw(House < 1f ? Dim(Arena.RingFront, Balance.RingFrontDown) : Arena.RingFront, 0, 0);
            DrawActors(true); // outside the front ropes (floor, apron, mid-dive)
            if (Arena.Barricade != null) c.Draw(Dim(Arena.Barricade), 0, -BarricadeDy);
            c.Draw(Arena.Lights, 0, 0);
            foreach (var f in Fx) c.Draw(f.Sprite, (int)f.Sx - f.Sprite.Width / 2 + mx, (int)f.Sy - f.Sprite.Height / 2 + my, f.Flip);
            return c;
        }

        public PixelCanvas Render()
        {
            int mx = Balance.PixelArenaMarginX, my = Balance.PixelArenaMarginY;
            var c = RenderArena();
            // The game camera shows a Balance.PixelViewWidth x PixelViewHeight window centred on the (panned) home frame.
            int vw = Balance.PixelViewWidth, vh = Balance.PixelViewHeight;
            var frame = c.Crop(mx + CamX + (Balance.PixelRefWidth - vw) / 2, my + CamY + (Balance.PixelRefHeight - vh) / 2, vw, vh);
            if (RefCount > 0)
            {
                var g = PixelGlyphs.Paint(RefCount + "!", Balance.PixelRefCountScale, RefCount >= Balance.PixelRefCountHotFrom ? Rgba.Hex(0xF04438) : Rgba.Hex(0xF4F4F8), Rgba.Hex(0x140E1C));
                frame.Draw(g, vw / 2 - g.Width / 2, Balance.PixelRefCountY);
            }
            return frame;
        }
    }
}
