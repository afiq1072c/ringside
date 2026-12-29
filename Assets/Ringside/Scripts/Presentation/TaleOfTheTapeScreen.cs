using System;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Data;
using Ringside.Quality;
using Ringside.Sim;
using Ringside.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Kit = Ringside.UI.UiKit;
using L = Ringside.Animation.Pixel.FightPosterLayout;
using Motion = Ringside.UI.Motion;

namespace Ringside.Presentation
{
    /// <summary>
    /// Tale of the Tape (after booking, before the bell): a fight poster with both sides standing life-size, a
    /// video screen that plays each wrestler's signature move, a measuring tape for the stats, and under it who they are, HONEST odds from the real sim run
    /// Balance.OddsSimulations times (MonteCarloOdds.WinRateA, never a stat formula), one optional game plan and the
    /// bell. The pictures come from <see cref="FightPosterArt"/>, the measures from <see cref="FightPosterLayout"/>.
    /// </summary>
    public static class TaleOfTheTapeScreen
    {
        static readonly Color Panel = new Color(0.08f, 0.055f, 0.11f), CardBg = new Color(0.18f, 0.145f, 0.24f);
        static readonly Color Soft = new Color(0.76f, 0.72f, 0.80f), CardEdge = new Color(0.46f, 0.41f, 0.54f);

        static VisualElement _current;
        static readonly List<Texture2D> _textures = new List<Texture2D>();

        public static bool IsOpen => _current != null;

        public static void Show(MatchConfig cfg, double avgPopularity, string rivalryLine, Action onBell) =>
            Show(cfg, avgPopularity, rivalryLine, onBell, null);

