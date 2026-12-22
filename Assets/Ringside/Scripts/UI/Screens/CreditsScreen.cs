using System;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Credits and licences for what ships in the game. Keep in step with the SOURCES.md files under
    /// Resources/Ringside. Anything whose commercial licence isn't confirmed says so.
    /// </summary>
    public sealed class CreditsScreen : UiScreen
    {
        readonly Action _back;
        public CreditsScreen(Action back) { _back = back; }

        public override bool OnBack() { _back?.Invoke(); return true; }

        protected override void Build(VisualElement root)
        {
            UiKit.Pad(root, 28);
            var top = UiKit.Row();
            top.Add(UiKit.Headline("CREDITS", 56));
            top.Add(UiKit.Grow());
            top.Add(UiKit.Button("Done", () => _back?.Invoke(), UiKit.Yellow, null, 22));
            root.Add(top);

            var scroll = UiKit.Scroll();
            root.Add(scroll);
            var col = UiKit.Column();
            col.style.maxWidth = 900;
            scroll.Add(col);

            Section(col, "Music",
                "Pixabay Content License (commercial use allowed, credit not required):",
                "Menu: audioera, \"Sport Sports Hip Hop\"; ikoliks, \"Power Hip Hop\"",
                "Entrances: alexgrohl, \"Motivation Sport Epic Rock Anthem\" and \"Fireman Hard Rock\"; alex-morgan, \"Heavy Hard Rock\"",
                "Matches: atlasaudio, \"Action Rock Trailer\"; the_mountain, \"Energetic\"",
                "Training: kulakovka, \"Oldschool Workout\"        Sting: prettyjohn1, \"Rock Power\"",
                "\"Final Boss: Before It Has Begun\" by afiq, made with Treblo. Treblo's terms give the maker the song and allow commercial use; they don't promise it can be copyrighted.");
            Section(col, "Sound effects",
                "Bell, impacts, crowd and finisher sting: made in code for Ringside. No third-party samples.");
            Section(col, "Fonts",
                "Bebas Neue, \u00A9 2010 Dharma Type. SIL Open Font License 1.1.",
                "Outfit, \u00A9 2021 The Outfit Project Authors. SIL Open Font License 1.1.");
            Section(col, "Art and animation",
                "Wrestlers: drawn in code and rendered with Blender for Ringside.",
                "Some motion comes from the CMU Graphics Lab Motion Capture Database (mocap.cs.cmu.edu), which allows use in commercial products. The database was created with funding from NSF EIA-0196217.",
                "Scene stills: made with Google Flow. LICENCE NOT CONFIRMED for commercial use.");
            Section(col, "Tools",
                "Made with Unity. Unity\u00AE is a trademark of Unity Technologies.",
                "Blender (sprite rendering). Python, NumPy, SciPy and FFmpeg (sound synthesis). These are tools; they don't ship with the game.");
        }

        static void Section(VisualElement col, string title, params string[] lines)
        {
            var card = UiKit.Card(UiKit.Paper, 18);
            card.Add(UiKit.Section(title));
            foreach (var line in lines) card.Add(UiKit.Text(line, 15));
            col.Add(card);
        }
    }
}
