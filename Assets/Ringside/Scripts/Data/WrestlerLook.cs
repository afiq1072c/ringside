using System;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Data
{
    public enum HeadVariant { Bald, ShortHair, Mohawk, LongHair, Mask, Pompadour }

    /// <summary>Cartoon silhouette. Auto = from the wrestler's archetype (set by <see cref="WrestlerLook.ForArchetype"/>).</summary>
    public enum BodyType { Auto = -1, Powerhouse = 0, Technician = 1, HighFlyer = 2, Showman = 3 }

    /// <summary>
    /// Placeholder look for a wrestler rig: flat colors + a head variant.
    /// SPRITE SWAP POINT: when drawn art arrives, a look becomes a sprite set id; the rig reads it in one place (WrestlerRig.Build).
    /// </summary>
    [Serializable]
    public sealed class WrestlerLook
    {
        public Color Skin = new Color(0.94f, 0.74f, 0.56f);
        /// <summary>Singlet/trunks + tights.</summary>
        public Color Primary = new Color(0.85f, 0.18f, 0.20f);
        /// <summary>Boots, wrist tape, mask.</summary>
        public Color Secondary = new Color(0.98f, 0.85f, 0.20f);
        public Color Hair = new Color(0.20f, 0.13f, 0.08f);
        public HeadVariant Head = HeadVariant.ShortHair;
        /// <summary>Silhouette for the procedural cartoon art (Auto = archetype).</summary>
        public BodyType Body = BodyType.Auto;

        /// <summary>Body used for drawing: Auto falls back to Technician (balanced) when no archetype was applied.</summary>
        public BodyType ResolvedBody => Body == BodyType.Auto ? BodyType.Technician : Body;

        public WrestlerLook Clone() => (WrestlerLook)MemberwiseClone();

        /// <summary>
        /// Copy with the archetype silhouette applied (if Body is Auto) and the archetype's flair:
        /// High-Flyers lean masked, Showmen get the big hair. Never mutates this look.
        /// </summary>
        public WrestlerLook ForArchetype(Archetype archetype)
        {
            var l = Clone();
            if (l.Body == BodyType.Auto) l.Body = (BodyType)(int)archetype;
            if (archetype == Archetype.Showman && l.Head == HeadVariant.ShortHair) l.Head = HeadVariant.Pompadour;
            return l;
        }

        static readonly Color[] Skins =
        {
            new Color(0.98f, 0.82f, 0.68f), new Color(0.94f, 0.74f, 0.56f), new Color(0.80f, 0.58f, 0.40f),
            new Color(0.62f, 0.42f, 0.28f), new Color(0.45f, 0.30f, 0.20f),
        };
        static readonly Color[] Gear =
        {
            new Color(0.86f, 0.16f, 0.18f), new Color(0.16f, 0.38f, 0.90f), new Color(0.10f, 0.70f, 0.35f),
            new Color(0.58f, 0.20f, 0.80f), new Color(0.98f, 0.55f, 0.10f), new Color(0.12f, 0.12f, 0.16f),
            new Color(0.95f, 0.90f, 0.25f), new Color(0.10f, 0.75f, 0.80f), new Color(0.95f, 0.40f, 0.70f),
        };
        static readonly Color[] Hairs =
        {
            new Color(0.15f, 0.10f, 0.07f), new Color(0.45f, 0.28f, 0.12f), new Color(0.90f, 0.78f, 0.40f),
            new Color(0.75f, 0.20f, 0.10f), new Color(0.85f, 0.85f, 0.88f), new Color(0.20f, 0.85f, 0.95f),
        };

        /// <summary>Deterministic placeholder look from a name (same name = same look every time).</summary>
        public static WrestlerLook FromName(string name, Archetype archetype)
        {
            uint h = 2166136261;
            foreach (char c in name ?? "") { h ^= c; h *= 16777619; }
            int Pick(int n, int salt) => (int)((h >> salt) % (uint)n);
            var look = new WrestlerLook
            {
                Skin = Skins[Pick(Skins.Length, 1)],
                Primary = Gear[Pick(Gear.Length, 5)],
                Hair = Hairs[Pick(Hairs.Length, 13)],
                Head = (HeadVariant)Pick(5, 17),
            };
            look.Secondary = Gear[(Pick(Gear.Length, 9) + 1 + Array.IndexOf(Gear, look.Primary)) % Gear.Length];
            if (look.Secondary == look.Primary) look.Secondary = Gear[(Array.IndexOf(Gear, look.Primary) + 3) % Gear.Length];
            if (archetype == Archetype.HighFlyer && look.Head == HeadVariant.Bald) look.Head = HeadVariant.Mask;
            if (archetype == Archetype.Powerhouse && look.Head == HeadVariant.Mask) look.Head = HeadVariant.Bald;
            if (archetype == Archetype.Showman && look.Head == HeadVariant.ShortHair) look.Head = HeadVariant.Pompadour;
            look.Body = (BodyType)(int)archetype;
            return look;
        }

        /// <summary>Look variants offered at character creation.</summary>
        public static WrestlerLook Variant(int index)
        {
            index = ((index % 6) + 6) % 6;
            return new WrestlerLook
            {
                Skin = Skins[index % Skins.Length], Primary = Gear[index], Secondary = Gear[(index + 4) % Gear.Length],
                Hair = Hairs[index % Hairs.Length], Head = (HeadVariant)(index % 5),
            };
        }
    }
}
