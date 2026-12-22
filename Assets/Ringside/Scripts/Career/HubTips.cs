
namespace Ringside.Career
{
    /// <summary>The places in the hub that can carry a tip for a new player.</summary>
    public enum TipPlace { Career, Booking, Training }

    /// <summary>
    /// New-player tips: one sentence, shown only on the page it is about, and only for the first few matches.
    /// The hub holds them back right after a story chapter.
    /// </summary>
    public static class HubTips
    {
        public const int Matches = 3;

        /// <summary>The one tip for this page, or null when there is nothing worth saying.</summary>
        public static string For(TipPlace place, int matches, int wear, int offers, bool youngLion)
        {
            if (matches >= Matches) return null;
            bool worn = wear >= Balance.UiWearWarn;
            switch (place)
            {
                case TipPlace.Booking:
                    return offers > 0 ? "Take a booking to wrestle this week for money, popularity and stars." : null;
                case TipPlace.Training:
                    if (worn) return "Rest this week, before your worn body picks up an injury.";
                    return youngLion ? "A session raises one stat and adds wear, and the dojo puts you on the card." : "A session raises one stat, costs money and adds wear.";
                default:
                    if (worn) return "Your body is worn down, so open Training and rest before the next match.";
                    if (youngLion) return matches < 2 ? "Open Training and pick this week's session." : "Every dojo match makes you better; beat your classmate to graduate.";
                    if (matches == 0) return "Open Training or Booking and pick this week's move.";
                    if (matches == 1) return "You get one move a week: train a stat or take a booking.";
                    return "Popularity and prestige move you up a tier, as the road below shows.";
            }
        }
    }
}
