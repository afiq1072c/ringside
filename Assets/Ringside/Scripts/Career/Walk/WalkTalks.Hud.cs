using Ringside.Career;

namespace Ringside.Walk
{
    /// <summary>The few words the walking screen shows without anybody being asked.</summary>
    public static partial class WalkTalks
    {
        /// <summary>Somebody in this room wants the player: an offer on the desk, a decision to make.</summary>
        public static bool RoomAlert(CareerManager c, WalkPlace place) => People(c, place).Exists(p => p.Alert);

        /// <summary>What the player is working towards right now, one short line ("" for none).</summary>
        public static string Goal(CareerManager c) => "";

        /// <summary>A fall is on its way: what the signs say ("" for none).</summary>
        public static string Warning(CareerManager c) => "";

        /// <summary>One sentence of help for a new player in this room, or null.</summary>
        public static string Tip(CareerManager c, WalkPlace place) => null;
    }
}
