// Balance.Booker.cs: the office's big ideas in quiet stretches (Career/CareerManager.Booker.cs) and how often small
// events may repeat (Career/CareerManager.Variety.cs).
namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Weeks without anything big before the office books something.</summary>
        public const int BookerQuietWeeks = 6;
        public const int ContenderSeriesWins = 2;
        /// <summary>Rivalry heat at which "a score to settle" can be booked.</summary>
        public const int ScoreSettleHeat = 30;
        public const string LabelSeries = "Contender series";
        public const string LabelScore = "A score to settle";

        public const int HandshakeCooldownWeeks = 40;
        public const int HandshakeLifetime = 4;
        public const int FlavorCooldownWeeks = 40;
        public const int FlavorLifetime = 3;
        public const int SponsorCooldownWeeks = 30;
        public const int SponsorLifetime = 5;
        public const int MediaCooldownWeeks = 30;
        public const int MediaLifetime = 6;

        /// <summary>A champion keeps the belt at least this long (or this many defences) before a bigger company calls.</summary>
        public const int ReignBeforeCallsWeeks = 16;
        public const int ReignBeforeCallsDefenses = 3;
        public const int ReignBeforeCallsMaxedWeeks = 6, MaxedPopularity = 95;
        public const double MaxedPrestigePerWeek = 1;
    }
}
