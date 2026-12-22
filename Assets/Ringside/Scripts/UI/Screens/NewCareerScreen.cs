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
        string _nick = "";
        LookChoice _choice = WrestlerLook.ChoiceFromVariant(0);
        Archetype _arch = Archetype.Powerhouse;
        Trait _trait = StartingTraits.Default(Archetype.Powerhouse);
        ManagerFraming _framing = ManagerFraming.NeverGoodEnough;
        Difficulty _difficulty;
        bool _simple;
        bool _dojo;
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
            var quick = UiKit.Button("QUICK START: random rookie", QuickStart, UiKit.Yellow, null, 22);
            quick.tooltip = "Skip all of this: a random wrestler, straight to your first match.";
            top.Add(quick);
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
            left.Add(UiKit.Spacer(6));
            left.Add(UiKit.Section("Nickname (optional)"));
            var nickField = UiKit.Field(_nick, 24);
            nickField.RegisterValueChangedCallback(e => _nick = e.newValue);
            left.Add(nickField);
            var nickRow = UiKit.Row();
            nickRow.Add(UiKit.Button("Roll a nickname", () => { var n = PresetWrestlers.Nicknames; _nick = n[UnityEngine.Random.Range(0, n.Length)]; Refresh(); }, UiKit.PaperDim, null, 15));
            if (!string.IsNullOrEmpty(_nick)) nickRow.Add(UiKit.Button("Clear", () => { _nick = ""; Refresh(); }, UiKit.PaperDim, null, 15));
            left.Add(nickRow);
            left.Add(UiKit.Text("Shows under your name on the hub, like \u201C" + (string.IsNullOrEmpty(_nick) ? "The Hammer" : _nick) + "\u201D.", 13, UiKit.Muted));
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
            var blurbRow = UiKit.Row(); blurbRow.style.flexWrap = Wrap.NoWrap; blurbRow.style.alignItems = Align.FlexStart;
            var blurb = UiKit.Column(); blurb.style.flexShrink = 1; blurb.style.flexGrow = 1;
            blurb.Add(UiKit.Text(UiFormat.ArchetypeBlurb(_arch), 17));
            blurb.Add(UiKit.Text("Body: " + BodyName(_arch, WrestlerLook.FromChoice(_choice, 0).Body) + ". Pick your gear and colours below; the sprite follows.", 14, UiKit.Muted));
            blurbRow.Add(blurb);
            var archStage = new VisualElement();
            archStage.style.backgroundColor = new Color(0.86f, 0.82f, 0.95f);
            UiKit.Border(archStage, 3, UiKit.Ink); UiKit.Radius(archStage, 10); UiKit.Pad(archStage, 8);
            archStage.style.marginLeft = 12;
            archStage.Add(LookPreview.Build(WrestlerLook.FromChoice(_choice, 0), 0.9f, _arch, _name?.Trim()));
            blurbRow.Add(archStage);
            archCard.Add(blurbRow);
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

            right.Add(GearCard());

            var pathCard = UiKit.Card(UiKit.Paper, 18);
            right.Add(pathCard);
            pathCard.Add(UiKit.Section("Where do they start?"));
            var pathRow = UiKit.Row();
            pathRow.Add(UiKit.Button("Open road", () => { _dojo = false; Refresh(); }, !_dojo ? UiKit.Blue : UiKit.PaperDim, !_dojo ? UiKit.Paper : UiKit.Ink));
            pathRow.Add(UiKit.Button("Young Lion dojo", () => { _dojo = true; Refresh(); }, _dojo ? UiKit.Blue : UiKit.PaperDim, _dojo ? UiKit.Paper : UiKit.Ink));
            pathCard.Add(pathRow);
            pathCard.Add(UiKit.Text(_dojo ? "Learn the hard way: wrestle seniors who will mostly beat you. Losses cost nothing. Good matches earn the dojo's respect and a head start when you graduate."
                                          : "Straight into the backyard scene: take offers, win, climb.", 15, UiKit.Muted));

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

        static string BodyName(Archetype a, BodyKind k)
        {
            if (k == BodyKind.Auto) k = a == Archetype.Powerhouse ? BodyKind.Heavy : a == Archetype.HighFlyer ? BodyKind.Light : BodyKind.Standard;
            return k == BodyKind.Heavy ? "heavy" : k == BodyKind.Light ? "light and quick" : "standard";
        }

        // ------------------------------------------------------------------ gear and colours

        VisualElement GearCard()
        {
            var card = UiKit.Card(UiKit.Paper, 18);
            card.Add(UiKit.Section("Gear and colours"));
            var look = WrestlerLook.FromChoice(_choice, 0);
            var top = UiKit.Row(); top.style.flexWrap = Wrap.NoWrap; top.style.alignItems = Align.FlexStart;
            var stage = new VisualElement();
            stage.style.backgroundColor = new Color(0.86f, 0.82f, 0.95f);
            UiKit.Border(stage, 3, UiKit.Ink); UiKit.Radius(stage, 10); UiKit.Pad(stage, 10);
            stage.Add(LookPreview.Build(look, 1.15f, _arch, _name?.Trim()));
            top.Add(stage);

            var col = UiKit.Column(); col.style.marginLeft = 16; col.style.flexGrow = 1; col.style.flexShrink = 1;
            col.Add(UiKit.Text("Start from a preset, then tweak.", 14, UiKit.Muted));
            var presets = UiKit.Row();
            for (int i = 0; i < 6; i++)
            {
                int ii = i;
                presets.Add(UiKit.Button((i + 1).ToString(), () => { _choice = WrestlerLook.ChoiceFromVariant(ii); _look = ii; Refresh(); }, UiKit.PaperDim, null, 16));
            }
            presets.Add(UiKit.Button("Randomise", RandomiseLook, UiKit.Yellow, null, 16));
            col.Add(presets);

            col.Add(UiKit.Section("Head"));
            col.Add(Choices(new[] { "Bald", "Short hair", "Mohawk", "Long hair", "Mask" }, _choice.Head, i => _choice.Head = i));
            col.Add(UiKit.Section("Gear"));
            col.Add(Choices(new[] { "Auto", "Trunks", "Tights", "Singlet", "Bodysuit" }, _choice.Gear, i => _choice.Gear = i));
            col.Add(UiKit.Section("Body"));
            col.Add(Choices(new[] { "Auto", "Light", "Standard", "Heavy" }, _choice.Body, i => _choice.Body = i));
            top.Add(col);
            card.Add(top);

            card.Add(UiKit.Section("Main colour (trunks, tights, singlet)"));
            card.Add(Swatches(WrestlerLook.GearColorCount, WrestlerLook.GearColorAt, _choice.Primary, i => _choice.Primary = i));
            card.Add(UiKit.Section("Trim colour (boots, tape, mask)"));
            card.Add(Swatches(WrestlerLook.GearColorCount, WrestlerLook.GearColorAt, _choice.Secondary, i => _choice.Secondary = i));
            card.Add(UiKit.Section("Skin"));
            card.Add(Swatches(WrestlerLook.SkinCount, WrestlerLook.SkinAt, _choice.Skin, i => _choice.Skin = i));
            card.Add(UiKit.Section("Hair"));
            card.Add(Swatches(WrestlerLook.HairCount, WrestlerLook.HairAt, _choice.Hair, i => _choice.Hair = i));
            card.Add(UiKit.Section("Knee pads"));
            var padRow = UiKit.Row();
            padRow.Add(UiKit.Button("Match boots", () => { _choice.CustomPads = false; Refresh(); }, !_choice.CustomPads ? UiKit.Yellow : UiKit.PaperDim, null, 15));
            padRow.Add(UiKit.Button("Pick a colour", () => { _choice.CustomPads = true; Refresh(); }, _choice.CustomPads ? UiKit.Yellow : UiKit.PaperDim, null, 15));
            card.Add(padRow);
            if (_choice.CustomPads) card.Add(Swatches(WrestlerLook.GearColorCount, WrestlerLook.GearColorAt, _choice.Pads, i => _choice.Pads = i));
            return card;
        }

        VisualElement Choices(string[] labels, int current, Action<int> set)
        {
            var row = UiKit.Row();
            for (int i = 0; i < labels.Length; i++)
            {
                int ii = i;
                bool on = i == current;
                row.Add(UiKit.Button(labels[i], () => { set(ii); _choice.Custom = true; Refresh(); }, on ? UiKit.Red : UiKit.PaperDim, on ? UiKit.Paper : UiKit.Ink, 15));
            }
            return row;
        }

        VisualElement Swatches(int count, Func<int, Color> colorAt, int current, Action<int> set)
        {
            var row = UiKit.Row();
            for (int i = 0; i < count; i++)
            {
                int ii = i;
                var b = UiKit.Button("", () => { set(ii); _choice.Custom = true; Refresh(); }, colorAt(i), null, 12);
                b.style.width = 34; b.style.height = 34; b.style.minHeight = 34; b.style.minWidth = 34;
                b.style.paddingLeft = 0; b.style.paddingRight = 0; b.style.paddingTop = 0; b.style.paddingBottom = 0;
                b.style.marginLeft = 3; b.style.marginRight = 3; b.style.marginTop = 3; b.style.marginBottom = 3;
                UiKit.Border(b, i == current ? 6 : 3, i == current ? UiKit.Red : UiKit.Ink);
                row.Add(b);
            }
            return row;
        }

        /// <summary>Everything rolled for the player (difficulty and simple mode stay as they were last picked).</summary>
        void QuickStart()
        {
            var r = new System.Random(Environment.TickCount);
            var archetypes = (Archetype[])Enum.GetValues(typeof(Archetype));
            var framings = (ManagerFraming[])Enum.GetValues(typeof(ManagerFraming));
            _name = _nick = _finisher = _signature = "";
            _arch = archetypes[r.Next(archetypes.Length)];
            _trait = StartingTraits.Default(_arch);
            _framing = framings[r.Next(framings.Length)];
            _look = r.Next(6);
            _choice = WrestlerLook.ChoiceFromVariant(_look);
            _dojo = false;
            _storySeed = r.Next();
            RollStory();
            StartCareer();
        }

        void RandomiseLook()
        {
            var r = new System.Random(Environment.TickCount);
            _choice = new LookChoice
            {
                Custom = true,
                Skin = r.Next(WrestlerLook.SkinCount), Hair = r.Next(WrestlerLook.HairCount),
                Primary = r.Next(WrestlerLook.GearColorCount), Secondary = r.Next(WrestlerLook.GearColorCount),
                Head = r.Next(5), Gear = r.Next(5), Body = r.Next(4),
            };
            if (_choice.Secondary == _choice.Primary) _choice.Secondary = (_choice.Primary + 5) % WrestlerLook.GearColorCount;
            Refresh();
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
                Look = _choice,
                Nickname = (_nick ?? "").Trim(),
                Framing = _framing,
                Difficulty = _difficulty,
                SimpleMode = _simple,
                YoungLion = _dojo,
                Hometown = _hometown, Dream = _dream, Fear = _fear, Taunt = _taunt,
            };
            App.StartNewCareer(o);
        }
    }
}
