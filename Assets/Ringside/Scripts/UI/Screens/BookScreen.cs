using System;
using Ringside.Career;
using Ringside.Walk;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>The pages of the trophy case.</summary>
    public enum HistorySub { Matches, Timeline, Record, Rivalries, HallOfFame }

    /// <summary>
    /// One of the books and boards opened from something in a room (<see cref="WalkPage"/>): a slim header with the way
    /// back and one scrolling page. Nothing here uses a week.
    /// </summary>
    public sealed partial class BookScreen : UiScreen
    {
        const float PageWidth = 1500f;

        readonly WalkPage _which;
        int _historyPage;
        HistorySub _sub;
        VisualElement _page;

        public BookScreen(WalkPage page) { _which = page; }

        CareerManager C => App.Career;
        CareerSave S => App.Career.Save;

        /// <summary>Esc / B / Back: into the room again.</summary>
        public override bool OnBack()
        {
            if (!App.Busy) App.ShowHome();
            return true;
        }

        public override void OnShown()
        {
            if (_page != null) Motion.Stagger(_page);
        }

        protected override void Build(VisualElement root)
        {
            if (C == null) return;
            root.style.flexDirection = FlexDirection.Column;
            root.Add(Header());

            var scroll = UiKit.Scroll();
            scroll.style.marginLeft = 14; scroll.style.marginRight = 14; scroll.style.marginBottom = 14;
            root.Add(scroll);
            scroll.schedule.Execute(() => Keys(scroll)).Every(0);
            var page = _page = UiKit.Column();
            page.style.width = Length.Percent(100); page.style.maxWidth = PageWidth; page.style.alignSelf = Align.Center;
            scroll.Add(page);
            try
            {
                switch (_which)
                {
                    case WalkPage.You: YouPage(page); break;
                    case WalkPage.Moves: MovesPage(page); break;
                    case WalkPage.World: WorldPage(page); break;
                    case WalkPage.History: HistoryPage(page); break;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                page.Add(UiKit.Text("This page failed to build: " + e.Message, 18, UiKit.Red, true));
            }
        }

        /// <summary>W / S and Page Up / Down scroll: some pages have hardly a button to step to.</summary>
        void Keys(ScrollView scroll)
        {
            var kb = Keyboard.current;
            if (kb == null || App.Router.Current != this || App.Router.HasModal || !App.Router.Visible) return;
            float by = 0f;
            if (kb.wKey.isPressed) by -= 1100f * Time.unscaledDeltaTime;
            if (kb.sKey.isPressed) by += 1100f * Time.unscaledDeltaTime;
            if (kb.pageUpKey.wasPressedThisFrame) by -= scroll.contentViewport.layout.height * 0.85f;
            if (kb.pageDownKey.wasPressedThisFrame) by += scroll.contentViewport.layout.height * 0.85f;
            if (by != 0f) scroll.scrollOffset += new Vector2(0f, by);
        }

        VisualElement Header()
        {
            var bar = UiKit.Row();
            bar.style.flexWrap = Wrap.NoWrap;
            bar.style.flexShrink = 0;
            bar.style.backgroundColor = UiKit.Ink;
            bar.style.paddingLeft = 18; bar.style.paddingRight = 12; bar.style.paddingTop = 8; bar.style.paddingBottom = 4;
            bar.style.borderBottomWidth = 5; bar.style.borderBottomColor = UiKit.Yellow;
            bar.style.marginBottom = Balance.UiSpaceM;

            var title = UiKit.Column();
            title.style.flexGrow = 1; title.style.flexShrink = 1; title.style.minWidth = 0;
            title.style.marginRight = Balance.UiSpaceM;
            title.Add(UiKit.Title(Heading(), 30, UiKit.Yellow));
            title.Add(UiKit.Text(SubLine(), 15, UiKit.PaperDim));
            bar.Add(title);

            bar.Add(UiKit.Chip(UiFormat.Week(C.Week), UiKit.Paper));
            bar.Add(UiKit.Chip(UiFormat.Money(C.Player.Money), UiKit.Green));
            bar.Add(UiKit.Button("Back", () => OnBack(), UiKit.Paper, null, 18));
            return bar;
        }

        string Heading()
        {
            switch (_which)
            {
                case WalkPage.You: return "YOUR LOCKER";
                case WalkPage.Moves: return "THE COACH'S NOTEBOOK";
                case WalkPage.World: return "THE WORLD";
                default:
                    switch (_sub)
                    {
                        case HistorySub.Record: return "CAREER RECORD";
                        case HistorySub.Rivalries: return "RIVALRIES";
                        case HistorySub.HallOfFame: return "HALL OF FAME";
                        default: return "CAREER HISTORY";
                    }
            }
        }

        string SubLine()
        {
            switch (_which)
            {
                case WalkPage.You: return "Your wrestler: the story, the road to the next tier, health and stats.";
                case WalkPage.Moves: return "How you wrestle. Free to change, and it takes no week.";
                case WalkPage.World: return "Four tiers, one ladder. You're on Tier " + C.Player.Tier + ".";
                default:
                    switch (_sub)
                    {
                        case HistorySub.Record: return "Your whole career on one page. Every match, feud and retired wrestler has its own page for the detail.";
                        case HistorySub.Rivalries: return "Every meeting adds heat. At 100, a one-time Grudge Match unlocks.";
                        case HistorySub.HallOfFame: return "Retired wrestlers from this career. They come back as trainers, and sometimes as opponents.";
                        default: return "Your matches and everything that happened, newest first. Any match can be replayed as highlights.";
                    }
            }
        }

        /// <summary>Cards side by side, sharing the width.</summary>
        static VisualElement Columns(params VisualElement[] parts)
        {
            var row = UiKit.Row();
            row.style.flexWrap = Wrap.NoWrap; row.style.alignItems = Align.FlexStart;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                p.style.flexGrow = 1; p.style.flexShrink = 1; p.style.flexBasis = 0; p.style.minWidth = 0;
                if (i > 0) p.style.marginLeft = 10;
                row.Add(p);
            }
            return row;
        }
    }
}
