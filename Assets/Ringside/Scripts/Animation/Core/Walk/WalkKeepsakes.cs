using System;

namespace Ringside.Walk
{
    /// <summary>
    /// What this wrestler has to show for the career so far, as the rooms draw it: the trophy case in the office and
    /// the open locker. Small counts only, so that a room is painted again just when one of them changes.
    /// </summary>
    public struct WalkKeepsakes : IEquatable<WalkKeepsakes>
    {
        public const int MaxCups = 5, MaxPictures = 3;

        /// <summary>The two best belts ever won, as the company level of each plus one; 0 for none.</summary>
        public int Belt, SecondBelt;
        public bool BeltIsTag, SecondIsTag;
        /// <summary>Tournaments won, up to <see cref="MaxCups"/>.</summary>
        public int Cups;
        public bool FiveStars, HundredMatches;
        /// <summary>Somebody this manager looked after before has retired: their picture stands in the case.</summary>
        public bool OldFriend;
        /// <summary>Held today: these hang in the locker.</summary>
        public bool Champion, TagChampion;
        public bool Injured;
        /// <summary>Things stuck up in the locker door since the first night, up to <see cref="MaxPictures"/>.</summary>
        public int Pictures;
        /// <summary>The big things bought: equipment in the gym, an ice bath by the physio, a robe and the lights to wear it in.</summary>
        public bool GymKit, IceBath, Entrance;
        /// <summary>The wrestling school in the gym: 0 for none, then its three steps, and the founder's name for the sign.</summary>
        public int School;
        public string SchoolName;

        public bool EmptyCase => Belt == 0 && Cups == 0 && !FiveStars && !HundredMatches && !OldFriend;

        int Key => Belt | SecondBelt << 3 | Cups << 6 | Pictures << 9 | Bit(BeltIsTag, 12) | Bit(SecondIsTag, 13) | Bit(FiveStars, 14)
            | Bit(HundredMatches, 15) | Bit(OldFriend, 16) | Bit(Champion, 17) | Bit(TagChampion, 18) | Bit(Injured, 19)
            | Bit(GymKit, 20) | Bit(IceBath, 21) | Bit(Entrance, 22) | School << 23;
        static int Bit(bool on, int at) => on ? 1 << at : 0;

        public bool Equals(WalkKeepsakes o) => Key == o.Key && (SchoolName ?? "") == (o.SchoolName ?? "");
        public override bool Equals(object o) => o is WalkKeepsakes k && Equals(k);
        public override int GetHashCode() => Key;
    }
}
