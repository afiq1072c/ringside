using System;
using Ringside.Career;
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
                "Red Boots score (theme, menus, entrance themes, match music, comeback, stings) by vainerd, made with Treblo. Treblo's terms give the maker the songs and allow commercial use; they don't promise they can be copyrighted.",
                "\"Final Boss: Before It Has Begun\" by vainerd, made with Treblo.",
                "Pixabay Content License (commercial use allowed, credit not required):",
                "Fight intro: audioera, \"Sport Rock Energetic Intro\"");
            Section(col, "Sound effects",
                "Bell, impacts, crowd and finisher sting: made in code for Red Boots. No third-party samples.",
                "The story's score, wind, rain, phone and van: made in code for Red Boots.");
            Section(col, "Fonts",
                "Jersey 10, \u00A9 2023 The Soft Type Project Authors. SIL Open Font License 1.1.",
                "Outfit, \u00A9 2021 The Outfit Project Authors. SIL Open Font License 1.1.");
            Section(col, "Art and animation",
                "Wrestlers: drawn in code and rendered with Blender for Red Boots.",
                "Some motion comes from the CMU Graphics Lab Motion Capture Database (mocap.cs.cmu.edu), which allows use in commercial products. The database was created with funding from NSF EIA-0196217.",
                "The story's pictures and every scene still: drawn in code for Red Boots.");
            Section(col, "Tools",
                "Made with Unity. Unity\u00AE is a trademark of Unity Technologies.",
                "Blender (sprite rendering). Python, NumPy, SciPy and FFmpeg (sound synthesis). These are tools; they don't ship with the game.");

            var help = UiKit.Card(UiKit.Paper, 18);
            help.Add(UiKit.Section("Something broken?"));
            help.Add(UiKit.Text("Red Boots notes errors in " + CrashLogFile.FileName + " on this computer and sends nothing anywhere. Attach that file when you report a problem.", 15));
            help.Add(UiKit.Button("Open the folder", CrashReporter.OpenFolder, UiKit.Yellow, null, 18));
            col.Add(help);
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
