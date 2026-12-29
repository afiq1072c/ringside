using System.Collections.Generic;
using Ringside.Career;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Hall of Fame across every save (retired wrestlers, legacy, titles).</summary>
    public sealed class HallOfFameScreen : UiScreen
    {
        public override bool OnBack() { App.ShowTitle(); return true; }

        protected override void Build(VisualElement root)
        {
            UiKit.Pad(root, 28);
            var top = UiKit.Row();
            top.Add(UiKit.Headline("HALL OF FAME", 56));
            top.Add(UiKit.Grow());
            top.Add(UiKit.Button("Back", App.ShowTitle, UiKit.Paper));
            root.Add(top);
            var scroll = UiKit.Scroll();
            root.Add(scroll);
            int count = 0;
            if (App.Saves != null)
                foreach (var s in App.Saves.ListSlots())
                    foreach (var e in s.HallOfFame) { scroll.Add(EntryCard(e, s.Name)); count++; }
            if (count == 0)
            {
                var c = UiKit.Card(UiKit.Paper, 20);
                c.style.maxWidth = 800;
                c.Add(UiKit.Text("The hall is empty.", 26, null, true));
                c.Add(UiKit.Text("Wrestlers enter the Hall of Fame when they pass the torch: take the third fall's Mentor path, retire, and start a new rookie with a legacy bonus.", 17, UiKit.Muted));
                scroll.Add(c);
            }
        }

        public static VisualElement EntryCard(HallOfFameEntry e, string careerName)
        {
            var c = UiKit.Card(UiKit.Yellow, 16);
            c.style.maxWidth = 1100;
            var head = UiKit.Row();
            head.Add(UiKit.Text(e.Name, 28, null, true));
            head.Add(UiKit.Chip(UiFormat.ArchetypeName(e.Archetype), UiKit.Paper));
            head.Add(UiKit.Chip("Generation " + (e.Generation + 1), UiKit.Paper));
            head.Add(UiKit.Grow());
            if (!string.IsNullOrEmpty(careerName)) head.Add(UiKit.Text("from " + careerName + "'s career", 14, UiKit.Muted));
            c.Add(head);
            c.Add(UiKit.Text("Legacy " + e.Legacy + " · peak " + UiFormat.TierName(e.PeakTier) + " · " + e.Titles + " title" + (e.Titles == 1 ? "" : "s") +
                             " · " + UiFormat.Record(e.Wins, e.Matches - e.Wins) + " · best match " + UiKit.Stars(e.BestStars) +
                             (e.Age >= 30 ? " · retired at " + e.Age : " · retired") + " (" + UiFormat.Week(e.RetiredWeek) + ")", 16));
            if (e.Traits.Count > 0)
            {
                var tr = UiKit.Row(); tr.style.marginTop = 4;
                foreach (var t in e.Traits) tr.Add(UiKit.Chip(UiFormat.TraitName(t), UiKit.Paper));
                c.Add(tr);
            }
            foreach (var n in e.NotableHistory) c.Add(UiKit.Text("• " + UiFormat.Notable(n), 14, UiKit.Ink));
            return c;
        }
    }
}
