using System.Collections.Generic;
using Ringside.Career;
using Ringside.Data;
using Ringside.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>The news on TV: companies, champions, the rival, headlines.</summary>
    public sealed partial class BookScreen
    {
        void WorldPage(VisualElement page)
        {
            var w = S.World;
            if (w.Marquee != null && w.Marquee.Kind != MarqueeKind.None && !string.IsNullOrEmpty(w.Marquee.Headline))
            {
                var mq = UiKit.Card(UiKit.Red, 14);
                mq.Add(UiKit.Text("THIS WEEK'S BIG STORY", 14, UiKit.Yellow, true));
                mq.Add(UiKit.Text(w.Marquee.Headline, 20, UiKit.Paper, true));
                if (w.Marquee.CrossesIntoCareer) mq.Add(UiKit.Text("This one opens a door for you. Ask at the promoter's office.", 15, UiKit.Yellow, true));
                page.Add(mq);
            }

            for (int tier = Balance.MaxTier; tier >= 0; tier--)
            {
                bool here = tier == C.Player.Tier;
                var tc = UiKit.Card(here ? UiKit.Yellow : UiKit.Paper, 14);
                var th = UiKit.Row();
                th.Add(UiKit.Chip("TIER " + tier, UiFormat.TierColor(tier)));
                th.Add(UiKit.Text(UiFormat.TierName(tier), 24, null, true));
                if (here) th.Add(UiKit.Chip("YOU ARE HERE", UiKit.Red, UiKit.Paper));
                if (tier == S.Rival.Tier && !C.RivalWentHome) th.Add(UiKit.Chip("RIVAL: " + S.Rival.Name, UiKit.Purple, UiKit.Paper));
                tc.Add(th);
                foreach (var pd in PresetWrestlers.PromotionsAt(tier)) tc.Add(PromotionBlock(pd, w));
                page.Add(tc);
            }

            // Rival + antagonist
            var rv = S.Rival;
            var rc = UiKit.Card(UiKit.Paper, 14);
            rc.Add(UiKit.Section("The rival", UiKit.Purple));
            rc.Add(Face(rv.Name));
            rc.Add(UiKit.Text(rv.Name + " · " + UiFormat.TierLabel(rv.Tier) + " · " + rv.Titles + " title" + (rv.Titles == 1 ? "" : "s") +
                              (string.IsNullOrEmpty(rv.CurrentTitleId) ? "" : " · holds the " + TitleName(rv.CurrentTitleId)), 18, null, true));
            rc.Add(UiKit.Bar("Next tier", UiFormat.RivalFraction(rv), UiKit.Purple, 300, Mathf.RoundToInt(UiFormat.RivalFraction(rv) * 100) + "%"));
            if (rv.TierHistory.Count > 0)
            {
                var path = new List<string>();
                foreach (var t in rv.TierHistory) path.Add("T" + t);
                rc.Add(UiKit.Text("Path: " + string.Join(" → ", path), 14, UiKit.Muted));
            }
            rc.Add(UiKit.Section("The antagonist", UiKit.Red));
            var antagonists = new List<string>();
            foreach (var pd in PresetWrestlers.Promotions) if (pd.IsAntagonist) antagonists.Add(pd.Name + " (Tier " + pd.Tier + ")");
            rc.Add(UiKit.Text(rv.ManagerName + ", " + rv.Name + "'s manager, has it in for you" + (antagonists.Count > 0 ? ", and so does " + string.Join(", ", antagonists) : "") + ".", 16));
            if (C.RivalWentHome)
            {
                rc.Clear();
                rc.Add(UiKit.Section("The rival", UiKit.Purple));
                rc.Add(Face(rv.Name));
                rc.Add(UiKit.Text(rv.Name + " went home to Greenwich. Nobody has seen " + rv.ManagerName + " at ringside since.", 18, null, true));
            }
            page.Add(rc);

            // News feed
            var nc = UiKit.Card(UiKit.Paper, 14);
            nc.Add(UiKit.Section("News"));
            int shown = 0;
            for (int i = w.News.Count - 1; i >= 0 && shown < Balance.UiNewsFeedCount; i--, shown++)
            {
                var n = w.News[i];
                var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap; r.style.alignItems = Align.FlexStart;
                var wk = UiKit.Text(UiFormat.Week(n.Week), 13, UiKit.Muted, true); wk.style.width = 80; wk.style.flexShrink = 0;
                r.Add(wk);
                var tch = UiKit.Chip("T" + n.Tier, UiFormat.TierColor(n.Tier)); tch.style.flexShrink = 0;
                r.Add(tch);
                var tx = UiKit.Text(n.Headline, 15); tx.style.flexShrink = 1;
                r.Add(tx);
                nc.Add(r);
            }
            if (shown == 0) nc.Add(UiKit.Text("No news yet.", 15, UiKit.Muted));
            page.Add(nc);
        }

        VisualElement PromotionBlock(PromotionDef pd, WorldState w)
        {
            var b = UiKit.Column();
            b.style.marginTop = 8; b.style.paddingLeft = 10;
            b.style.borderLeftWidth = 5; b.style.borderLeftColor = pd.Id == S.HomePromotionId ? UiKit.Red : UiKit.Ink;
            var hr = UiKit.Row();
            hr.Add(UiKit.Text(pd.Name, 20, null, true));
            if (pd.Id == S.HomePromotionId) hr.Add(UiKit.Chip("YOUR HOME", UiKit.Red, UiKit.Paper));
            if (pd.IsAntagonist) hr.Add(UiKit.Chip("ANTAGONIST", UiKit.Ink, UiKit.Paper));
            var ps = w.Promotion(pd.Id);
            if (ps != null && pd.Tier == 2) hr.Add(UiKit.Chip("TV rating " + ps.Rating, UiKit.Teal));
            b.Add(hr);
            b.Add(UiKit.Text(C.VibeOf(pd), 14, UiKit.Muted));
            foreach (var td in pd.Titles)
            {
                var t = w.Title(td.Id);
                if (t == null) continue;
                string holder = t.ChampionIsPlayer ? "YOU (" + C.Player.Name + ")" : t.Vacant ? "Vacant" : t.ChampionName;
                var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap;
                var name = UiKit.Text(t.Name, 15, null, true); name.style.width = 250; name.style.flexShrink = 1; name.style.minWidth = 0;
                r.Add(name);
                var h = UiKit.Text(holder, 15, t.ChampionIsPlayer ? UiKit.Red : UiKit.Ink, t.ChampionIsPlayer); h.style.width = 200; h.style.flexShrink = 1; h.style.minWidth = 0;
                r.Add(h);
                r.Add(UiKit.Track(t.Prestige / 100f, UiKit.Yellow, 120, 12));
                r.Add(UiKit.Text(" prestige " + t.Prestige, 13, UiKit.Muted));
                b.Add(r);
            }
            if (pd.Calendar != null && pd.Calendar.Length > 0)
            {
                var cal = UiKit.Row();
                foreach (var e in pd.Calendar)
                {
                    int n = Calendar.WeeksUntil(e, C.Week);
                    cal.Add(UiKit.Chip(e.Name + (n == 0 ? ": THIS WEEK" : ": in " + n + " wk"), n == 0 ? UiKit.Red : UiKit.PaperDim, n == 0 ? UiKit.Paper : (Color?)null));
                }
                b.Add(cal);
            }
            return b;
        }
    }
}
