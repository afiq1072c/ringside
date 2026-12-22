using System;
using System.Collections.Generic;
using Ringside.Data;
using Ringside.Quality;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// Tale of the Tape (after booking, before the bell): portraits, stat bars, trait chips, rivalry status,
    /// pre-match HYPE (MatchQualityScorer.ComputeHype) and HONEST odds from the real sim run
    /// Balance.OddsSimulations times (MonteCarloOdds.WinRateA), never a stat formula.
    /// </summary>
    public static class TaleOfTheTapeScreen
    {
        static VisualElement _current;

        public static bool IsOpen => _current != null;

        public static void Show(MatchConfig cfg, double avgPopularity, string rivalryLine, Action onBell) =>
            Show(cfg, avgPopularity, rivalryLine, onBell, null);

        public static void Show(MatchConfig cfg, double avgPopularity, string rivalryLine, Action onBell, WrestlerLook[] looks, string billing = null)
        {
            Hide();
            HypeReport hype;
            try { hype = MatchQualityScorer.ComputeHype(cfg, avgPopularity) ?? new HypeReport(); }
            catch (Exception e) { Debug.LogException(e); hype = new HypeReport(); }
            double oddsA;
            try { oddsA = MonteCarloOdds.WinRateA(cfg, Balance.OddsSimulations); }
            catch (Exception e) { Debug.LogException(e); oddsA = 0.5; }

            var overlay = UiKit.Overlay("TaleOfTheTape", new Color(0.04f, 0.03f, 0.07f, 0.96f), blocksInput: true);
            overlay.style.alignItems = Align.Center;
            overlay.style.justifyContent = Justify.Center;
            _current = overlay;

            var title = UiKit.Label("TALE OF THE TAPE", 64, UiKit.Gold, true);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.unityTextOutlineColor = UiKit.Ink; title.style.unityTextOutlineWidth = 3;
            overlay.Add(title);
            var sub = Centred(UiKit.Label(StakesLine(cfg, billing), 26, UiKit.Muted, true));
            sub.style.marginBottom = 20; sub.style.maxWidth = 1680;
            overlay.Add(sub);

            var row = UiKit.Row(Justify.Center, Align.FlexStart);
            overlay.Add(row);
            row.Add(Side(cfg.TeamA, cfg.TeamB, UiKit.TeamA, looks, 0));
            row.Add(Middle(cfg, hype, oddsA, rivalryLine));
            row.Add(Side(cfg.TeamB, cfg.TeamA, UiKit.TeamB, looks, 2));

            // One quick, skippable pick. The tutorial is scripted, so it has none.
            if (Balance.GamePlanEnabled && !cfg.Tutorial)
                overlay.Add(PlanPicker(cfg, () => Show(cfg, avgPopularity, rivalryLine, onBell, looks, billing)));

            var bell = UiKit.Button("RING THE BELL", () => { Hide(); onBell?.Invoke(); }, UiKit.ButtonHot, 40, 420);
            bell.style.marginTop = 18;
            overlay.Add(bell);
            UiKit.Pop(row, 0.35f);
        }

        static VisualElement PlanPicker(MatchConfig cfg, Action refresh)
        {
            var box = UiKit.Column(Align.Center);
            box.style.marginTop = 14;
            box.Add(Centred(UiKit.Label(GamePlans.Scouting(cfg.TeamA, cfg.TeamB), 22, UiKit.Gold, true)));
            var row = UiKit.Row(Justify.Center);
            row.style.marginTop = 6;
            foreach (var p in GamePlans.All)
            {
                var plan = p;
                var b = UiKit.Button(GamePlans.Name(p).ToUpperInvariant(), () => { cfg.PlanA = plan; refresh(); },
                                     cfg.PlanA == p ? UiKit.ButtonHot : UiKit.PanelBg, 20, 250);
                b.style.marginLeft = 5; b.style.marginRight = 5;
                b.tooltip = GamePlans.Describe(p);
                row.Add(b);
            }
            box.Add(row);
            box.Add(Centred(UiKit.Label(GamePlans.Describe(cfg.PlanA), 18, UiKit.Muted)));
            return box;
        }

        public static void Hide()
        {
            _current?.RemoveFromHierarchy();
            _current = null;
        }

        static string StakesLine(MatchConfig cfg, string billing)
        {
            string[] tiers = { "Backyard", "Regional Indies", "Mid-size Promotion", "Big Promotion" };
            string stakes = billing != null ? billing : cfg.Stakes == Stakes.Standard ? (cfg.IsTag ? "Tag Team Match" : "Singles Match") :
                cfg.Stakes == Stakes.Title ? "TITLE MATCH" : cfg.Stakes == Stakes.Grudge ? "GRUDGE MATCH" : "Tournament";
            string arena = string.IsNullOrEmpty(cfg.ArenaName) ? "" : " | " + cfg.ArenaName;
            string rules = cfg.Stipulation == MatchStipulation.TwoOutOfThreeFalls ? " | 2 out of 3 falls"
                         : cfg.Stipulation == MatchStipulation.Hardcore ? " | HARDCORE"
                         : cfg.Stipulation == MatchStipulation.IronMan ? " | IRON MAN" : "";
            return tiers[Mathf.Clamp(cfg.Tier, 0, 3)] + " | " + stakes + rules + arena;
        }

        static VisualElement Side(List<WrestlerSnapshot> team, List<WrestlerSnapshot> other, Color color, WrestlerLook[] looks, int slotBase)
        {
            var w = team[0]; var o = other[0];
            var col = UiKit.Box(UiKit.PanelBg, 18, 22);
            UiKit.Border(col, 4, color);
            col.style.width = 560;
            col.style.alignItems = Align.Center;

            var portraits = UiKit.Row(Justify.Center, Align.FlexEnd);
            for (int i = 0; i < team.Count; i++)
            {
                var look = looks != null && slotBase + i < looks.Length && looks[slotBase + i] != null ? looks[slotBase + i] : WrestlerLook.FromName(team[i].Name, team[i].Archetype);
                portraits.Add(Portrait(look, color, i == 0 ? 1f : 0.75f));
            }
            col.Add(portraits);

            string names = team.Count == 2 ? team[0].Name + " & " + team[1].Name : w.Name;
            var n = UiKit.Label(names.ToUpperInvariant(), team.Count == 2 ? 30 : 40, color, true);
            n.style.unityTextAlign = TextAnchor.MiddleCenter;
            col.Add(n);
            col.Add(Centred(UiKit.Label(Ringside.UI.UiFormat.ArchetypeName(w.Archetype) + "  |  Finisher: " + w.FinisherName, 20, UiKit.Muted, true)));
            col.Add(Centred(UiKit.Label("Signature: " + SignatureMoves.NameFor(w), 18, UiKit.Muted, true)));
            if (!string.IsNullOrEmpty(w.Hometown)) col.Add(UiKit.Label("From " + w.Hometown, 18, UiKit.Muted));

            var stats = UiKit.Column(Align.Stretch);
            stats.style.marginTop = 14; stats.style.width = 480;
            Stat(stats, "POWER", w.Power, o.Power, color);
            Stat(stats, "SPEED", w.Speed, o.Speed, color);
            Stat(stats, "TOUGHNESS", w.Toughness, o.Toughness, color);
            Stat(stats, "CHARISMA", w.Charisma, o.Charisma, color);
            Stat(stats, "STAMINA", w.Stamina, o.Stamina, color);
            col.Add(stats);

            var chips = UiKit.Row(Justify.Center);
            chips.style.flexWrap = Wrap.Wrap;
            chips.style.marginTop = 12; chips.style.width = 500;
            foreach (var t in w.Traits) if (t != Trait.None) chips.Add(UiKit.Chip(Words(t.ToString()), PrimitiveDarken(color)));
            if (w.Traits.Count == 0) chips.Add(UiKit.Chip("No traits yet", new Color(0.3f, 0.3f, 0.35f)));
            col.Add(chips);
            return col;
        }

        static Color PrimitiveDarken(Color c) => new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, 1f);

        static void Stat(VisualElement parent, string label, int value, int other, Color color)
        {
            var row = UiKit.Row(Justify.SpaceBetween);
            row.style.marginBottom = 6;
            var l = UiKit.Label(label, 20, Color.white, true);
            l.style.width = 150;
            row.Add(l);
            row.Add(UiKit.Bar(250, 20, value >= other ? color : PrimitiveDarken(color), out var fill));
            UiKit.SetBar(fill, value / 100f);
            var v = UiKit.Label(value.ToString(), 22, value > other ? UiKit.Gold : Color.white, true);
            v.style.width = 50; v.style.unityTextAlign = TextAnchor.MiddleRight;
            row.Add(v);
            parent.Add(row);
        }

        /// <summary>Colored placeholder portrait (head + torso). SPRITE SWAP POINT: WrestlerData.Portrait goes here.</summary>
        static VisualElement Portrait(WrestlerLook look, Color frame, float scale)
        {
            float s = 170 * scale;
            var box = new VisualElement();
            box.style.width = s; box.style.height = s; box.style.marginLeft = 6; box.style.marginRight = 6;
            box.style.backgroundColor = PrimitiveDarken(frame);
            UiKit.Border(box, 4, UiKit.Ink); UiKit.Radius(box, 14);
            box.style.overflow = Overflow.Hidden;
            box.style.alignItems = Align.Center;
            box.style.justifyContent = Justify.FlexEnd;

            var head = new VisualElement();
            head.style.width = s * 0.48f; head.style.height = s * 0.46f;
            head.style.backgroundColor = look.Head == HeadVariant.Mask ? look.Secondary : look.Skin;
            UiKit.Border(head, 4, UiKit.Ink); UiKit.Radius(head, 8);
            head.style.marginBottom = -4;
            if (look.Head == HeadVariant.ShortHair || look.Head == HeadVariant.LongHair || look.Head == HeadVariant.Mohawk)
            {
                var hair = new VisualElement();
                hair.style.height = look.Head == HeadVariant.Mohawk ? s * 0.08f : s * 0.12f;
                hair.style.backgroundColor = look.Hair;
                if (look.Head == HeadVariant.Mohawk) { hair.style.width = s * 0.1f; hair.style.alignSelf = Align.Center; }
                head.Add(hair);
            }
            var eyes = UiKit.Row(Justify.SpaceAround);
            eyes.style.marginTop = s * 0.08f;
            for (int i = 0; i < 2; i++)
            {
                var eye = new VisualElement();
                eye.style.width = s * 0.05f; eye.style.height = s * 0.09f;
                eye.style.backgroundColor = UiKit.Ink;
                eyes.Add(eye);
            }
            head.Add(eyes);
            box.Add(head);

            var torso = new VisualElement();
            torso.style.width = s * 0.78f; torso.style.height = s * 0.42f;
            torso.style.backgroundColor = look.Skin;
            UiKit.Border(torso, 4, UiKit.Ink);
            torso.style.borderTopLeftRadius = 18; torso.style.borderTopRightRadius = 18;
            torso.style.justifyContent = Justify.FlexEnd;
            var trunks = new VisualElement();
            trunks.style.height = s * 0.14f;
            trunks.style.backgroundColor = look.Primary;
            torso.Add(trunks);
            box.Add(torso);
            return box;
        }

        static VisualElement Middle(MatchConfig cfg, HypeReport hype, double oddsA, string rivalryLine)
        {
            var col = UiKit.Column(Align.Center);
            col.style.width = 520; col.style.marginLeft = 20; col.style.marginRight = 20;
            var vs = UiKit.Label("VS", 110, Color.white, true);
            vs.style.unityTextOutlineColor = UiKit.Ink; vs.style.unityTextOutlineWidth = 4;
            col.Add(vs);

            var rivalry = UiKit.Box(UiKit.PanelBg, 14, 14);
            rivalry.style.width = 480; rivalry.style.alignItems = Align.Center;
            UiKit.Border(rivalry, 3, UiKit.Ink);
            rivalry.Add(UiKit.Label("RIVALRY", 18, UiKit.Muted, true));
            var rl = UiKit.Label(string.IsNullOrEmpty(rivalryLine) ? (cfg.RivalryMeter > 0 ? "Heat is building." : "First meeting. No history.") : rivalryLine, 22, Color.white);
            rl.style.unityTextAlign = TextAnchor.MiddleCenter;
            rivalry.Add(rl);
            rivalry.Add(UiKit.Bar(400, 16, new Color(0.95f, 0.35f, 0.25f), out var heat));
            UiKit.SetBar(heat, cfg.RivalryMeter / 100f);
            col.Add(rivalry);

            var hypeBox = UiKit.Box(UiKit.PanelBg, 14, 14);
            hypeBox.style.width = 480; hypeBox.style.marginTop = 14; hypeBox.style.alignItems = Align.Center;
            UiKit.Border(hypeBox, 3, UiKit.Ink);
            hypeBox.Add(UiKit.Label("PRE-MATCH HYPE", 18, UiKit.Muted, true));
            hypeBox.Add(UiKit.Label($"{hype.Total:0.0} / {Balance.HypeMax:0.0}", 54, UiKit.Gold, true));
            hypeBox.Add(UiKit.Label($"rivalry {hype.Rivalry:0.0}  stakes {hype.Stakes:0.0}  crowd {hype.Crowd:0.0}  moment {hype.CareerMoment:0.0}", 18, UiKit.Muted));
            if (cfg.CareerMomentFlag && !string.IsNullOrEmpty(cfg.CareerMomentLabel)) hypeBox.Add(UiKit.Label(cfg.CareerMomentLabel, 20, Color.white, true));
            col.Add(hypeBox);

            var odds = UiKit.Box(UiKit.PanelBg, 14, 14);
            odds.style.width = 480; odds.style.marginTop = 14; odds.style.alignItems = Align.Center;
            UiKit.Border(odds, 3, UiKit.Ink);
            odds.Add(UiKit.Label($"THE ODDS ({Balance.OddsSimulations} simulated matches)", 18, UiKit.Muted, true));
            int pa = Mathf.RoundToInt((float)oddsA * 100f);
            var pct = UiKit.Row(Justify.SpaceBetween);
            pct.style.width = 420;
            pct.Add(UiKit.Label(pa + "%", 40, UiKit.TeamA, true));
            pct.Add(UiKit.Label((100 - pa) + "%", 40, UiKit.TeamB, true));
            odds.Add(pct);
            var bar = UiKit.Bar(420, 22, UiKit.TeamA, out var fill, UiKit.TeamB);
            UiKit.SetBar(fill, (float)oddsA);
            odds.Add(bar);
            col.Add(odds);
            return col;
        }

        static Label Centred(Label l)
        {
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            return l;
        }

        static string Words(string s)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++) { if (i > 0 && char.IsUpper(s[i])) sb.Append(' '); sb.Append(s[i]); }
            return sb.ToString();
        }
    }
}
