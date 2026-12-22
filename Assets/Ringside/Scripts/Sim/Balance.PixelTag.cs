// Balance.PixelTag.cs: pixel presentation of tag matches. Where the waiting partners stand, the
// hand-slap tag, the hot tag, partner reactions on the apron, and the double-team assist.
// Screen px of the 480x270 home frame (left side; the right team mirrors around x = 240); frames
// at 60 fps, scaled by match speed.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Waiting partner: on the side apron by the front corner, outside the side ropes, hand on the top rope.</summary>
        public const int PixelPartnerX = 103, PixelPartnerY = 181;
        /// <summary>Where the legal man stands inside the ropes to make the tag (hand to hand across the rope).</summary>
        public const int PixelTagSpotX = 122, PixelTagSpotY = 176;
        /// <summary>Draw order of a waiting partner: in front of the in-ring wrestlers, behind the side ropes.</summary>
        public const int PixelPartnerOrder = 300;
        /// <summary>The legal man walks to his corner at this speed (px/frame; a hot tag crawl is slower).</summary>
        public const float PixelTagWalkPxPerFrame = 1.6f, PixelTagCrawlPxPerFrame = 0.9f;
        /// <summary>Partner climbs in over the top rope / old man steps out to the apron (frames; hot tag springs in faster).</summary>
        public const int PixelTagClimbInFrames = 16, PixelHotTagClimbInFrames = 9, PixelTagStepOutFrames = 16;
        /// <summary>The fresh man runs to the action at this speed (px/frame) after a hot tag.</summary>
        public const float PixelHotTagRunPxPerFrame = 3.2f;
        /// <summary>Partner reacts: reaches for the tag when his man is in trouble (momentum below this or selling).</summary>
        public const double PixelPartnerReachMomentum = 38.0;
        /// <summary>Reach / clap animation step (frames per drawn frame) and how long a clap lasts after a big hit.</summary>
        public const int PixelPartnerReachStepFrames = 14, PixelPartnerClapStepFrames = 6, PixelPartnerClapFrames = 48;
        /// <summary>Double-team: the partner hops in this far (px) behind the victim, then back out.</summary>
        public const int PixelDoubleTeamOffsetPx = 20;

        // near-tag: how far short of the corner the man in peril is caught, and how he is dragged back
        public const float PixelNearTagShortPx = 14f, PixelNearTagDragPx = 70f, NearTagReachSeconds = 0.7f;
        public const int PixelNearTagDragFrames = 26, PixelNearTagKnockedPx = 10;
        // hardcore: a fetched chair, carried (screen px from the feet)
        public const float PixelCarriedChairDx = 9f, PixelCarriedChairDy = 8f;
    }
}