        public static void Show(MatchConfig cfg, double avgPopularity, string rivalryLine, Action onBell, WrestlerLook[] looks, string billing = null)
        {
            Hide();
            HypeReport hype;
            try { hype = MatchQualityScorer.ComputeHype(cfg, avgPopularity) ?? new HypeReport(); }
            catch (Exception e) { Debug.LogException(e); hype = new HypeReport(); }

            var overlay = UiKit.Overlay("TaleOfTheTape", Panel, blocksInput: true);
            overlay.style.overflow = Overflow.Hidden;
            _current = overlay;

            // Everything sits on a 1920x1080 stage that is scaled to fit, so other screen shapes keep the layout. The
            // venue picture and the ground under the texts carry on past the stage's edges, on the same pixel grid.
            PixelMotionAssets.EnsureLoaded();
            var back = Texture(FightPosterArt.Backdrop(cfg.Tier, cfg.Venue), "poster back");
            var stage = new VisualElement { name = "TapeStage", pickingMode = PickingMode.Ignore };
            stage.style.position = Position.Absolute;
            stage.style.width = L.StageWidth; stage.style.height = L.StageHeight;
            stage.style.left = Length.Percent(50); stage.style.top = Length.Percent(50);
            stage.style.marginLeft = -L.StageWidth / 2; stage.style.marginTop = -L.StageHeight / 2;
            overlay.Add(stage);
            void Fit()
            {
                float w = overlay.resolvedStyle.width, h = overlay.resolvedStyle.height;
                if (float.IsNaN(w) || float.IsNaN(h) || w < 1f || h < 1f) return;
                float k = Mathf.Min(w / L.StageWidth, h / L.StageHeight);
                stage.style.scale = new Scale(new Vector3(k, k, 1f));
            }
            overlay.RegisterCallback<GeometryChangedEvent>(_ => Fit());

            stage.Add(Picture(back, -L.BleedX, -L.BleedTop, L.BackWidth, L.BackHeight));
            var tape = Picture(Texture(FightPosterArt.Tape(cfg.Stakes, cfg.Stipulation), "poster tape"),
                (FightPosterArt.Width - FightPosterArt.TapeCanvasWidth) / 2 * L.Pixel, 0, FightPosterArt.TapeCanvasWidth * L.Pixel, L.PanelTop);
            var looksA = Looks(cfg.TeamA, looks, 0);
            var looksB = Looks(cfg.TeamB, looks, 2);
            var left = Corner(looksA, cfg.Stakes, false);
            var right = Corner(looksB, cfg.Stakes, true);
            stage.Add(left); stage.Add(right);
            // The video screen hangs in front of raised fists, and drops in with the tape.
            var middle = new VisualElement { pickingMode = PickingMode.Ignore };
            Kit.Fill(middle);
            middle.Add(tape);
            VideoScreen(middle, cfg, looksA, looksB);
            stage.Add(middle);

            var rows = new VisualElement { pickingMode = PickingMode.Ignore };
            Kit.Fill(rows);
            stage.Add(rows);
            var bars = new List<(VisualElement fill, float value)>();
            int y = L.RowTop;
            foreach (var (label, a, b) in L.Rows(cfg)) { StatRow(rows, label, a, b, y, bars); y += L.RowHeight; }

            // Solid ground for the texts, with a paper edge like the tears above it.
            var ground = At(Block(Panel), -L.BleedX, L.PanelTop, L.BackWidth, L.BackHeight - L.BleedTop - L.PanelTop);
            ground.style.borderTopWidth = 6; ground.style.borderTopColor = Kit.Paper;
            stage.Add(ground);

            Header(stage, cfg, billing);
            var nameA = Name(stage, cfg.TeamA, false);
            var nameB = Name(stage, cfg.TeamB, true);
            Info(stage, cfg.TeamA, L.Margin, false);
            Info(stage, cfg.TeamB, L.StageWidth - L.Margin - L.NameWidth, true);
            var story = Between(stage, cfg, hype, rivalryLine);
            var setOdds = OddsBar(stage);

            // The odds are for the two wrestlers as they are. No number per plan: picking one is a judgement.
            var plain = cfg.WithSeed(cfg.Seed);
            plain.PlanA = GamePlan.None;
            double odds = 0.5;
            try { odds = MonteCarloOdds.WinRateA(plain, Balance.OddsSimulations); }
            catch (Exception e) { Debug.LogException(e); }
            setOdds((float)odds, true);
            story.text = story.text.Replace("{expect}", odds < 0.4 ? "Nobody expects you to win."
                : odds <= 0.6 ? "It could go either way." : "You are the favorite tonight.");

            // One quick, skippable pick. The tutorial is scripted, so it has none.
            bool plans = Balance.GamePlanEnabled && !cfg.Tutorial;
            if (plans) PlanPicker(stage, cfg);

            var bell = Kit.Button("RING THE BELL", () => { Hide(); onBell?.Invoke(); }, Kit.Red, Kit.Paper, 48);
            bell.name = PadNav.DefaultFocusName; // a controller or Enter starts the match unless the player goes to a plan
            Bare(bell);
            At(bell, plans ? L.StageWidth - L.Margin - L.BellWidth : (L.StageWidth - L.BellWidth) / 2, L.PlanTop, L.BellWidth, L.PlanHeight);
            Kit.SetButtonBorder(bell, Kit.Paper, 4);
            stage.Add(bell);
            if (Kit.KeyboardNav) bell.schedule.Execute(() => { if (bell.panel != null) bell.Focus(); }).StartingIn(1);

            // The two sides walk in from the edges, then the tape runs out and the numbers follow it down.
            Motion.LockInput(350f); // the press that opened this screen must not ring the bell
            Motion.FadeSlideIn(left, -420f, 0f, 380f);
            Motion.FadeSlideIn(right, 420f, 0f, 380f);
            Motion.FadeSlideIn(nameA, -260f, 0f, 340f, 140f);
            Motion.FadeSlideIn(nameB, 260f, 0f, 340f, 140f);
            Motion.Run(middle, 420f, t => Motion.SetTranslate(middle, 0f, -L.PanelTop * (1f - t)), () => Motion.SetTranslate(middle, 0f, 0f), null, 180f);
            Motion.Run(rows, 220f, t => rows.style.opacity = t, () => rows.style.opacity = 1f, null, 520f);
            for (int i = 0; i < bars.Count; i++) Motion.FillBar(bars[i].fill, 0f, bars[i].value, 380f, 560f + i / 2 * 60f);
        }

        public static void Hide()
        {
            _current?.RemoveFromHierarchy();
            _current = null;
            foreach (var t in _textures) UnityEngine.Object.Destroy(t);
            _textures.Clear();
        }

        // ------------------------------------------------------------------ the poster

        static Texture2D Texture(PixelCanvas c, string name)
        {
            var t = PixelSprites.ToTexture(c, name);
            _textures.Add(t);
            return t;
        }

