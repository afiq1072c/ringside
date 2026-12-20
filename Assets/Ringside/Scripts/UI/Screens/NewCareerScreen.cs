using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Data;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>New Career: name, look, archetype (stat preview + starting-trait pick), manager framing, difficulty, simple mode.</summary>
    public sealed class NewCareerScreen : UiScreen
    {
        public override bool OnBack() { App.ShowTitle(); return true; }

        string _name = "";
        string _finisher = "";
        string _signature = "";
        int _look;
        Archetype _arch = Archetype.Powerhouse;
        Trait _trait = StartingTraits.Default(Archetype.Powerhouse);
        ManagerFraming _framing = ManagerFraming.NeverGoodEnough;
        Difficulty _difficulty;
        bool _simple;
        bool _initialized;
        int _storySeed = Environment.TickCount;
        string _hometown, _dream, _fear, _taunt;

        static readonly Dictionary<Archetype, WrestlerState> PreviewCache = new Dictionary<Archetype, WrestlerState>();

        static WrestlerState Preview(Archetype a)
        {
            if (PreviewCache.TryGetValue(a, out var w)) return w;
            try
            {
                // The career's own rookie builder: exact starting stats + traits for this archetype.
                var cm = CareerManager.NewCareer(new CareerOptions { Seed = 1 + (int)a, Archetype = a, Name = "Preview" });
                w = cm.Player;
            }
            catch (Exception e) { Debug.LogException(e); w = new WrestlerState { Archetype = a }; }
            PreviewCache[a] = w;
            return w;
        }

        void RollStory()
        {
            var rng = new System.Random(_storySeed);
            _hometown = Pick(rng, PresetWrestlers.Hometowns, "Scranton");
            _dream = Pick(rng, PresetWrestlers.Dreams, "main-event the Grand Dome");
            _fear = Pick(rng, PresetWrestlers.Fears, "ending up like his old man");
            _taunt = Pick(rng, PresetWrestlers.Taunts, "beats his chest twice");
        }

        static string Pick(System.Random rng, string[] arr, string fallback) => arr != null && arr.Length > 0 ? arr[rng.Next(arr.Length)] : fallback;

        protected override void Build(VisualElement root)
        {
            if (!_initialized)
            {
                _initialized = true;
                _difficulty = App.Settings.DefaultDifficulty;
                _simple = App.Settings.DefaultSimpleMode;
                RollStory();
            }
            UiKit.Pad(root, 28);

            var top = UiKit.Row();
            top.Add(UiKit.Headline("NEW CAREER", 56));
            top.Add(UiKit.Grow());
            top.Add(UiKit.Button("Back", App.ShowTitle, UiKit.Paper));
            root.Add(top);

            var scroll = UiKit.Scroll();
            root.Add(scroll);
            var cols = UiKit.Row();
            cols.style.alignItems = Align.FlexStart;
            cols.style.flexWrap = Wrap.NoWrap;
            scroll.Add(cols);

            // ---------------- left: identity + look
            var left = UiKit.Card(UiKit.Paper, 18);
            left.style.width = 440; left.style.marginRight = 16;
            cols.Add(left);
            left.Add(UiKit.Section("Your wrestler"));
            var nameField = UiKit.Field(_name, 28);
            nameField.RegisterValueChangedCallback(e => _name = e.newValue);
            left.Add(nameField);
            left.Add(UiKit.Text("Leave blank for a random ring name.", 13, UiKit.Muted));
            left.Add(UiKit.Spacer(8));
            left.Add(UiKit.Section("Finisher name (optional)"));
            var finField = UiKit.Field(_finisher, 28);
            finField.RegisterValueChangedCallback(e => _finisher = e.newValue);
            left.Add(finField);
            left.Add(UiKit.Spacer(6));
            left.Add(UiKit.Section("Signature move (optional)"));
            var sigField = UiKit.Field(_signature, 28);
            sigField.RegisterValueChangedCallback(e => _signature = e.newValue);
            left.Add(sigField);
            string example = SignatureMoves.DefaultName(string.IsNullOrWhiteSpace(_name) ? "Rookie" : _name, _arch, _finisher);
            left.Add(UiKit.Text("Their trademark big move, called on the HUD and by the commentators. Leave blank for a " +
                                UiFormat.ArchetypeName(_arch) + " default (like \u201C" + example + "\u201D).", 13, UiKit.Muted));

            left.Add(UiKit.Spacer(10));
            left.Add(UiKit.Section("Look"));
            var lookRow = UiKit.Row();
            lookRow.style.flexWrap = Wrap.NoWrap;
            lookRow.Add(UiKit.Button("<", () => { _look = (_look + 5) % 6; Refresh(); }, UiKit.Paper, null, 24));
            var stage = new VisualElement();
            stage.style.backgroundColor = new Color(0.86f, 0.82f, 0.95f);
            UiKit.Border(stage, 3, UiKit.Ink); UiKit.Radius(stage, 10); UiKit.Pad(stage, 10);
            stage.Add(LookPreview.Build(WrestlerLook.Variant(_look)));
            lookRow.Add(stage);
            lookRow.Add(UiKit.Button(">", () => { _look = (_look + 1) % 6; Refresh(); }, UiKit.Paper, null, 24));
            left.Add(lookRow);
            left.Add(UiKit.Text("Look " + (_look + 1) + " of 6 (placeholder art)", 13, UiKit.Muted));

            left.Add(UiKit.Spacer(10));
            left.Add(UiKit.Section("Their story"));
            left.Add(UiKit.KeyValue("Hometown", _hometown));
            left.Add(UiKit.KeyValue("Dream", _dream));
            left.Add(UiKit.KeyValue("Fear", _fear));
            left.Add(UiKit.KeyValue("Taunt", _taunt));
            left.Add(UiKit.Button("Reroll story", () => { _storySeed++; RollStory(); Refresh(); }, UiKit.PaperDim, null, 15));

            // ---------------- right: archetype, framing, difficulty
            var right = UiKit.Column();
            right.style.flexGrow = 1;
            cols.Add(right);

            var archCard = UiKit.Card(UiKit.Paper, 18);
            right.Add(archCard);
            archCard.Add(UiKit.Section("Archetype"));
            var archRow = UiKit.Row();
            foreach (Archetype a in Enum.GetValues(typeof(Archetype)))
            {
                var aa = a;
                archRow.Add(UiKit.Button(UiFormat.ArchetypeName(a), () => { if (_arch != aa) { _arch = aa; _trait = StartingTraits.Default(aa); } Refresh(); }, a == _arch ? UiKit.Red : UiKit.PaperDim, a == _arch ? UiKit.Paper : UiKit.Ink, 20));
            }
            archCard.Add(archRow);
            archCard.Add(UiKit.Text(UiFormat.ArchetypeBlurb(_arch), 17));
            var pw = Preview(_arch);
            var statsRow = UiKit.Row(); statsRow.style.alignItems = Align.FlexStart; statsRow.style.marginTop = 8;
            var stats = UiKit.Column(); stats.style.marginRight = 24;
            foreach (StatType st in Enum.GetValues(typeof(StatType)))
                stats.Add(UiKit.Bar(UiFormat.StatName(st), pw.Stat(st) / 100f, UiFormat.StatColor(st), 220, pw.Stat(st).ToString()));
            statsRow.Add(stats);
            var traits = UiKit.Column();
            traits.style.flexShrink = 1;
            traits.Add(UiKit.Section("Starting trait (pick one)"));
            foreach (var t in StartingTraits.For(_arch))
            {
                var tt = t;
                bool on = t == _trait;
                var tb = UiKit.Button(UiFormat.TraitName(t), () => { _trait = tt; Refresh(); }, on ? UiKit.Yellow : UiKit.PaperDim, null, 17);
                tb.style.unityTextAlign = TextAnchor.MiddleLeft;
                traits.Add(tb);
                traits.Add(UiKit.Text(UiFormat.TraitBlurb(t), 14, on ? UiKit.Ink : UiKit.Muted));
            }
            traits.Add(UiKit.Section("Finish"));
            traits.Add(UiKit.Text(pw.FinisherType == FinishType.Submission ? "Submission" : "Pinfall", 15));
            statsRow.Add(traits);
            archCard.Add(statsRow);

            var frameCard = UiKit.Card(UiKit.Paper, 18);
            right.Add(frameCard);
            frameCard.Add(UiKit.Section("Who are you to them?"));
            foreach (ManagerFraming f in Enum.GetValues(typeof(ManagerFraming)))
            {
                var ff = f;
                var b = UiKit.Button("\u201C" + UiFormat.FramingLine(f) + "\u201D", () => { _framing = ff; Refresh(); }, f == _framing ? UiKit.Yellow : UiKit.PaperDim, null, 18);
                b.style.unityTextAlign = TextAnchor.MiddleLeft;
                frameCard.Add(b);
            }
            frameCard.Add(UiKit.Text("Colors the falls and the Final Match arc.", 13, UiKit.Muted));

            var diffCard = UiKit.Card(UiKit.Paper, 18);
            right.Add(diffCard);
            diffCard.Add(UiKit.Section("Difficulty"));
            var dRow = UiKit.Row();
            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
            {
                var dd = d;
                dRow.Add(UiKit.Button(d.ToString(), () => { _difficulty = dd; Refresh(); }, d == _difficulty ? UiKit.Blue : UiKit.PaperDim, d == _difficulty ? UiKit.Paper : UiKit.Ink));
            }
            diffCard.Add(dRow);
            diffCard.Add(UiKit.Text(UiFormat.DifficultyBlurb(_difficulty), 15, UiKit.Muted));
            diffCard.Add(UiKit.Spacer(8));
            diffCard.Add(UiKit.Button("Simple mode: " + (_simple ? "ON" : "OFF"), () => { _simple = !_simple; Refresh(); }, _simple ? UiKit.Green : UiKit.PaperDim));
            diffCard.Add(UiKit.Text("Simple mode auto-plays every week and shows only results, stars and highlights. You still choose at every Fall.", 14, UiKit.Muted));

            var go = UiKit.Button("STEP INTO THE RING", StartCareer, UiKit.Red, UiKit.Paper, 30);
            go.style.minHeight = 70; go.style.marginTop = 6;
            UiKit.Border(go, 5, UiKit.Ink);
            right.Add(go);
        }

        void StartCareer()
        {
            App.Settings.DefaultDifficulty = _difficulty;
            App.Settings.DefaultSimpleMode = _simple;
            App.Settings.Save();
            var o = new CareerOptions
            {
                Seed = (int)(DateTime.UtcNow.Ticks & 0x7FFFFFFF) ^ Environment.TickCount,
                Name = (_name ?? "").Trim(),
                FinisherName = (_finisher ?? "").Trim(),
                SignatureName = (_signature ?? "").Trim(),
                Archetype = _arch,
                StartingTrait = _trait,
                LookVariant = _look,
                Framing = _framing,
                Difficulty = _difficulty,
                SimpleMode = _simple,
                Hometown = _hometown, Dream = _dream, Fear = _fear, Taunt = _taunt,
            };
            App.StartNewCareer(o);
        }
    }
}
