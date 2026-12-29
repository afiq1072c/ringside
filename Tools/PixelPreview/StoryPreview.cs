using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using Ringside.Animation.Pixel;
using Ringside.Career;

namespace PixelPreview
{
    /// <summary>The story's art: dotnet run -- outDir storyart (props and backdrops on contact sheets).</summary>
    static class StoryPreview
    {
        public static void Art(string outDir)
        {
            MovesPreview.UseMotionAssets();
            string[] sets = { "hill", "grey:hill", "kitchen", "grey:kitchen", "ringside", "grey:ringside", "ringside_empty", "dark:ringside_empty", "door", "grey:dome" };
            var sheet = new PixelCanvas(484 * 2, 274 * 5); int i = 0;
            foreach (var n in sets)
            {
                var c = new PixelCanvas(480, 270); c.Draw(StoryArt.Set(n), 0, 0);
                if (n.EndsWith("hill")) StoryArt.Kite(c, 360, 60, 22, 0.3f, 1f, true, 200, 180);
                if (n.EndsWith("kitchen")) StoryArt.Phone(c, 262, 96, true, 0.6f);
                if (n.Contains("ringside")) { StoryArt.NearRopes(c, n[0] == 'g'); if (n == "ringside") StoryArt.SeatedBack(c, 300, 250, Rgba.Hex(0x3C4048), Rgba.Hex(0x55504C)); StoryArt.Chair(c, 200, 250, n.StartsWith("dark"), n[0] == 'g'); StoryArt.Boots(c, 100, 250); }
                sheet.Draw(c, i % 2 * 484, i / 2 * 274); i++;
            }
            Png.Save(sheet, Path.Combine(outDir, "story_sets.png"));
            var p = new PixelCanvas(1600, 270); p.Clear(Rgba.Hex(0x707888));
            var crane = StoryScenes.Crane; string[] poses = { "idle", "idle.down", "watch", "act-point", "offer", "walk", "idle.up", "call", "me:idle", "me:walk", "me:kneel" };
            for (int k = 0; k < poses.Length; k++) { var s = poses[k].StartsWith("me:") ? StoryFigures.Manager(new PixelLook(), poses[k].Substring(3), 0) : StoryFigures.Crane(crane, poses[k], 100); p.Draw(s, 80 + k * 110 - s.OriginX, 250 - s.OriginY); }
            var kid = StoryArt.Shrink(PixelLargePainter.Paint(new PixelLook(), "idle", 0, PixelFace.Happy, PixelOutfit.Tracksuit), 0.6f); p.Draw(kid, 1350, 250 - kid.OriginY);
            var kid2 = StoryArt.Shrink(PixelLargePainter.Paint(new PixelLook(), "idle.up", 0, PixelFace.Happy, PixelOutfit.Tracksuit), 0.6f); p.Draw(kid2, 1450, 250 - kid2.OriginY);
            Png.Save(p, Path.Combine(outDir, "story_people.png"));
        }

        /// <summary>The match arenas with the story in them: dotnet run -- outDir storyarena.</summary>
        public static void Arenas(string outDir)
        {
            var sheet = new PixelCanvas(484 * 2, 274 * 2);
            for (int tier = 0; tier < 4; tier++)
            {
                var L = PixelArenaPainter.Paint(tier, 7); var c = new PixelCanvas(480, 270);
                int mx = -Ringside.Balance.PixelArenaMarginX, my = -Ringside.Balance.PixelArenaMarginY;
                PixelArenaPainter.PaintRopes(L, null);
                c.Draw(L.Background, mx, my); c.Draw(L.Crowd[0], mx, my);
                var corner = new StoryCorner { Kites = new[] { 0, 3, 7, 10 }[tier], Boots = tier != 2, Retired = tier == 3, Empty = tier == 0 || tier == 2 }; var kites = StoryRingside.Kites(corner, tier, L.Width, L.Height); if (kites != null) c.Draw(kites, mx, my);
                c.Draw(StoryRingside.Seat(corner, tier, L.Width, L.Height), mx, my); c.Draw(L.RingBack, mx, my); c.Draw(L.RopesBack, PixelRopes.OriginX, PixelRopes.OriginY); c.Draw(L.RopesFront, PixelRopes.OriginX, PixelRopes.OriginY); c.Draw(L.RingFront, mx, my);
                c.Draw(L.Lights, mx, my); if (L.Barricade != null) c.Draw(L.Barricade, mx, my);
                sheet.Draw(c, tier % 2 * 484, tier / 2 * 274);
            }
            Png.Save(sheet, Path.Combine(outDir, "story_arenas.png"));
        }

