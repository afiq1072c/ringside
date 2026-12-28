// Balance.PixelMoves.cs: pixel presentation of facing (up/down/side), the rope layer (flex, part, rebound), ring
// exits/entries, the Irish whip, the turnbuckle, and the presentation-level move variants. Screen px of the 480x270
// home frame (y down); frames at 60 fps, scaled by match speed.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // FACING IN DEPTH (front / back views)
        // =====================================================================
        /// <summary>Moving (or looking) with |dy| > |dx| x this turns the body toward / away from the camera; |dx| > |dy| x this turns it back to profile.</summary>
        public const float PixelDepthFaceRatio = 1.2f;
        /// <summary>A target this many px or more away in depth (and mostly vertical) is faced with a front / back view.</summary>
        public const int PixelDepthFaceMinPx = 16;
        /// <summary>Frames per run-cycle frame (4-frame cycle).</summary>
        public const int PixelRunStepFrames = 4;

        // =====================================================================
        // RING EXITS AND ENTRIES (frames at 1x)
        // =====================================================================
        /// <summary>One quarter of the log roll toward the ropes (down, side, face down, side).</summary>
        public const int PixelRollStepFrames = 6;
        /// <summary>Rolling under the bottom rope (it lifts) onto the apron edge; rolling back in.</summary>
        public const int PixelRollUnderFrames = 12, PixelRollInFrames = 12;
        /// <summary>Sitting on the apron edge before dropping to the floor.</summary>
        public const int PixelApronSitFrames = 6;
        /// <summary>Up on one knee before getting to the feet.</summary>
        public const int PixelKneelFrames = 8;
        /// <summary>Stepping through the ropes (middle up, bottom down), and standing on the apron after it.</summary>
        public const int PixelRopeStepFrames = 16, PixelApronStandFrames = 6;
        /// <summary>Walking speed of scripted outside walks (px per frame at 1x).</summary>
        public const float PixelWalkPxPerFrame = 1.4f;
        /// <summary>Feet of a wrestler at the ring skirt stand this many px in front of it.</summary>
        public const int PixelSkirtGapPx = 4;
    
        // =====================================================================
        // IRISH WHIP, CORNER, TOP ROPE (screen px / frames at 1x)
        // =====================================================================
        /// <summary>Gap between attacker and defender feet when the wrist is grabbed.</summary>
        public const int PixelWhipGrabDx = 20;
        /// <summary>Frames: holding the wrist, the whip (spin and release).</summary>
        public const int PixelWhipHoldFrames = 12, PixelWhipThrowFrames = 8;
        /// <summary>Running speed (px per frame) of whips and running starts.</summary>
        public const float PixelRunPxPerFrame = 3.2f;
        /// <summary>Frames leaning into the ropes on a rebound.</summary>
        public const int PixelReboundFrames = 8;
        /// <summary>Feet stop this many px inside the side rope on a rebound.</summary>
        public const int PixelReboundInsetPx = 8;
        /// <summary>Corner: feet this many px out from the post base (toward the ring centre), and frames slumped against it.</summary>
        public const int PixelCornerStandPx = 12, PixelCornerHitFrames = 10;
        /// <summary>Working the corner (sequential wrestling): the attacker's feet gap to the man in the buckle, how close counts as "in the
        /// corner", how far he staggers out afterwards (px, frames) and how long he stays pinned there if nothing follows (frames).</summary>
        public const int PixelCornerWorkGapPx = 16, PixelCornerNearPx = 34, PixelCornerStaggerOutPx = 34, PixelCornerStaggerFrames = 18, PixelCornerHoldFrames = 150;
        /// <summary>A charge into the corner starts this far back (px) so there is a run to show.</summary>
        public const int PixelCornerChargeBackPx = 48;
        /// <summary>Superplex: lift (px) of the man sat on the top turnbuckle, frames he is lifted up there, and the gap (px) between the two on the corner.</summary>
        public const int PixelSuperplexSeatLiftPx = 22, PixelSuperplexSeatFrames = 10, PixelSuperplexGapPx = 14;
        /// <summary>Climbing the turnbuckle: frames per step (two steps), then the balance wobble frames.</summary>
        public const int PixelClimbStepFrames = 10, PixelPerchWobbleFrames = 8;
        /// <summary>Body lift (px) standing on the top turnbuckle, and after each climbing step.</summary>
        public const int PixelPerchLiftPx = 26, PixelClimbStep1LiftPx = 9, PixelClimbStep2LiftPx = 18;
        /// <summary>Peak arc (px) of a dive off the top / a springboard.</summary>
        public const int PixelTopRopeArcPx = 14;
        /// <summary>Lift (px) standing on the side ropes before a springboard.</summary>
        public const int PixelSpringboardLiftPx = 14;
        /// <summary>Where a dive's victim ends up: px from the corner post toward the ring centre (x, y).</summary>
        public const int PixelDiveTargetDx = 54, PixelDiveTargetDy = 34;
        /// <summary>Frames the victim staggers toward the dive spot and goes down.</summary>
        public const int PixelGroundedStaggerFrames = 16, PixelGroundedFallFrames = 8;
        /// <summary>Feet gap (px) between a standing attacker and a downed victim for elbow / leg drops.</summary>
        public const int PixelGroundedGapPx = 14;
        /// <summary>Dodging a dive: frames rolling away and px rolled.</summary>
        public const int PixelDodgeRollFrames = 14, PixelDodgeRollPx = 26;
        /// <summary>Corner splash: frames airborne before the hit, takeoff distance from the man, and how high it flies.</summary>
        public const int PixelSplashLeapFrames = 5, PixelSplashTakeoffPx = 30, PixelSplashLiftPx = 9;
        /// <summary>
        /// A submission on screen (afiq, 21 Dec: "submission should last longer so you feel the struggle and pain"). Seconds are in
        /// play-rate units like every wait (x1/PlayRate1x at 1x). Old: the lead plus the tap beat was about 1.35 s; now about
        /// 2.5x that: the ref checks in, the victim claws toward the ropes in a struggle loop while the attacker cranks in pulses.
        /// </summary>
        public const float SubmissionLeadSeconds = 0.35f;
        /// <summary>The held struggle before the tap, and before the rope break: in a routine match, and in a main event (title, grudge),
        /// where lead, hold and tap come to about 8 real seconds at 1x and he nearly makes the ropes once.</summary>
        public const float SubmissionHoldSeconds = 3.6f, SubmissionRopeBreakSeconds = 3.0f, SubmissionHoldMainEventSeconds = 5.8f, SubmissionRopeBreakMainEventSeconds = 3.8f;
        /// <summary>The near-escape, as parts of the hold: he starts for the ropes, his fingers are there, he is dragged back, he is back in the middle.</summary>
        public const float SubmissionReachFrom = 0.18f, SubmissionRopesAt = 0.50f, SubmissionDraggedFrom = 0.61f, SubmissionDraggedBy = 0.72f;
        /// <summary>How far (px) from his feet the hand of the man in the hold reaches, how short of the rope the near-escape stops, and how far he can crawl.</summary>
        public const float SubmissionHandPx = 25f, SubmissionShortPx = 4f, SubmissionEscapeCrawlPx = 100f;
        /// <summary>Dragged back he is hauled at least this far (px), also when the hold went on right by the ropes.</summary>
        public const float SubmissionDragPx = 56f;
        /// <summary>He only gains ground between the cranks; this part of the time he is moving.</summary>
        public const float SubmissionCrawlDuty = 0.55f;
        /// <summary>The beat after the tap (the ref calls it) and after a rope break (relief).</summary>
        public const float SubmissionTapBeatSeconds = 0.5f, SubmissionReliefSeconds = 0.9f;
        /// <summary>How far (px) the held pair crawls toward the nearest rope at the most.</summary>
        public const int SubmissionCrawlPx = 16;
        /// <summary>Fastest a man is pulled into (or across) a grapple, px per animation frame: a hold closes over a few
        /// frames instead of putting him there at once.</summary>
        public const float PixelGrapplePullPxPerFrame = 5f;
        /// <summary>The victim's pained shake is one pixel, flipping every this many animation frames.</summary>
        public const int SubmissionShakeFrames = 3;
        /// <summary>Struggle loop: the victim's frames (strain) shrink from the first to the last, the attacker's cranks grow.</summary>
        public const int SubmissionStrainFramesStart = 24, SubmissionStrainFramesEnd = 10, SubmissionCrankFramesStart = 8, SubmissionCrankFramesEnd = 16;
        public const float SubmissionCrankLungeStart = 0.03f, SubmissionCrankLungeEnd = 0.09f;
        /// <summary>A missed dive: frames crashed on the mat clutching the gut.</summary>
        public const int PixelCrashFrames = 26;

        // =====================================================================
        // MOVE VARIANTS: which sequence a sim move is shown as, weighted by archetype
        // (Powerhouse, Technician, HighFlyer, Showman). The sim move itself is one of its options.
        // =====================================================================
        /// <summary>Weight left on a picture for every time the same wrestler has shown it in this match.</summary>
        public const double ShownAgainWeight = 0.12;
        public static readonly (string Sim, string Seq, int Pw, int Te, int Hf, int Sh)[] PixelMoveVariants =
        {
            ("Punch", "Punch", 40, 40, 40, 40), ("Punch", "Chop", 14, 16, 18, 26), ("Punch", "Forearm Smash", 22, 18, 8, 14),
            ("Punch", "Headbutt", 14, 4, 2, 8), ("Punch", "Gut Kick", 6, 12, 14, 10), ("Punch", "Leg Kick", 3, 8, 6, 4), ("Punch", "Arm Kick", 2, 5, 4, 3), ("Punch", "Arm Breaker", 2, 6, 2, 3),
            ("Forearm", "Forearm", 60, 60, 60, 60), ("Forearm", "Forearm Smash", 30, 25, 20, 25), ("Forearm", "Chop", 10, 15, 20, 20), ("Forearm", "Arm Breaker", 3, 7, 3, 4),
            ("Kick", "Kick", 40, 40, 34, 40), ("Kick", "Gut Kick", 20, 22, 10, 18), ("Kick", "Leg Kick", 8, 16, 12, 10), ("Kick", "Arm Kick", 4, 10, 8, 6), ("Kick", "Enzuigiri", 2, 12, 28, 8),
            ("Kick", "Superkick", 6, 10, 18, 24), ("Kick", "Running Knee", 6, 16, 14, 6), ("Kick", "Big Boot", 12, 0, 0, 6), ("Kick", "Knee Strike", 8, 10, 4, 6),
            ("Clothesline", "Clothesline", 30, 30, 30, 30), ("Clothesline", "Lariat", 26, 6, 4, 20), ("Clothesline", "Chop Block", 5, 8, 4, 3), ("Clothesline", "Whip Clothesline", 14, 14, 10, 16),
            ("Clothesline", "Spear", 14, 2, 4, 8), ("Clothesline", "Running Lariat", 12, 4, 4, 10), ("Clothesline", "Corner Clothesline", 10, 6, 6, 12),
            ("Clothesline", "Whip Shoulder Block", 10, 8, 4, 6), ("Clothesline", "Running Knee", 2, 10, 12, 4), ("Clothesline", "Flying Forearm", 0, 8, 14, 10), ("Clothesline", "Big Boot", 14, 0, 0, 6), ("Clothesline", "Jumping Knee", 4, 10, 8, 6),
            ("Grapple", "Grapple", 50, 34, 50, 50), ("Grapple", "Side Headlock", 16, 14, 10, 14), ("Grapple", "Wristlock", 4, 14, 10, 8),
            ("Grapple", "Armbar", 4, 14, 10, 6), ("Grapple", "Sleeper", 10, 8, 4, 10), ("Grapple", "Boston Crab", 8, 10, 4, 6),
            ("Grapple", "Sharpshooter", 2, 8, 4, 6), ("Grapple", "Crossface", 2, 12, 4, 4), ("Grapple", "Leg Lock", 6, 12, 6, 6),
            ("Slam", "Slam", 30, 18, 24, 28), ("Slam", "Snap Suplex", 6, 16, 12, 10), ("Slam", "Arm Drag", 4, 8, 6, 4), ("Slam", "Vertical Suplex", 10, 16, 8, 10),
            ("Slam", "German Suplex", 6, 18, 8, 4), ("Slam", "Belly to Belly", 10, 12, 4, 6), ("Slam", "Powerbomb", 18, 4, 4, 8),
            ("Slam", "Piledriver", 10, 6, 4, 8), ("Slam", "DDT", 4, 12, 16, 16), ("Slam", "Neckbreaker", 4, 8, 12, 14),
            ("Slam", "Spinebuster", 14, 4, 2, 10), ("Slam", "Back Body Drop", 10, 8, 6, 10), ("Slam", "Whip Hip Toss", 2, 6, 10, 4),
            ("Dropkick", "Dropkick", 40, 34, 26, 36), ("Dropkick", "Whip Dropkick", 10, 14, 12, 14), ("Dropkick", "Low Dropkick", 3, 9, 8, 4), ("Dropkick", "Arm Drag", 2, 6, 4, 2), ("Dropkick", "Chop Block", 5, 8, 2, 4), ("Dropkick", "Diving Crossbody", 4, 8, 14, 8),
            ("Dropkick", "Diving Elbow Drop", 12, 10, 6, 16), ("Dropkick", "Diving Splash", 14, 6, 10, 8), ("Dropkick", "Moonsault", 0, 4, 14, 2),
            ("Dropkick", "Missile Dropkick", 0, 8, 10, 4), ("Dropkick", "Springboard", 0, 4, 14, 2), ("Dropkick", "Springboard Crossbody", 0, 2, 10, 2),
            ("Dropkick", "Corner Splash", 20, 6, 4, 10), ("Dropkick", "Elbow Drop", 10, 8, 4, 10), ("Dropkick", "Leg Drop", 6, 4, 2, 12),
            ("Dropkick", "Flying Crossbody", 0, 8, 18, 8), ("Dropkick", "Spinning Heel Kick", 0, 10, 18, 8), ("Dropkick", "Hurricanrana", 0, 6, 16, 2),
            ("Dropkick", "Flying Forearm", 8, 10, 8, 14), ("Dropkick", "Jumping Knee", 12, 12, 8, 12), ("Dropkick", "Big Boot", 14, 2, 0, 6), ("Dropkick", "Enzuigiri", 0, 10, 10, 4),
            // the links of an exchange: the first of each row is the move the simulator names
            ("Lariat", "Lariat", 40, 30, 20, 40), ("Lariat", "Clothesline", 16, 16, 12, 18), ("Lariat", "Flying Forearm", 4, 14, 24, 16), ("Lariat", "Big Boot", 20, 4, 0, 8), ("Lariat", "Jumping Knee", 6, 14, 12, 8),
            ("Arm Drag", "Arm Drag", 40, 40, 40, 40), ("Arm Drag", "Hip Toss", 20, 14, 8, 16), ("Arm Drag", "Headscissors", 0, 4, 20, 4),
            ("Hip Toss", "Hip Toss", 40, 40, 36, 40), ("Hip Toss", "Arm Drag", 6, 16, 20, 12), ("Hip Toss", "Hurricanrana", 0, 4, 14, 2),
            ("Headscissors", "Headscissors", 40, 40, 40, 40), ("Headscissors", "Hurricanrana", 0, 14, 26, 10),
            ("Snapmare", "Snapmare", 40, 40, 40, 40), ("Snapmare", "Headlock Takeover", 16, 20, 12, 16),
            ("Headlock Takeover", "Headlock Takeover", 40, 40, 40, 40), ("Headlock Takeover", "Snapmare", 14, 20, 16, 18),
            ("Stomp", "Stomp", 40, 40, 34, 40), ("Stomp", "Elbow Drop", 14, 12, 10, 18), ("Stomp", "Leg Drop", 10, 8, 16, 16), ("Stomp", "Knee Drop", 16, 22, 14, 12),
            ("Elbow Drop", "Elbow Drop", 40, 34, 30, 40), ("Elbow Drop", "Leg Drop", 14, 10, 18, 18), ("Elbow Drop", "Knee Drop", 14, 22, 14, 10), ("Elbow Drop", "Stomp", 14, 6, 4, 10),
            ("Moonsault", "Moonsault", 40, 40, 40, 40), ("Moonsault", "Diving Splash", 10, 10, 22, 10), ("Moonsault", "Diving Elbow Drop", 10, 14, 14, 16),
            ("DDT", "DDT", 40, 34, 40, 40), ("DDT", "Neckbreaker", 10, 14, 18, 22), ("DDT", "Snap Suplex", 14, 24, 14, 12), ("DDT", "Vertical Suplex", 18, 16, 4, 10), ("DDT", "Piledriver", 14, 6, 0, 6),
            ("German Suplex", "German Suplex", 40, 40, 40, 40), ("German Suplex", "Back Suplex", 26, 18, 16, 20),
            ("Back Suplex", "Back Suplex", 40, 40, 40, 40), ("Back Suplex", "German Suplex", 12, 22, 12, 8),
            ("Spinebuster", "Spinebuster", 40, 40, 40, 40), ("Spinebuster", "Belly to Belly", 16, 22, 12, 12), ("Spinebuster", "Back Body Drop", 14, 12, 14, 16),
            ("Back Body Drop", "Back Body Drop", 40, 40, 40, 40), ("Back Body Drop", "Spinebuster", 18, 6, 4, 10), ("Back Body Drop", "Belly to Belly", 12, 18, 8, 8),
            ("Shoulder Block", "Shoulder Block", 40, 40, 40, 40), ("Shoulder Block", "Clothesline", 16, 10, 8, 14), ("Shoulder Block", "Chop Block", 5, 8, 2, 3), ("Shoulder Block", "Flying Forearm", 4, 12, 16, 12),
            ("Corner Splash", "Corner Splash", 40, 40, 40, 40), ("Corner Splash", "Corner Clothesline", 26, 20, 14, 26),
            ("Cutter", "Cutter", 40, 40, 40, 40), ("Cutter", "Neckbreaker", 14, 16, 14, 18),
            ("Superkick", "Superkick", 40, 36, 40, 40), ("Superkick", "Jumping Knee", 10, 18, 10, 12), ("Superkick", "Spinning Heel Kick", 0, 10, 20, 8),
            ("Enzuigiri", "Enzuigiri", 40, 40, 40, 40), ("Enzuigiri", "Spinning Heel Kick", 0, 12, 24, 10),
            ("Knee Strike", "Knee Strike", 40, 40, 40, 40), ("Knee Strike", "Jumping Knee", 18, 22, 22, 18), ("Knee Strike", "Forearm Smash", 14, 12, 8, 14),
            ("Big Boot", "Big Boot", 40, 40, 40, 40), ("Big Boot", "Lariat", 18, 10, 6, 16),
            ("Gut Kick", "Gut Kick", 40, 40, 40, 40), ("Gut Kick", "Knee Lift", 40, 34, 20, 26), ("Gut Kick", "Leg Kick", 8, 16, 12, 10), ("Gut Kick", "Arm Kick", 4, 10, 8, 6),
            ("Corner Chops", "Corner Chops", 40, 40, 40, 40), ("Corner Chops", "Corner Punches", 30, 26, 24, 34),
            ("Waistlock", "Waistlock", 40, 40, 40, 40), ("Waistlock", "Side Headlock", 20, 10, 10, 16), ("Waistlock", "Arm Wringer", 6, 16, 12, 10), ("Waistlock", "Wristlock", 4, 16, 12, 8),
            ("Side Headlock", "Side Headlock", 40, 40, 40, 40), ("Side Headlock", "Wristlock", 6, 16, 14, 10), ("Side Headlock", "Waistlock", 12, 12, 6, 6),
            ("Taunt", "Taunt", 40, 40, 40, 40), ("Taunt", "Point", 20, 30, 24, 24), ("Taunt", "Flex", 30, 10, 10, 20), ("Taunt", "Crowd Taunt", 10, 20, 26, 16),
        };
    }
}
