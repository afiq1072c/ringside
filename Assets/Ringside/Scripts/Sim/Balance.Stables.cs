namespace Ringside
{
    public static partial class Balance
    {
        // Factions (career). Chances are per week unless noted.
        public const int StableMinMatches = 12;
        public const int StableCooldownWeeks = 26;
        public const double StableInviteChance = 0.08;
        public const int StableStandingStart = 50;
        public const int StableStandingWin = 3, StableStandingLoss = 3, StableStandingFeudWin = 3, StableLoyalStanding = 10;
        public const int StableKickAt = 15;
        public const int StableKickConfidence = 8;
        public const int StableJealousyAfterWeeks = 20, StableJealousyGap = 30;
        public const double StableJealousyChance = 0.02;
        /// <summary>No group stays happy for ever: after this long, somebody may want you gone.</summary>
        public const int StableSourAfterWeeks = 45;
        public const double StableSourChance = 0.008;
        public const int StableLeadAfterWeeks = 14, StableLeadStanding = 70;
        public const double StableLeadChance = 0.15;
        public const int StableLeadPopularity = 4, StableLeadLegacy = 5;
        public const int StableLeaveRivalry = 15;
        public const double StableTagBonus = 0.15;
        public const double StableFeudMeetChance = 0.3;
        /// <summary>After-the-bell attacks, per singles match against the other faction.</summary>
        public const double StableAttackChance = 0.07;
        public const int StableAttackGapWeeks = 20, StableSaveStanding = 40, StableAttackHeat = 8, StableNoSaveConfidence = 4;
    }
}
