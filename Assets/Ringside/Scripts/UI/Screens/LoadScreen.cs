using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Save/Load: every slot (versioned JSON) with its 3 rolling backups visible and restorable.</summary>
    public sealed class LoadScreen : UiScreen
    {
        public override bool OnBack() { if (App.Career != null) App.ShowHub(HubTab.Saves); else App.ShowTitle(); return true; }

        protected override void Build(VisualElement root)
        {
            UiKit.Pad(root, 28);
            var top = UiKit.Row();
            top.Add(UiKit.Headline("LOAD CAREER", 56));
            top.Add(UiKit.Grow());
            top.Add(UiKit.Button("Back", App.Career != null ? (Action)(() => App.ShowHub(HubTab.Saves)) : App.ShowTitle, UiKit.Paper));
            root.Add(top);

            if (App.Saves == null) { root.Add(UiKit.Text("The save folder couldn't be opened.", 20, UiKit.Red, true)); return; }
            root.Add(UiKit.Text("Saves live in " + App.Saves.Directory, 14, UiKit.PaperDim));
            var scroll = UiKit.Scroll();
            root.Add(scroll);
            var slots = App.Saves.ListSlots();
            if (slots.Count == 0) scroll.Add(UiKit.Text("No careers yet. Start one from the title screen.", 22, UiKit.Paper, true));
            foreach (var s in slots) scroll.Add(SlotCard(App, s, Refresh, true));
        }

        /// <summary>One save slot: facts, Load, its backups with Restore, Delete.</summary>
        public static VisualElement SlotCard(GameRoot app, SaveSummary s, Action refresh, bool allowLoad)
        {
            bool current = app.Career != null && app.Slot == s.Slot;
            var card = UiKit.Card(current ? UiKit.Yellow : UiKit.Paper, 16);
            card.style.maxWidth = 1100;
            var head = UiKit.Row();
            head.Add(UiKit.Text(s.Ok ? s.Name : s.Slot, 26, null, true));
            if (current) head.Add(UiKit.Chip("PLAYING", UiKit.Red, UiKit.Paper));
            head.Add(UiKit.Grow());
            head.Add(UiKit.Text(UiFormat.Ago(s.LastWrite), 14, UiKit.Muted));
            card.Add(head);
            if (s.Ok)
            {
                card.Add(UiKit.Text(UiFormat.Week(s.Week) + " · " + UiFormat.TierLabel(s.Tier) + " · " + UiFormat.Record(s.Wins, s.Matches - s.Wins) +
                                    " · " + s.Difficulty + (s.Generation > 0 ? " · Generation " + (s.Generation + 1) : "") + " · save v" + s.Version, 16, UiKit.Muted));
            }
            else card.Add(UiKit.Text(s.Error, 16, UiKit.Red, true));

            var row = UiKit.Row(); row.style.marginTop = 8;
            if (allowLoad && s.Ok && !current) row.Add(UiKit.Button("Load", () => app.LoadSlot(s.Slot), UiKit.Red, UiKit.Paper));
            if (allowLoad && !s.Ok) row.Add(UiKit.Button("Try backups", () => app.LoadSlot(s.Slot), UiKit.Orange));
            if (!current)
                row.Add(UiKit.Button("Delete", () => app.Router.Confirm("Delete " + (s.Ok ? s.Name : s.Slot) + "?",
                    "This removes the save and all its backups. There's no undo.", "Delete it", () => { app.Saves.Delete(s.Slot); refresh?.Invoke(); }), UiKit.PaperDim));
            card.Add(row);

            var backups = app.Saves.Backups(s.Slot);
            card.Add(UiKit.Section("Rolling backups (" + backups.Count + "/" + Ringside.Career.SaveStore.MaxBackups + ", taken before each week)"));
            if (backups.Count == 0) card.Add(UiKit.Text("None yet: a backup is taken before every week.", 14, UiKit.Muted));
            foreach (var (n, b) in backups)
            {
                var br = UiKit.Row();
                br.style.flexWrap = Wrap.NoWrap;
                var label = UiKit.Text("Backup " + n + (n == 1 ? " (newest)" : n == Ringside.Career.SaveStore.MaxBackups ? " (oldest)" : ""), 15, null, true);
                label.style.width = 170;
                br.Add(label);
                var info = UiKit.Text(b.Ok ? UiFormat.Week(b.Week) + " · " + UiFormat.TierName(b.Tier) + " · " + UiFormat.Ago(b.LastWrite) : b.Error, 15, b.Ok ? UiKit.Ink : UiKit.Red);
                info.style.flexGrow = 1;
                br.Add(info);
                if (b.Ok)
                {
                    int nn = n;
                    br.Add(UiKit.Button("Restore", () => app.Router.Confirm("Restore backup " + nn + "?",
                        "The career goes back to " + UiFormat.Week(b.Week) + ". The current save file is replaced by this backup.", "Restore",
                        () => RestoreBackup(app, s.Slot, nn)), UiKit.Blue, UiKit.Paper, 15));
                }
                card.Add(br);
            }
            return card;
        }

        static void RestoreBackup(GameRoot app, string slot, int n)
        {
            if (app.Busy) return;
            var save = app.Saves.RestoreBackup(slot, n, out var err);
            if (save == null) { app.Router.Message("Restore failed", err); return; }
            app.Toasts.Show("Backup restored", UiFormat.Week(save.Week), Balance.UiShortToastSeconds);
            app.LoadCareer(save, slot);
        }
    }
}
