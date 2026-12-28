using System;
using Ringside.Career;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Settings: difficulty, simple mode, default match speed, master / crowd volume.</summary>
    public sealed class SettingsScreen : UiScreen
    {
        readonly Action _back;
        public SettingsScreen(Action back) { _back = back; }

        public override bool OnBack() { App.SaveSettings(); _back?.Invoke(); return true; }

        protected override void Build(VisualElement root)
        {
            UiKit.Pad(root, 28);
            var s = App.Settings;
            var career = App.Career;

            var top = UiKit.Row();
            top.Add(UiKit.Headline("SETTINGS", 56));
            top.Add(UiKit.Grow());
            var done = UiKit.Button("Done", () => { App.SaveSettings(); _back?.Invoke(); }, UiKit.Yellow, null, 22);
            done.tooltip = "Esc";
            top.Add(done);
            root.Add(top);

            var scroll = UiKit.Scroll();
            root.Add(scroll);
            var col = UiKit.Column();
            col.style.maxWidth = 900;
            scroll.Add(col);

            // Difficulty
            var dc = UiKit.Card(UiKit.Paper, 18);
            col.Add(dc);
            dc.Add(UiKit.Section(career != null ? "Difficulty (this career)" : "Difficulty (new careers)"));
            var cur = career != null ? career.Save.Difficulty : s.DefaultDifficulty;
            var dRow = UiKit.Row();
            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
            {
                var dd = d;
                dRow.Add(UiKit.Button(d.ToString(), () =>
                {
                    if (career != null) { career.Save.Difficulty = dd; career.Options.Difficulty = dd; App.Autosave(); }
                    s.DefaultDifficulty = dd;
                    App.SaveSettings();
                    Refresh();
                }, d == cur ? UiKit.Blue : UiKit.PaperDim, d == cur ? UiKit.Paper : UiKit.Ink));
            }
            dc.Add(dRow);
            dc.Add(UiKit.Text(UiFormat.DifficultyBlurb(cur), 15, UiKit.Muted));
            if (career != null) dc.Add(UiKit.Text("Changing it mid-career affects fall frequency and comeback bonuses from now on.", 13, UiKit.Muted));

            // Simple mode
            var sc = UiKit.Card(UiKit.Paper, 18);
            col.Add(sc);
            bool simple = career != null ? career.Save.SimpleMode : s.DefaultSimpleMode;
            sc.Add(UiKit.Section("Simple mode"));
            sc.Add(UiKit.Button("Simple mode: " + (simple ? "ON" : "OFF"), () =>
            {
                if (career != null) { career.Save.SimpleMode = !simple; career.Options.SimpleMode = !simple; App.Autosave(); }
                s.DefaultSimpleMode = !simple;
                App.SaveSettings();
                Refresh();
            }, simple ? UiKit.Green : UiKit.PaperDim));
            sc.Add(UiKit.Text("Auto-resolves every week. Matches show only the result, the stars and a highlights button. Falls still wait for your choice.", 15, UiKit.Muted));

            // Cutscenes
            var cc = UiKit.Card(UiKit.Paper, 18);
            col.Add(cc);
            cc.Add(UiKit.Section("Career cutscenes"));
            cc.Add(UiKit.Button("Repeat scenes: " + (s.RepeatCutscenes ? "ON" : "OFF"), () =>
            {
                s.RepeatCutscenes = !s.RepeatCutscenes;
                App.SaveSettings();
                Refresh();
            }, s.RepeatCutscenes ? UiKit.Green : UiKit.PaperDim));
            cc.Add(UiKit.Text("Off: each cutscene plays only the first time in a career. Click, Space or Enter skips any scene.", 15, UiKit.Muted));

            // Match speed
            var mc = UiKit.Card(UiKit.Paper, 18);
            col.Add(mc);
            mc.Add(UiKit.Section("Default match speed"));
            var mRow = UiKit.Row();
            foreach (var sp in MatchSpeeds.Options)
            {
                float v = sp;
                string label = MatchSpeeds.Label(v);
                bool on = Mathf.Approximately(MatchSpeeds.Normalize(s.MatchSpeed), v);
                mRow.Add(UiKit.Button(label, () => { s.MatchSpeed = v; App.SaveSettings(); Refresh(); }, on ? UiKit.Blue : UiKit.PaperDim, on ? UiKit.Paper : UiKit.Ink));
            }
            mc.Add(mRow);
            mc.Add(UiKit.Text("Every match starts at this speed. During a match, the bar at the top switches 1x / 2x / 3x (keys 1, 2, 3) or skips to the result (S).", 14, UiKit.Muted));

            // Volume
            var vc = UiKit.Card(UiKit.Paper, 18);
            col.Add(vc);
            vc.Add(UiKit.Section("Audio"));
            vc.Add(VolumeRow("Master", s.MasterVolume, v => { s.MasterVolume = v; App.SaveSettings(); Refresh(); }));
            vc.Add(VolumeRow("Sound effects", s.SfxVolume, v => { s.SfxVolume = v; App.SaveSettings(); Refresh(); }));
            vc.Add(VolumeRow("Crowd", s.CrowdVolume, v => { s.CrowdVolume = v; App.SaveSettings(); Refresh(); }));
            vc.Add(VolumeRow("Music", s.MusicVolume, v => { s.MusicVolume = v; App.SaveSettings(); Refresh(); }));
            vc.Add(UiKit.Text("Crowd volume applies from the next match.", 13, UiKit.Muted));

            // Display
            var dpc = UiKit.Card(UiKit.Paper, 18);
            col.Add(dpc);
            dpc.Add(UiKit.Section("Display"));
            bool full = Screen.fullScreenMode != FullScreenMode.Windowed;
            var dRow2 = UiKit.Row();
            dRow2.Add(UiKit.Button("Windowed", () => { s.WindowMode = 0; App.SaveSettings(); App.ApplyWindowMode(); Refresh(); }, !full ? UiKit.Blue : UiKit.PaperDim, !full ? UiKit.Paper : UiKit.Ink));
            dRow2.Add(UiKit.Button("Fullscreen", () => { s.WindowMode = 1; App.SaveSettings(); App.ApplyWindowMode(); Refresh(); }, full ? UiKit.Blue : UiKit.PaperDim, full ? UiKit.Paper : UiKit.Ink));
            dpc.Add(dRow2);
            dpc.Add(UiKit.Text("F11 switches any time. Fullscreen uses a borderless window at your desktop resolution.", 14, UiKit.Muted));

            // Motion & sound
            var ac = UiKit.Card(UiKit.Paper, 18);
            col.Add(ac);
            ac.Add(UiKit.Section("Motion and interface sound"));
            var aRow = UiKit.Row();
            aRow.Add(UiKit.Button("Reduce motion: " + (s.ReduceMotion ? "ON" : "OFF"), () =>
            {
                s.ReduceMotion = !s.ReduceMotion;
                App.SaveSettings();
                Refresh();
            }, s.ReduceMotion ? UiKit.Green : UiKit.PaperDim));
            aRow.Add(UiKit.Button("Menu sounds: " + (s.UiSounds ? "ON" : "OFF"), () =>
            {
                s.UiSounds = !s.UiSounds;
                App.SaveSettings();
                Refresh();
            }, s.UiSounds ? UiKit.Green : UiKit.PaperDim));
            aRow.Add(UiKit.Button("Play intro: " + (s.PlayIntro ? "ON" : "OFF"), () =>
            {
                s.PlayIntro = !s.PlayIntro;
                App.SaveSettings();
                Refresh();
            }, s.PlayIntro ? UiKit.Green : UiKit.PaperDim));
            aRow.Add(UiKit.Button("Blood in hardcore: " + (s.Blood ? "ON" : "OFF"), () =>
            {
                s.Blood = !s.Blood;
                App.SaveSettings();
                Refresh();
            }, s.Blood ? UiKit.Green : UiKit.PaperDim));
            ac.Add(aRow);
            ac.Add(UiKit.Text("Reduce motion makes screen transitions, pop-ups, confetti, shakes and counting numbers instant, and turns the cinematic pans and particles off. Matches are not affected. Play intro shows the short opening when the game starts.", 14, UiKit.Muted));

            // Controls
            var kc = UiKit.Card(UiKit.Paper, 18);
            col.Add(kc);
            kc.Add(UiKit.Section("Controls"));
            foreach (var line in new[]
            {
                "Mouse: click everything. Hover a button or chip for a tip.",
                "Esc: back / close a card. In a room it opens the menu (save, settings, save slots, quit).",
                "In a room: A / D or the arrows walk, Shift runs. E or Space uses what you stand by, or click it. 1, 2 and 3 change room, Q is a quick week.",
                "Tab or arrows: move between buttons.    Enter: press the highlighted one.",
                "In a match: Esc or P pauses.  1 / 2 / 3 speed.  S skip to the result.",
                "Entrances: Space, Enter or a click skips the walk-in.",
                "F11: fullscreen / windowed.",
                "Controller: d-pad or left stick moves, A selects, B goes back, right stick scrolls.",
                "Controller in a room: stick or d-pad walks, a trigger runs, A uses, LB / RB change room, X is a quick week, Start menu.",
                "Controller in a match: Start pause, LB / RB speed, Y skip to the result, A skip entrance.",
            }) kc.Add(UiKit.Text(line, 15));

            col.Add(UiKit.Button("Credits and licences", () => App.ShowCredits(() => App.ShowSettings(_back)), UiKit.Paper));

            // Paths
            if (App.Saves != null)
            {
                var pc = UiKit.Card(UiKit.PaperDim, 14);
                pc.Add(UiKit.Section("Save folder"));
                pc.Add(UiKit.Button("Open the folder", CrashReporter.OpenFolder, UiKit.Yellow, null, 18));
                col.Add(pc);
            }
        }

        static VisualElement VolumeRow(string label, float value, Action<float> set)
        {
            var r = UiKit.Row();
            r.style.flexWrap = Wrap.NoWrap;
            var l = UiKit.Text(label, 18, null, true); l.style.width = 180;
            r.Add(l);
            r.Add(UiKit.Button("-", () => set(Mathf.Clamp01(Mathf.Round((value - Balance.UiVolumeStep) * 10f) / 10f)), UiKit.PaperDim, null, 22));
            var track = UiKit.Track(value, UiKit.Green, 300, 22);
            track.style.marginRight = 8; track.style.marginBottom = 8;
            r.Add(track);
            r.Add(UiKit.Button("+", () => set(Mathf.Clamp01(Mathf.Round((value + Balance.UiVolumeStep) * 10f) / 10f)), UiKit.PaperDim, null, 22));
            r.Add(UiKit.Text(Mathf.RoundToInt(value * 100) + "%", 16));
            return r;
        }
    }
}
