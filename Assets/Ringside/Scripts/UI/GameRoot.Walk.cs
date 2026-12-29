using System;
using Ringside.Career;
using Ringside.Data;
using Ringside.Presentation;
using Ringside.Walk;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>
    /// Where the player lives: the walkable rooms. A week starts and ends there, the books and boards open from them
    /// full screen, and a match is walked to.
    /// </summary>
    public sealed partial class GameRoot
    {
        WalkPlace _walkPlace = WalkPlace.LockerRoom;
        int? _walkX = HomeX;
        /// <summary>Between the player's own locker and the bench, with nothing in reach: a key still held down must not open the door to the gym.</summary>
        const int HomeX = 270;

        void ForgetWalk()
        {
            _walkPlace = WalkPlace.LockerRoom;
            _walkX = HomeX;
        }

        /// <summary>The only way home: the room the player was last in, where they stood.</summary>
        public void ShowHome()
        {
            if (Career == null) { ShowTitle(); return; }
            RememberWalk();
            Router.SetVisible(true);
            Music.HubTier = Career.Player.Tier;
            Music.PlayHub();
            Router.Show(new WalkScreen(_walkPlace, _walkX));
        }

        /// <summary>One of the books: leaves the room, and Back returns to the same spot.</summary>
        public void ShowPage(WalkPage page)
        {
            if (Career == null || Busy) return;
            RememberWalk();
            Router.SetVisible(true);
            Router.Show(new BookScreen(page));
        }

        /// <summary>Before leaving a room for another screen: come back to the same spot.</summary>
        void RememberWalk()
        {
            if (!(Router.Current is WalkScreen w)) return;
            _walkPlace = w.IsShowNight ? WalkPlace.LockerRoom : w.Place;
            _walkX = w.IsShowNight ? HomeX : w.X;
        }

        /// <summary>A new wrestler's first day: in the gym, face to face with the one who has just retired.</summary>
        void StartOver()
        {
            _walkPlace = WalkPlace.Gym;
            _walkX = WalkTalks.VeteranX;
            Router.SetVisible(true);
            Router.Show(new WalkScreen(_walkPlace, _walkX));
        }

        /// <summary>The week is over and all its cards are closed: pick up walking where it stopped.</summary>
        void WalkOn()
        {
            if (Router.Current is WalkScreen w && !w.IsShowNight) { Router.SetVisible(true); w.AfterWeek(); }
            else ShowHome();
        }

        /// <summary>Show night: down the corridor and through the curtain, and the match starts on the other side.
        /// False when the corridor could not be put up.</summary>
        bool WalkToTheRing(PendingMatch pm, WrestlerLook[] looks, WeekKind kind)
        {
            RememberWalk();
            Toasts?.Clear();
            Router.SetVisible(true);
            bool gone = false;
            var night = Router.Show(WalkScreen.ShowNight(pm, () =>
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
            return night.Root?.panel != null; // a screen that failed to build is never attached
        }
    }
}