        static Image Picture(Texture2D t, float x, float y, float w, float h)
        {
            var i = new Image { image = t, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            At(i, x, y, w, h);
            return i;
        }

        static List<PixelLook> Looks(List<WrestlerSnapshot> team, WrestlerLook[] looks, int slotBase)
        {
            var pixel = new List<PixelLook>();
            for (int i = 0; i < team.Count; i++)
            {
                var look = looks != null && slotBase + i < looks.Length && looks[slotBase + i] != null ? looks[slotBase + i] : WrestlerLook.FromName(team[i].Name, team[i].Archetype);
                pixel.Add(PixelSprites.LookFrom(look, team[i].Archetype, team[i].Name));
            }
            return pixel;
        }

        static Image Corner(List<PixelLook> pixel, Stakes stakes, bool right)
        {
            float w = FightPosterArt.CornerWidth * L.Pixel;
            return Picture(Texture(FightPosterArt.Corner(pixel, stakes, right), right ? "poster right" : "poster left"),
                right ? L.StageWidth - w : 0, 0, w, L.PanelTop);
        }

        /// <summary>
        /// The video screen: a card, then each signature move acted live by the match wrestlers in this match's arena, one
        /// at a time (see <see cref="SignatureReel"/>). Nothing is painted until the screen has settled, a picture is small
        /// and drawn at most 30 times a second, and the arena it paints is the one the match is about to use.
        /// </summary>
        static void VideoScreen(VisualElement parent, MatchConfig cfg, List<PixelLook> looksA, List<PixelLook> looksB)
        {
            var reel = new SignatureReel(SignatureReel.ShotsFor(cfg, looksA, looksB), AnimationDataLoader.Database, cfg.Stakes, cfg.Stipulation);
            int w = SignatureReel.Width, h = SignatureReel.Height;
            var canvas = new PixelCanvas(w, h);
            var pixels = new Color32[w * h];
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "signature screen", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _textures.Add(tex);
            var picture = Picture(tex, L.ScreenX, L.ScreenY, L.ScreenW, L.ScreenH);
            parent.Add(picture);
            var bar = At(Block(Kit.Ink), L.ScreenX, L.CaptionY, L.ScreenW, L.CaptionH);
            parent.Add(bar);
            var move = Words("", L.ScreenX + 12, L.CaptionY, L.ScreenW - 24, L.CaptionH, 36, Kit.Paper, TextAnchor.MiddleLeft);
            var name = Line("", L.ScreenX, L.CaptionY, 0, L.CaptionH, 19, Kit.Paper, TextAnchor.MiddleRight);
            parent.Add(move); parent.Add(name);

            PixelArenaLayers Arena() => PixelArenaView.Layers(cfg.Tier, cfg.Seed, cfg.Venue);
            int captioned = -2;
            void Draw()
            {
                if (tex == null) return; // closed
                reel.Render(canvas, Arena);
                for (int y = 0; y < h; y++)
                {
                    int src = y * w, dst = (h - 1 - y) * w; // texture rows run bottom-up
                    for (int x = 0; x < w; x++) { var p = canvas.Pixels[src + x]; pixels[dst + x] = new Color32(p.R, p.G, p.B, p.A); }
                }
                tex.SetPixels32(pixels);
                tex.Apply(false);
                float u = reel.ViewWidth / (float)w, v = reel.ViewHeight / (float)h;
                picture.uv = new Rect(0f, 1f - v, u, v);
                picture.MarkDirtyRepaint();
                if (captioned == reel.Current) return;
                captioned = reel.Current;
                var shot = reel.Shot;
                bar.style.backgroundColor = shot == null ? Kit.Ink : shot.Right ? UiKit.TeamB : UiKit.TeamA;
                move.text = shot == null ? "SIGNATURE MOVES" : shot.MoveName.ToUpperInvariant();
                // The move's name comes first; the wrestler's gets what is left of the bar.
                name.text = shot == null ? "" : shot.Wrestler;
                float said = move.panel == null ? 0f : Wide(move);
                float room = Mathf.Max(0f, L.ScreenW - 40 - (said > 0f ? said : move.text.Length * 36 * 0.42f));
                name.style.width = room;
                name.style.left = L.ScreenX + L.ScreenW - 12 - room;
            }
            Draw();

            // Start once everything has slid into place, so painting the arena can't make that stutter.
            const long settled = 1250;
            if (Motion.Reduced) // stills of each move landing instead of film
            {
                picture.schedule.Execute(() => Guard(picture, () => { reel.NextStill(); Draw(); })).StartingIn(settled).Every(4500);
                return;
            }
            float last = -1f, due = 0f;
            picture.schedule.Execute(() => Guard(picture, () =>
            {
                float now = Time.realtimeSinceStartup;
                if (last < 0f) Arena();
                else due += Mathf.Min(now - last, 0.1f) * 60f * (float)Balance.PlayRate1x; // the speed of the match at 1x
                last = last < 0f ? Time.realtimeSinceStartup : now;
                int frames = Mathf.FloorToInt(due);
                if (frames <= 0) return;
                due -= frames;
                reel.Step(frames);
                Draw();
            })).StartingIn(settled).Every(33);
        }

        /// <summary>A picture that fails must not take the screen with it: log it once and leave the last one standing.</summary>
        static void Guard(VisualElement picture, Action draw)
        {
            if (picture.userData != null) return;
            try { draw(); }
            catch (Exception e) { Debug.LogException(e); picture.userData = e; }
        }

        static void StatRow(VisualElement parent, string label, int a, int b, int y, List<(VisualElement, float)> bars)
        {
            const int half = FightPosterArt.TapeWidth * L.Pixel / 2, mid = L.StageWidth / 2;
            parent.Add(Words(label, mid - half, y, half * 2, L.RowHeight, 28, Kit.Ink, TextAnchor.MiddleCenter));
            for (int side = 0; side < 2; side++)
            {
                int value = side == 0 ? a : b, other = side == 0 ? b : a;
                float x = side == 0 ? mid - half - 12 - L.TapeSide : mid + half + 12;
                parent.Add(Words(value.ToString(), x, y - 1, L.TapeSide, 38, value > other ? 42 : 34, value > other ? Kit.Yellow : value == other ? Kit.Paper : Soft,
                    side == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft));
                // The bar grows out of the tape toward its own corner.
                var track = At(Block(new Color(1f, 1f, 1f, 0.16f)), x, y + 36, L.TapeSide, 6);
                track.style.flexDirection = side == 0 ? FlexDirection.RowReverse : FlexDirection.Row;
                var fill = new VisualElement { pickingMode = PickingMode.Ignore };
                fill.style.height = Length.Percent(100);
                fill.style.backgroundColor = side == 0 ? UiKit.TeamA : UiKit.TeamB;
                track.Add(fill);
                parent.Add(track);
                bars.Add((fill, value / 100f));
            }
        }

        static void Header(VisualElement stage, MatchConfig cfg, string billing)
        {
            string head = L.Headline(cfg, billing);
            var title = Words(head, 160, 6, L.StageWidth - 320, 78, 76, Kit.Yellow, TextAnchor.MiddleCenter, 5f);
            title.style.letterSpacing = 3f;
            stage.Add(title);
            stage.Add(Line(L.Place(cfg), 460, 82, 1000, 30, 23, Kit.Paper, TextAnchor.MiddleCenter, 2f));
            string moment = cfg.CareerMomentFlag && !string.IsNullOrEmpty(cfg.CareerMomentLabel) && !head.Contains(cfg.CareerMomentLabel.ToUpperInvariant()) ? // not the headline again
                cfg.CareerMomentLabel.TrimEnd('.') + "." : "";
            string note = (moment + " " + L.Rules(cfg.Stipulation)).Trim();
            if (note.Length > 0) stage.Add(Line(note, 460, 110, 1000, 28, 21, Kit.Yellow, TextAnchor.MiddleCenter, 2f));
        }

        static VisualElement Name(VisualElement stage, List<WrestlerSnapshot> team, bool right)
        {
            var lines = L.NameLines(team.ConvertAll(w => w.Name));
            int size = L.NameSize(lines), height = Mathf.RoundToInt(size * 0.92f);
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            At(box, right ? L.StageWidth - L.Margin - L.NameWidth : L.Margin, L.NameBottom - height * lines.Count, L.NameWidth, height * lines.Count);
            for (int i = 0; i < lines.Count; i++)
                box.Add(Words(lines[i], 0, i * height, L.NameWidth, height, size, Kit.Paper, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, 7f));
            stage.Add(box);
            return box;
        }

        // ------------------------------------------------------------------ the panel

        static void Info(VisualElement stage, List<WrestlerSnapshot> team, float x, bool right)
        {
            var anchor = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            string who = string.Join(" and ", team.ConvertAll(w => UiFormat.ArchetypeName(w.Archetype)));
            if (team.Count == 1 && !string.IsNullOrEmpty(team[0].Hometown)) who += " from " + team[0].Hometown;
            stage.Add(Line(who, x, L.InfoTop, L.NameWidth, 30, 23, Kit.Paper, anchor));
            string moves = team.Count > 1 ? "Finishers: " + string.Join(", ", team.ConvertAll(w => w.FinisherName))
                : "Finisher: " + team[0].FinisherName + ".  Signature: " + SignatureMoves.NameFor(team[0]);
            stage.Add(Line(moves, x, L.InfoTop + 30, L.NameWidth, 28, 20, Soft, anchor));
            var traits = new List<string>();
            foreach (var w in team) foreach (var t in w.Traits) { var n = UiFormat.TraitName(t); if (t != Trait.None && !traits.Contains(n)) traits.Add(n); }
            if (traits.Count > 0) stage.Add(Line((traits.Count == 1 ? "Trait: " : "Traits: ") + string.Join(", ", traits), x, L.InfoTop + 58, L.NameWidth, 28, 20, Soft, anchor));
        }

        /// <summary>What there is between them, and how much the crowd wants it.</summary>
        static Label Between(VisualElement stage, MatchConfig cfg, HypeReport hype, string rivalryLine)
        {
            const int x = 700, w = 520;
            string line = !string.IsNullOrEmpty(rivalryLine) ? rivalryLine : cfg.RivalryMeter > 0 ? "Heat is building." : "First meeting. No history.";
            var l = Line(line, x, L.InfoTop - 4, w, 52, 20, Kit.Paper, TextAnchor.MiddleCenter);
            l.style.whiteSpace = WhiteSpace.Normal;
            stage.Add(l);
            stage.Add(Line($"The hype adds {hype.Total:0.0} stars ({Balance.HypeMax:0.0} at most)", x, L.InfoTop + 48, w, 26, 20, Kit.Yellow, TextAnchor.MiddleCenter));
            stage.Add(Line($"Chance to win before any plan, from {Balance.OddsSimulations} simulated matches", x, L.OddsTop - 28, w, 26, 18, Soft, TextAnchor.MiddleCenter));
            return l;
        }

        /// <summary>The odds as one bar the two sides push against. Returns the setter (odds of the left side, first time).</summary>
        static Action<float, bool> OddsBar(VisualElement stage)
        {
            const int width = L.StageWidth - 2 * L.Margin;
            var track = At(Block(UiKit.TeamB), L.Margin, L.OddsTop, width, L.OddsHeight);
            track.style.overflow = Overflow.Hidden;
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.height = Length.Percent(100);
            fill.style.backgroundColor = UiKit.TeamA;
            fill.style.borderRightWidth = 6; fill.style.borderRightColor = Kit.Paper;
            track.Add(fill);
            stage.Add(track);
            var a = Words("", L.Margin + 16, L.OddsTop, 200, L.OddsHeight, 42, Kit.Paper, TextAnchor.MiddleLeft, 4f);
            var b = Words("", L.StageWidth - L.Margin - 216, L.OddsTop, 200, L.OddsHeight, 42, Kit.Paper, TextAnchor.MiddleRight, 4f);
            stage.Add(a); stage.Add(b);
            float shown = 0.5f;
            return (odds, first) =>
            {
                int pa = Mathf.RoundToInt(odds * 100f);
                a.text = pa + "%"; b.text = (100 - pa) + "%";
                Motion.FillBar(fill, shown, odds, first ? 520f : 240f, first ? 480f : 0f);
                shown = odds;
            };
        }

        static void PlanPicker(VisualElement stage, MatchConfig cfg)
        {
            string scouting = GamePlans.Scouting(cfg);
            stage.Add(Line("Your corner says: " + scouting, L.Margin, L.PlanTop - 38, 1430, 32, scouting.Length > Balance.CornerLongHint ? Balance.CornerLongHintSize : Balance.CornerHintSize, Kit.Yellow, TextAnchor.MiddleLeft));

            var cards = new List<(GamePlan plan, Button card, Label text)>();
            void Paint()
            {
                foreach (var (plan, card, text) in cards)
                {
                    bool on = cfg.PlanA == plan;
                    Kit.SetButtonColor(card, on ? Kit.Yellow : CardBg);
                    Kit.SetButtonBorder(card, on ? Kit.Paper : CardEdge, 3);
                    card.style.color = on ? Kit.Ink : Kit.Paper;
                    text.style.color = on ? Kit.Ink : Soft;
                }
            }
            for (int i = 0; i < GamePlans.All.Length; i++)
            {
                var plan = GamePlans.All[i];
                var card = Kit.Button(GamePlans.Name(plan).ToUpperInvariant(), () =>
                {
                    if (cfg.PlanA == plan) return;
                    cfg.PlanA = plan;
                    Paint();
                }, CardBg, Kit.Paper, 26);
                Bare(card);
                At(card, L.Margin + i * (L.PlanWidth + L.PlanGap), L.PlanTop, L.PlanWidth, L.PlanHeight);
                card.style.unityTextAlign = TextAnchor.UpperLeft;
                card.style.paddingLeft = 14; card.style.paddingTop = 8;
                var text = Line(GamePlans.Describe(plan), 14, 42, L.PlanWidth - 28, 62, 17, Soft, TextAnchor.UpperLeft);
                text.style.whiteSpace = WhiteSpace.Normal;
                card.Add(text);
                cards.Add((plan, card, text));
                stage.Add(card);
            }
            Paint();
        }

        // ------------------------------------------------------------------ pieces

        static T At<T>(T e, float x, float y, float w, float h) where T : VisualElement
        {
            e.style.position = Position.Absolute;
            e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
            return e;
        }

        static VisualElement Block(Color c)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            e.style.backgroundColor = c;
            return e;
        }

