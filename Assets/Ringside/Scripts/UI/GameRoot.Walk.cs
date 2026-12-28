using System;
using Ringside.Career;
using Ringside.Data;
using Ringside.Presentation;
using Ringside.Walk;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>
    /// The walkable test: with it on, a week starts and ends in the gym or the locker room instead of the hub, and a
    /// match is walked to instead of announced on the Tale of the Tape. The hub stays one button away.
    /// </summary>
    public sealed partial class GameRoot
    {
        /// <summary>On from "Walk (test)" on the hub until the player asks for the menus back.</summary>
        public bool WalkMode { get; private set; }

        WalkPlace _walkPlace = WalkPlace.LockerRoom;
        int? _walkX;

        public void StartWalking()
        {
            if (Career == null || Busy) return;
            WalkMode = true;
            _walkPlace = WalkPlace.LockerRoom;
            _walkX = null;
            ShowWalk();
        }

        void ShowWalk()
        {
            Router.SetVisible(true);
            Music.HubTier = Career.Player.Tier;
            Music.PlayHub();
            Router.Show(new WalkScreen(_walkPlace, _walkX));
        }

        /// <summary>Where the player lives between weeks: the hub, or the room they were last in.</summary>
        public void ShowHome()
        {
            if (WalkMode && Career != null) ShowWalk();
            else ShowHub(Hub != null ? Hub.Tab : HubTab.Career);
        }

        /// <summary>One of the books: leaves the room, and Back returns to the same spot.</summary>
        public void ShowPage(WalkPage page)
        {
            if (Career == null || Busy) return;
            RememberWalk();
        }

        /// <summary>Before leaving a room for another screen: come back to the same spot.</summary>
        void RememberWalk()
        {
            if (!(Router.Current is WalkScreen w)) return;
            _walkPlace = w.IsShowNight ? WalkPlace.LockerRoom : w.Place;
            _walkX = w.IsShowNight ? (int?)null : w.X;
        }

        /// <summary>The week is over and all its cards are closed: pick up walking where it stopped.</summary>
        void WalkOn()
        {
            if (Router.Current is WalkScreen w && !w.IsShowNight) { Router.SetVisible(true); w.AfterWeek(); }
            else ShowWalk();
        }

        /// <summary>Show night: down the corridor and through the curtain, and the match starts on the other side.</summary>
        void WalkToTheRing(PendingMatch pm, WrestlerLook[] looks, WeekKind kind)
        {
            RememberWalk();
            Toasts?.Clear();
            Router.SetVisible(true);
            bool gone = false;
            Router.Show(WalkScreen.ShowNight(pm, () =>
            {
                if (gone) return;
                gone = true;
                Curtain.Dip(transform);
                Router.SetVisible(false);
                BeforeBell(pm, looks, kind);
            }, () =>
            {
                if (!gone) ShowTape(pm, looks, kind); // the poster on the wall rings the bell itself
            }));
        }
    }
}