        static void Frame(StorySequence q, CineScene[] scenes, float t, int W, int H, byte[] rgb)
        {
            var m = StoryTimeline.Sample(q, t);
            Array.Clear(rgb, 0, rgb.Length);
            float light = 1f - m.Dark;
            if (m.Under >= 0) Layer(q, scenes, m.Under, m.UnderLocal, W, H, rgb, light * (1f - m.Mix));
            Layer(q, scenes, m.Shot, m.Local, W, H, rgb, light * m.Mix);
        }

        static void Layer(StorySequence q, CineScene[] scenes, int i, float local, int W, int H, byte[] rgb, float a)
        {
            if (a <= 0f) return;
            var c = CineStage.Render(scenes[i], local);
            StoryTimeline.Camera(q.Shots[i], local, false, out float u, out float v, out float w, out float h);
            int top = (int)(H * StoryTimeline.TopShare), ph = (int)(H * StoryTimeline.PictureShare);
            for (int y = 0; y < ph; y++)
            {
                int sy = Math.Clamp((int)((v - h / 2 + h * (y + 0.5f) / ph) * c.Height), 0, c.Height - 1);
                for (int x = 0; x < W; x++)
                {
                    var p = c.Pixels[sy * c.Width + Math.Clamp((int)((u - w / 2 + w * (x + 0.5f) / W) * c.Width), 0, c.Width - 1)];
                    int o = ((y + top) * W + x) * 3; float k = a * p.A / 255f;
                    rgb[o] = (byte)Math.Min(255, rgb[o] + p.R * k); rgb[o + 1] = (byte)Math.Min(255, rgb[o + 1] + p.G * k); rgb[o + 2] = (byte)Math.Min(255, rgb[o + 2] + p.B * k);
                }
            }
        }

        /// <summary>Three who have retired, for the scenes that show them.</summary>
        static CineCast SampleCast()
        {
            var k = new CineCast();
            k.Retired.Insert(0, new PixelLook { Trunks = Rgba.Hex(0xD8503C), Boots = Rgba.Hex(0xF0F0F0), Head = PixelHead.LongHair, Hair = Rgba.Hex(0xE8C060) });
            k.Retired.Insert(0, new PixelLook { Trunks = Rgba.Hex(0x4A58C8), Boots = Rgba.Hex(0x4A58C8), Head = PixelHead.Bald, Skin = Rgba.Hex(0x8A5A3C) });
            return k;
        }

        static CineScene[] ScenesOf(StorySequence q) => q.Shots.Select(s => StoryScenes.Build(s.Scene, SampleCast())).ToArray();