        static void Bare(VisualElement e)
        {
            e.style.marginLeft = 0; e.style.marginRight = 0; e.style.marginTop = 0; e.style.marginBottom = 0;
        }

        /// <summary>Display-face words in a box, on one line, with an ink outline when they lie on the picture.</summary>
        static Label Words(string text, float x, float y, float w, float h, int size, Color color, TextAnchor anchor, float outline = 0f)
        {
            var l = Line(text, x, y, w, h, size, color, anchor, outline);
            Kit.UseFont(l, Kit.FontRole.Display);
            return l;
        }

        /// <summary>How wide a label's text is on one line, at the size it has now.</summary>
        static float Wide(Label l) => l.MeasureTextSize(l.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;

        /// <summary>Makes the letters smaller, down to <see cref="SmallestLine"/>, until the line fits its box.</summary>
        static void Fit(Label l, int size)
        {
            float room = l.resolvedStyle.width, now = l.resolvedStyle.fontSize;
            if (l.panel == null || float.IsNaN(room) || room < 1f || now < 1f || string.IsNullOrEmpty(l.text)) return;
            float need = Wide(l) * size / now + 2f;
            l.style.fontSize = need <= room ? size : Mathf.Max(Mathf.Min(size, SmallestLine), Mathf.FloorToInt(size * room / need));
        }

        const int SmallestLine = 14;

        /// <summary>Body text in a box, on one line: smaller letters if it is long, cut with "..." only if even that is too long.</summary>
        static Label Line(string text, float x, float y, float w, float h, int size, Color color, TextAnchor anchor, float outline = 0f)
        {
            var l = Kit.Text(text, size, color);
            Kit.UseFont(l, Kit.FontRole.Semi);
            At(l, x, y, w, h);
            Bare(l);
            Kit.Pad(l, 0);
            l.style.unityTextAlign = anchor;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.overflow = outline > 0f ? Overflow.Visible : Overflow.Hidden;
            l.style.textOverflow = outline > 0f ? TextOverflow.Clip : TextOverflow.Ellipsis;
            l.pickingMode = PickingMode.Ignore;
            if (outline <= 0f)
            {
                l.RegisterCallback<GeometryChangedEvent>(_ => Fit(l, size));
                l.RegisterCallback<ChangeEvent<string>>(_ => Fit(l, size));
            }
            if (outline > 0f) { l.style.unityTextOutlineColor = Kit.Ink; l.style.unityTextOutlineWidth = outline; }
            return l;
        }
    }
}
