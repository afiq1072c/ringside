using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using PixelPreview;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Presentation;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.StageCheck
{
    /// <summary>
    /// Films a stretch of a match as the real director stages it (no Unity needed), with the move names, banners and booth lines
    /// as subtitles. dotnet test --filter Name=Film with STAGE_OUT=clip.mp4 STAGE_SEED=4 STAGE_FROM=60 STAGE_TO=90 (seconds),
    /// STAGE_SIZE=1920x850 for another window, STAGE_STORY=Limb for a match story, STAGE_PLAN=WorkLeg for a game plan. Needs ffmpeg.
    /// </summary>
    public class ClipTests
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const int Fps = 30;

        static string Env(string name, string or) => Environment.GetEnvironmentVariable(name) ?? or;
        static object Get(object o, string name) { var f = o.GetType().GetField(name, Any); return f != null ? f.GetValue(o) : o.GetType().GetProperty(name, Any).GetValue(o); }

        static readonly PixelLook[] Looks =
        {
            new PixelLook { Archetype = Archetype.Technician, Head = PixelHead.ShortHair, Trunks = Rgba.Hex(0x2961E6), Boots = Rgba.Hex(0xF2F2F2), Hair = Rgba.Hex(0x3B2412) },
            new PixelLook { Archetype = Archetype.HighFlyer, Head = PixelHead.Mask, Trunks = Rgba.Hex(0x1AB359), Boots = Rgba.Hex(0xF2D933), Tights = true },
            new PixelLook { Archetype = Archetype.Powerhouse, Head = PixelHead.Bald, Trunks = Rgba.Hex(0xD92E33), Boots = Rgba.Hex(0x1F1F29), Skin = Rgba.Hex(0xC99466) },
            new PixelLook { Archetype = Archetype.Showman, Head = PixelHead.LongHair, Trunks = Rgba.Hex(0x9433CC), Boots = Rgba.Hex(0xF28C1A), Hair = Rgba.Hex(0xE6C766), Skin = Rgba.Hex(0x9E6B47) },
        };

        [Test, Explicit]
        public void Film()
        {
            StageRunner.LoadArt();
            string path = Path.GetFullPath(Env("STAGE_OUT", "clip.mp4"));
            float from = float.Parse(Env("STAGE_FROM", "0")), to = float.Parse(Env("STAGE_TO", "30"));
            var size = Env("STAGE_SIZE", "1280x720").Split('x');
            int w = int.Parse(size[0]), h = int.Parse(size[1]);
            Screen.width = w; Screen.height = h;
            var cfg = StageRunner.Config(int.Parse(Env("STAGE_SEED", "4")));
            if (Env("STAGE_STORY", "") != "") { cfg.Stipulation = MatchStipulation.Standard; cfg.Story = (MatchStory)Enum.Parse(typeof(MatchStory), Env("STAGE_STORY", "")); }
            if (Env("STAGE_PLAN", "") != "") { cfg.Stipulation = MatchStipulation.Standard; cfg.PlanA = (GamePlan)Enum.Parse(typeof(GamePlan), Env("STAGE_PLAN", "")); }
            if (Env("STAGE_FINAL", "") != "") StageRunner.MakeFinal(cfg);
            var arena = PixelArenaPainter.Paint(3, 7);
            var sprites = Looks.Select(l => PixelWrestlerPainter.PaintAll(l)).ToArray();
            var refSprites = PixelRefereePoses.PaintAll();
            var fx = new List<(PixelFxKind Kind, float X, float Y, bool Flip, int Start)>();
            PixelFx.Spawned = (k, p, flip) => fx.Add((k, PixelLayout.ScreenX(p.x), PixelLayout.ScreenY(p.y), flip, Time.frameCount));
            string raw = path + ".raw.mp4";
            var ff = Process.Start(new ProcessStartInfo("ffmpeg", $"-v error -y -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r {Fps} -i - -c:v libx264 -preset veryfast -crf 14 -pix_fmt yuv420p \"{raw}\"") { RedirectStandardInput = true, UseShellExecute = false });
            var buf = new byte[w * h * 3];
            StageLog.Lines.Clear();
            StageRunner.OnFrame = (director, frame) =>
            {
                if (frame % (60 / Fps) != 0 || Time.time < from || Time.time >= to) return;
                var sc = new Scene { Arena = arena, CrowdFrame = frame / 20, House = PixelArenaView.Dark ? Balance.HouseLightsDown : 1f };
                sc.Ropes = PixelArenaView.Ropes ?? new List<RopeFlex>();
                int slot = -1;
                foreach (var v in (IEnumerable)Get(director, "_views"))
                {
                    slot++;
                    if (v == null) continue;
                    var anim = (PoseAnimator)Get(v, "Anim");
                    var view = anim.Pixel;
                    if (!view.Visible || view.CurrentSprite == null) continue;
                    float x = PixelLayout.ScreenX(anim.transform.localPosition.x), y = PixelLayout.ScreenY(anim.transform.localPosition.y);
                    var set = sprites[slot];
                    if (!set.TryGetValue(view.CurrentSprite, out var canvas)) set[view.CurrentSprite] = canvas = PixelWrestlerPainter.Paint(Looks[slot], view.CurrentSprite);
                    sc.Actors.Add(new Scene.Actor { Sprite = canvas, Sx = (float)Math.Round(x), Sy = (float)Math.Round(y) - view.Lift, ShadowY = (float)Math.Round(y), Flip = view.Facing < 0, Shadow = true, Order = view.SortingBase, Front = view.SortingBase > 500 });
                }
                for (int k = 0; k < 4; k++)
                {
                    var chair = ((SpriteRenderer[])Get(director, "_chairs"))[k];
                    var v = ((IList)Get(director, "_views"))[k];
                    if (chair == null || !chair.enabled || v == null) continue;
                    var anim = (PoseAnimator)Get(v, "Anim");
                    bool swinging = anim.Pixel.CurrentSprite == PixelPosesExtra.ChairWindup || anim.Pixel.CurrentSprite == PixelPosesExtra.ChairSwing;
                    var steel = swinging ? PixelHardcorePainter.ChairInHands(anim.Pixel.CurrentSprite, out _, out _) : PixelHardcorePainter.ChairFolded();
                    var at = anim.transform.localPosition + chair.transform.localPosition;
                    sc.Actors.Add(new Scene.Actor { Sprite = steel, Sx = (float)Math.Round(PixelLayout.ScreenX(at.x)), Sy = (float)Math.Round(PixelLayout.ScreenY(at.y)), Flip = anim.Facing < 0, Order = chair.sortingOrder, Front = chair.sortingOrder > 500 });
                }
                var root = (Transform)Get(director, "_refRoot");
                if (root != null)
                {
                    var rv = (PixelWrestlerView)Get(director, "_refView");
                    float x = PixelLayout.ScreenX(root.localPosition.x), y = PixelLayout.ScreenY(root.localPosition.y);
                    if (refSprites.TryGetValue(((RefereeBrain)Get(director, "_ref")).Sprite, out var rc))
                        sc.Actors.Add(new Scene.Actor { Sprite = rc, Sx = (float)Math.Round(x), Sy = (float)Math.Round(y) - rv.Lift, ShadowY = (float)Math.Round(y), Flip = rv.Facing < 0, Shadow = true, Order = rv.SortingBase, Front = rv.SortingBase > 500 });
                }
                foreach (var f in fx)
                {
                    var frames = PixelFxPainter.Frames(f.Kind);
                    int i = (Time.frameCount - f.Start) / Math.Max(1, PixelFxPainter.HoldFrames(f.Kind));
                    if (i < frames.Length) sc.Fx.Add(new Scene.Actor { Sprite = frames[i], Sx = f.X, Sy = f.Y, Flip = f.Flip });
                }
                fx.RemoveAll(f => Time.frameCount - f.Start > 120);
                var full = sc.RenderArena();
                Lens(director, w, h, out int scale, out float cx, out float cy, out int bx, out int by);
                Array.Clear(buf, 0, buf.Length);
                double left = Balance.PixelArenaMarginX + Balance.PixelRefWidth / 2.0 + cx - w / 2.0 / scale, top = Balance.PixelArenaMarginY + Balance.PixelRefHeight / 2.0 + cy - h / 2.0 / scale;
                for (int py = by; py < h - by; py++)
                {
                    int ay = (int)Math.Floor(top + (py + 0.5) / scale);
                    if (ay < 0 || ay >= full.Height) continue;
                    for (int px = bx; px < w - bx; px++)
                    {
                        int ax = (int)Math.Floor(left + (px + 0.5) / scale);
                        if (ax < 0 || ax >= full.Width) continue;
                        var p = full.Pixels[ay * full.Width + ax];
                        int o = (py * w + px) * 3;
                        buf[o] = p.R; buf[o + 1] = p.G; buf[o + 2] = p.B;
                    }
                }
                int count = ((PixelRefCount)Get(director, "_refCount")).Count;
                if (count > 0)
                {
                    var g = PixelGlyphs.Paint(count + "!", Balance.PixelRefCountScale, count >= Balance.PixelRefCountHotFrom ? Rgba.Hex(0xF04438) : Rgba.Hex(0xF4F4F8), Rgba.Hex(0x140E1C));
                    int gx = (w - g.Width * scale) / 2, gy = Balance.PixelRefCountY * scale;
                    for (int py = Math.Max(0, gy); py < Math.Min(h, gy + g.Height * scale); py++)
                        for (int px = Math.Max(0, gx); px < Math.Min(w, gx + g.Width * scale); px++)
                        {
                            var p = g.Pixels[(py - gy) / scale * g.Width + (px - gx) / scale];
                            if (p.A == 0) continue;
                            int o = (py * w + px) * 3;
                            buf[o] = p.R; buf[o + 1] = p.G; buf[o + 2] = p.B;
                        }
                }
                ff.StandardInput.BaseStream.Write(buf, 0, buf.Length);
            };
            try { StageRunner.Play(cfg, false, new List<string>(), out _); }
            finally { StageRunner.OnFrame = null; PixelFx.Spawned = null; ff.StandardInput.Close(); ff.WaitForExit(); Screen.width = 1920; Screen.height = 1080; }
            File.WriteAllText(path + ".ass", Subtitles(from, to, w, h));
            var burn = Process.Start("ffmpeg", $"-v error -y -i \"{raw}\" -vf \"subtitles='{path}.ass'\" -c:v libx264 -preset medium -crf 20 -pix_fmt yuv420p -movflags +faststart \"{path}\"");
            burn.WaitForExit();
            Assert.That(burn.ExitCode, Is.EqualTo(0));
            File.Delete(raw); File.Delete(path + ".ass");
        }

        /// <summary>What the camera shows: screen px per art px, the view centre's offset (art px) and the bars at the edges.</summary>
        static void Lens(MatchDirector director, int w, int h, out int scale, out float x, out float y, out int barX, out int barY)
        {
            var view = ((CameraRig)Get(director, "_cam")).View;
            scale = view.Scale; x = view.X; y = view.Y; barX = barY = 0;
        }

        static string Subtitles(float from, float to, int w, int h)
        {
            string T(double s) { s = Math.Max(0, s); return $"{(int)(s / 3600)}:{(int)(s / 60) % 60:00}:{s % 60:00.00}"; }
            var sb = new StringBuilder();
            sb.AppendLine($"[Script Info]\nPlayResX: {w}\nPlayResY: {h}\n[V4+ Styles]\nFormat: Name, Fontname, Fontsize, PrimaryColour, OutlineColour, BackColour, Bold, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV");
            sb.AppendLine($"Style: move,DejaVu Sans,{h / 22},&H00FFFFFF,&H00140E1C,&H80140E1C,1,1,3,0,8,10,10,{h / 9}");
            sb.AppendLine($"Style: banner,DejaVu Sans,{h / 14},&H0030C2F2,&H00140E1C,&H80140E1C,1,1,4,0,8,10,10,{h / 5}");
            sb.AppendLine($"Style: hold,DejaVu Sans,{h / 34},&H005A73FF,&H38140E1C,&H1A140E1C,1,3,8,0,2,10,10,{h / 9}");
            sb.AppendLine($"Style: say,DejaVu Sans,{h / 30},&H00FFFFFF,&HB0140E1C,&HB0140E1C,0,3,6,0,2,60,60,{h / 24}");
            sb.AppendLine("[Events]\nFormat: Layer, Start, End, Style, Text");
            var holds = StageLog.Lines.Where(l => l.Kind == "hold").ToList();
            for (int i = 0; i + 1 < holds.Count; i++)
                if (holds[i].Text != "" && holds[i + 1].At > from && holds[i].At < to) sb.AppendLine($"Dialogue: 0,{T(holds[i].At - from)},{T(holds[i + 1].At - from)},hold,SUBMISSION\\N{{\\c&HFFFFFF&}}{holds[i].Text}");
            foreach (var kind in new[] { "move", "banner" })
            {
                var ls = StageLog.Lines.Where(l => l.Kind == kind).ToList();
                for (int i = 0; i < ls.Count; i++)
                {
                    double end = Math.Min(ls[i].At + (kind == "move" ? 1.6 : 1.4), i + 1 < ls.Count ? ls[i + 1].At : double.MaxValue);
                    int off = StageLog.Lines.FindIndex(l => l.Kind == (kind == "move" ? "unlabel" : "unbanner") && l.At >= ls[i].At + 1e-3);
                    if (off >= 0) end = Math.Min(end, StageLog.Lines[off].At);
                    if (end > from && ls[i].At < to) sb.AppendLine($"Dialogue: 0,{T(ls[i].At - from)},{T(end - from)},{kind},{ls[i].Text.Replace(" / ", "\\N")}");
                }
            }
            // the feed: the last two lines, gone after a while or when the next move starts
            var ends = PaceTests.LineEnds(StageLog.Lines);
            var cuts = ends.SelectMany(l => new[] { l.From, l.To }).Distinct().OrderBy(t => t).ToList();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                var up = ends.Where(l => l.From <= cuts[i] + 1e-3 && l.To > cuts[i] + 1e-3).Reverse().Take(2).Reverse().ToList();
                if (up.Count > 0 && cuts[i + 1] > from && cuts[i] < to) sb.AppendLine($"Dialogue: 0,{T(cuts[i] - from)},{T(cuts[i + 1] - from)},say,{string.Join("\\N", up.Select(l => l.Text))}");
            }
            return sb.ToString();
        }
    }
}