        /// <summary>Every shot of a chapter ("all" = every chapter) at its start, middle and end.</summary>
        public static void Shots(string outDir, string which)
        {
            MovesPreview.UseMotionAssets();
            // "Epilogue" is the film after the ending, not a chapter.
            if (which == "FinalBell")
            {
                var last = StoryScript.FinalBell("Jon Raze", true); StoryScript.FinalReply(last, 0, "Jon Raze"); var seen = ScenesOf(last);
                var pic = new PixelCanvas(480 * 3 + 8, 210 * last.Shots.Count); var px = new byte[480 * 270 * 3];
                for (int i = 0; i < last.Shots.Count; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        Frame(last, seen, StoryTimeline.StartOf(last, i) + Math.Max(last.Shots[i].FadeIn, last.Shots[i].Seconds * (0.1f + 0.4f * k)), 480, 270, px);
                        for (int y = 14; y < 220; y++) for (int x = 0; x < 480; x++) { int o = (y * 480 + x) * 3; pic.Set(k * 484 + x, i * 210 + y - 14, new Rgba(px[o], px[o + 1], px[o + 2])); }
                    }
                Png.Save(pic, Path.Combine(outDir, "shots_FinalBell.png"));
                return;
            }
            foreach (var ch in which == "Epilogue" ? new[] { StoryChapter.Ringside } : StoryScript.Order)
                foreach (bool won in new[] { true, false })
                {
                    if (which != "all" && which != "Epilogue" && which != ch.ToString()) continue;
                    if (which == "Epilogue" && !won) continue;
                    if (!won && ch != StoryChapter.LearnToFall && ch != StoryChapter.Ringside) continue;
                    var q = which == "Epilogue" ? StoryScript.Epilogue("Jon Raze") : StoryScript.Build(ch, "Jon Raze", won); var sc = ScenesOf(q);
                    const int W = 480, H = 270; var rgb = new byte[W * H * 3];
                    var sheet = new PixelCanvas(W * 3 + 8, (H - 60) * q.Shots.Count); sheet.Clear(Rgba.White);
                    for (int i = 0; i < q.Shots.Count; i++)
                        for (int k = 0; k < 3; k++)
                        {
                            float t = StoryTimeline.StartOf(q, i) + Math.Max(q.Shots[i].FadeIn, q.Shots[i].Seconds * (0.08f + 0.44f * k));
                            t = Math.Min(t, StoryTimeline.StartOf(q, i) + q.Shots[i].Seconds - 0.05f);
                            Frame(q, sc, t, W, H, rgb);
                            for (int y = 14; y < 220; y++) for (int x = 0; x < W; x++) { int o = (y * W + x) * 3; sheet.Set(k * (W + 4) + x, i * (H - 60) + y - 14, new Rgba(rgb[o], rgb[o + 1], rgb[o + 2])); }
                        }
                    Png.Save(sheet, Path.Combine(outDir, "shots_" + (which == "Epilogue" ? which : ch.ToString()) + (won ? "" : "_lost") + ".png"));
                    Console.WriteLine(ch + " " + q.Seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s, " + q.Shots.Count + " shots");
                }
        }

        /// <summary>Every short scene, two moments of each: dotnet run -- outDir storybeats [id|heirs|all].</summary>
        public static void Beats(string outDir, string which)
        {
            MovesPreview.UseMotionAssets();
            // "heirs": the later careers' own scenes
            var ids = (which == "heirs" ? StoryScript.Heirs : which == "all" ? StoryScript.Beats : StoryScript.Beats.Concat(StoryScript.Heirs)).Select(b => b.Id).Distinct().Where(b => which == "all" || which == "heirs" || b == which).ToList();
            const int W = 480, H = 270, Per = 8; var rgb = new byte[W * H * 3];
            for (int part = 0; part * Per < ids.Count; part++)
            {
                var some = ids.Skip(part * Per).Take(Per).ToList();
                var sheet = new PixelCanvas(W * 4 + 12, 210 * ((some.Count + 1) / 2)); sheet.Clear(Rgba.White);
                for (int i = 0; i < some.Count; i++)
                {
                    var q = StoryScript.BuildBeat(Sample(some[i]), "Jon Raze", "Benny Marsh"); var sc = ScenesOf(q);
                    for (int k = 0; k < 2; k++)
                    {
                        Frame(q, sc, k == 0 ? 2.2f : q.Seconds - 1f, W, H, rgb);
                        for (int y = 14; y < 220; y++) for (int x = 0; x < W; x++) { int o = (y * W + x) * 3; sheet.Set((i % 2 * 2 + k) * (W + 4) + x, i / 2 * 210 + y - 14, new Rgba(rgb[o], rgb[o + 1], rgb[o + 2])); }
                    }
                    Console.WriteLine(some[i] + " " + q.Seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s");
                }
                Png.Save(sheet, Path.Combine(outDir, "beats_" + (which == "all" ? part.ToString() : which == "heirs" ? which + part : which) + ".png"));
            }
        }

        /// <summary>A scene by its id (null: there is none); a later career's with somebody's name in it.</summary>
        static StoryBeat Sample(string id) { var b = StoryScript.Beat(id); return b != null && b.Heir ? StoryScript.HeirFor(id, "Alma Stone", 3, true) : b; }

        static string Ts(float s) => TimeSpan.FromSeconds(Math.Max(0, s)).ToString(@"h\:mm\:ss\.ff", CultureInfo.InvariantCulture);

        /// <summary>One chapter as a film with its words and sound, the way the game plays it (needs ffmpeg).</summary>
        public static void Film(string outDir, string which, bool won)
        {
            MovesPreview.UseMotionAssets();
            // A short scene by its id (with its first answer, or the second when "lost"), else a chapter.
            var beat = Sample(which);
            var q = beat != null ? StoryScript.BuildBeat(beat, "Jon Raze", "Benny Marsh") : which == "Epilogue" ? StoryScript.Epilogue("Jon Raze") : which == "FinalBell" ? StoryScript.FinalBell("Jon Raze", won) : StoryScript.Build(Enum.Parse<StoryChapter>(which), "Jon Raze", won);
            if (beat != null && beat.Answers.Length > 0) StoryScript.Reply(q, beat.Answers[won ? 0 : 1], "Jon Raze", "Benny Marsh");
            if (which == "FinalBell") StoryScript.FinalReply(q, won ? 0 : 1, "Jon Raze");
            var sc = ScenesOf(q);
            const int W = 1280, H = 720, Fps = 24; float total = q.Seconds + 1.2f;
            var ass = new StringBuilder("[Script Info]\nPlayResX: 1280\nPlayResY: 720\nWrapStyle: 0\n[V4+ Styles]\nFormat: Name, Fontname, Fontsize, PrimaryColour, OutlineColour, BackColour, Bold, Italic, Spacing, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV\n"
                + "Style: Line,Outfit,37,&H00FFFFFF,&H00000000,&H00000000,0,0,0.3,1,0,0,8,60,60,624\nStyle: Who,Outfit SemiBold,21,&H006C6CFF,&H00000000,&H00000000,0,0,3,1,0,0,8,90,90,598\nStyle: Card,Jersey 10,70,&H00FFFFFF,&H00000000,&H00000000,0,0,9,1,0,0,2,40,40,316\nStyle: Cap,Jersey 10,44,&H00FFFFFF,&H00000000,&H00000000,0,0,8,1,0,1,1,70,90,160\n"
                + "[Events]\nFormat: Layer, Start, End, Style, Text\n");
            var ins = new StringBuilder(); var fx = new StringBuilder(); var mix = new StringBuilder(); int n = 1;
            string res = Path.GetFullPath(Path.Combine(outDir, ".")); string root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "Assets"))) root = Path.GetDirectoryName(root);
            root = Path.Combine(root, "Assets/Ringside/Resources/Ringside");
            string F(float x) => x.ToString("0.###", CultureInfo.InvariantCulture);
            void Sound(string file, float from, float to, float vol, bool loop, float fade)
            {
                ins.Append(loop ? " -stream_loop -1" : "").Append(" -i \"" + file + "\"");
                fx.Append("[" + n + ":a]atrim=0:" + F(to - from + fade) + ",afade=t=in:d=" + F(loop ? 1.2f : 0.01f) + ",afade=t=out:st=" + F(Math.Max(0.01f, to - from)) + ":d=" + F(fade) + ",volume=" + F(vol) + ",adelay=" + (int)(from * 1000) + ":all=1[a" + n + "];");
                mix.Append("[a" + n + "]"); n++;
            }
            string music = null, bed = null; float mAt = 0, bAt = 0;
            for (int i = 0; i < q.Shots.Count; i++)
            {
                var s = q.Shots[i]; float at = StoryTimeline.StartOf(q, i);
                if (s.Music != null && s.Music != music) { if (!string.IsNullOrEmpty(music)) Sound(root + "/Music/" + music + ".ogg", mAt, at, 0.8f, true, 1.5f); music = s.Music; mAt = at; }
                if (s.Bed != null && s.Bed != bed) { if (!string.IsNullOrEmpty(bed)) Sound(Bed(root, bed), bAt, at, 1f, true, 0.6f); bed = s.Bed; bAt = at; }
                if (s.Sfx != null) Sound(root + "/Audio/" + s.Sfx + ".ogg", at + s.SfxAt, s.Sfx == "story_phone" && i + 1 < q.Shots.Count ? Math.Min(at + 9f, at + s.Seconds) : at + s.SfxAt + 9f, 0.9f, false, 0.15f);
                foreach (var l in s.Lines)
                {
                    string fade = "{\\fad(350,350)}";
                    ass.Append("Dialogue: 0," + Ts(at + l.At) + "," + Ts(at + l.At + l.Hold + 0.35f) + ",Line," + fade + (l.Speaker == "" ? "{\\i1}" : "") + l.Text + "\n");
                    if (l.Speaker != "") ass.Append("Dialogue: 0," + Ts(at + l.At) + "," + Ts(at + l.At + l.Hold + 0.35f) + ",Who," + fade + l.Speaker + "\n");
                }
                if (s.Scene == StoryScript.CardScene) ass.Append("Dialogue: 0," + Ts(at + 0.3f) + "," + Ts(at + s.Seconds - 0.2f) + ",Card,{\\fad(600,600)}" + s.Caption + "\n");
                else if (s.Caption != "") ass.Append("Dialogue: 0," + Ts(at + 0.8f) + "," + Ts(at + 4.4f) + ",Cap,{\\fad(800,800)}" + s.Caption + "\n");
            }
            if (!string.IsNullOrEmpty(music)) Sound(root + "/Music/" + music + ".ogg", mAt, q.Seconds - 1f, 0.8f, true, 2f);
            if (!string.IsNullOrEmpty(bed)) Sound(Bed(root, bed), bAt, q.Seconds - 1f, 1f, true, 2f);
            string assPath = Path.Combine(res, "story.ass"); File.WriteAllText(assPath, ass.ToString());
            string outFile = Path.Combine(res, "story_" + which.ToLowerInvariant() + (won ? "" : "_lost") + ".mp4");
            string args = "-y -loglevel error -f rawvideo -pix_fmt rgb24 -s " + W + "x" + H + " -r " + Fps + " -i -" + ins
                + " -filter_complex \"[0:v]subtitles=" + assPath + ":fontsdir=" + root + "/Fonts[v];" + fx + mix + "amix=inputs=" + (n - 1) + ":normalize=0:duration=longest,alimiter=limit=0.9[aout]\""
                + " -map [v] -map [aout] -t " + F(total) + " -c:v libx264 -crf 20 -preset medium -pix_fmt yuv420p -c:a aac -b:a 160k -movflags +faststart \"" + outFile + "\"";
            var p = Process.Start(new ProcessStartInfo("ffmpeg", args) { RedirectStandardInput = true });
            var rgb = new byte[W * H * 3]; var o = p.StandardInput.BaseStream;
            for (int f = 0; f < total * Fps; f++)
            {
                float t = f / (float)Fps;
                if (t < q.Seconds) { Frame(q, sc, t, W, H, rgb); float end = Math.Min(1f, (q.Seconds - t) / 1f); if (end < 1f) for (int i = 0; i < rgb.Length; i++) rgb[i] = (byte)(rgb[i] * end); }
                else Array.Clear(rgb, 0, rgb.Length);
                o.Write(rgb, 0, rgb.Length);
            }
            o.Close(); p.WaitForExit();
            Console.WriteLine(outFile + " " + F(total) + " s");
        }

        static string Bed(string root, string bed) => bed == "crowd" ? root + "/Audio/crowd_murmur_loop.mp3" : root + "/Audio/story_" + bed + ".ogg";
    }
}
