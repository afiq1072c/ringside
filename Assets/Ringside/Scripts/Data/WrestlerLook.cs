using System;
using Ringside.Career;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Data
{
    public enum HeadVariant { Bald, ShortHair, Mohawk, LongHair, Mask }

    /// <summary>Ring gear cut. Auto keeps the old behaviour (tights or trunks from the name).</summary>
    public enum GearStyle { Auto, Trunks, Tights, Singlet, Bodysuit }

    /// <summary>Body type of the sprite; Auto = from the archetype (Powerhouse heavy, HighFlyer light, others standard).</summary>
    public enum BodyKind { Auto, Light, Standard, Heavy }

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
        /// <summary>Trunks, tights, singlet (torso in the Primary colour) or bodysuit (singlet + tights).</summary>
        public GearStyle Gear = GearStyle.Auto;
        /// <summary>Knee pad colour when <see cref="CustomPads"/>; otherwise the pads are the boots' light tone.</summary>
        public bool CustomPads;
        public Color Pads = Color.white;
        public BodyKind Body = BodyKind.Auto;

        static readonly Color[] Skins =
        {
            new Color(0.98f, 0.82f, 0.68f), new Color(0.94f, 0.74f, 0.56f), new Color(0.80f, 0.58f, 0.40f),
            new Color(0.62f, 0.42f, 0.28f), new Color(0.45f, 0.30f, 0.20f), new Color(0.99f, 0.88f, 0.78f),
            new Color(0.88f, 0.66f, 0.46f), new Color(0.72f, 0.50f, 0.34f), new Color(0.54f, 0.36f, 0.24f),
            new Color(0.36f, 0.24f, 0.17f),
        };
        static readonly Color[] GearColors =
        {
            new Color(0.86f, 0.16f, 0.18f), new Color(0.16f, 0.38f, 0.90f), new Color(0.10f, 0.70f, 0.35f),
            new Color(0.58f, 0.20f, 0.80f), new Color(0.98f, 0.55f, 0.10f), new Color(0.12f, 0.12f, 0.16f),
            new Color(0.95f, 0.90f, 0.25f), new Color(0.10f, 0.75f, 0.80f), new Color(0.95f, 0.40f, 0.70f),
            new Color(0.94f, 0.94f, 0.92f), new Color(0.50f, 0.10f, 0.14f), new Color(0.08f, 0.22f, 0.50f),
            new Color(0.14f, 0.45f, 0.28f), new Color(0.62f, 0.62f, 0.66f), new Color(0.80f, 0.62f, 0.28f),
        };
        static readonly Color[] Hairs =
        {
            new Color(0.15f, 0.10f, 0.07f), new Color(0.45f, 0.28f, 0.12f), new Color(0.90f, 0.78f, 0.40f),
            new Color(0.75f, 0.20f, 0.10f), new Color(0.85f, 0.85f, 0.88f), new Color(0.20f, 0.85f, 0.95f),
            new Color(0.05f, 0.05f, 0.06f), new Color(0.60f, 0.40f, 0.20f), new Color(0.96f, 0.88f, 0.55f),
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
                Primary = GearColors[Pick(GearColors.Length, 5)],
                Hair = Hairs[Pick(Hairs.Length, 13)],
                Head = (HeadVariant)Pick(5, 17),
            };
            look.Secondary = GearColors[(Pick(GearColors.Length, 9) + 1 + Array.IndexOf(GearColors, look.Primary)) % GearColors.Length];
            if (look.Secondary == look.Primary) look.Secondary = GearColors[(Array.IndexOf(GearColors, look.Primary) + 3) % GearColors.Length];
            int g = Pick(10, 21);
            look.Gear = g < 4 ? GearStyle.Trunks : g < 6 ? GearStyle.Tights : g < 9 ? GearStyle.Singlet : GearStyle.Bodysuit;
            switch (Pick(4, 25))
            {
                case 1: look.CustomPads = true; look.Pads = new Color(0.94f, 0.94f, 0.92f); break;
                case 2: look.CustomPads = true; look.Pads = new Color(0.12f, 0.12f, 0.15f); break;
                case 3: look.CustomPads = true; look.Pads = look.Primary; break;
            }
            // one wrestler in four breaks from his archetype's usual body
            if (Pick(4, 27) == 0) look.Body = (BodyKind)(1 + Pick(3, 29));
            if (archetype == Archetype.HighFlyer && look.Head == HeadVariant.Bald) look.Head = HeadVariant.Mask;
            if (archetype == Archetype.Powerhouse && look.Head == HeadVariant.Mask) look.Head = HeadVariant.Bald;
            return look;
        }

        // ---- character creation: the palettes the picker offers, and saving the pick
        public static int SkinCount => Skins.Length;
        public static int GearColorCount => GearColors.Length;
        public static int HairCount => Hairs.Length;
        public static Color SkinAt(int i) => Skins[((i % Skins.Length) + Skins.Length) % Skins.Length];
        public static Color GearColorAt(int i) => GearColors[((i % GearColors.Length) + GearColors.Length) % GearColors.Length];
        public static Color HairAt(int i) => Hairs[((i % Hairs.Length) + Hairs.Length) % Hairs.Length];

        /// <summary>The look for a saved pick (Custom = false falls back to the preset variant).</summary>
        public static WrestlerLook FromChoice(LookChoice c, int variantFallback)
        {
            if (c == null || !c.Custom) return Variant(variantFallback);
            var look = new WrestlerLook
            {
                Skin = SkinAt(c.Skin), Primary = GearColorAt(c.Primary), Secondary = GearColorAt(c.Secondary), Hair = HairAt(c.Hair),
                Head = (HeadVariant)Mathf.Clamp(c.Head, 0, 4),
                Gear = (GearStyle)Mathf.Clamp(c.Gear, 0, 4),
                Body = (BodyKind)Mathf.Clamp(c.Body, 0, 3),
                CustomPads = c.CustomPads,
            };
            if (c.CustomPads) look.Pads = GearColorAt(c.Pads);
            return look;
        }

        /// <summary>The player's own look: their custom pick, else the preset variant.</summary>
        public static WrestlerLook Of(WrestlerState p) => FromChoice(p?.Look, p != null ? p.LookVariant : 0);

        /// <summary>A preset variant written out as a pick (the starting point of the gear picker).</summary>
        public static LookChoice ChoiceFromVariant(int index)
        {
            index = ((index % 6) + 6) % 6;
            return new LookChoice
            {
                Custom = true, Skin = index % Skins.Length, Primary = index, Secondary = (index + 4) % GearColors.Length,
                Hair = index % Hairs.Length, Head = index % 5, Gear = (int)GearStyle.Auto, Body = (int)BodyKind.Auto,
            };
        }

        /// <summary>Look variants offered at character creation.</summary>
        public static WrestlerLook Variant(int index)
        {
            index = ((index % 6) + 6) % 6;
            return new WrestlerLook
            {
                Skin = Skins[index % Skins.Length], Primary = GearColors[index], Secondary = GearColors[(index + 4) % GearColors.Length],
                Hair = Hairs[index % Hairs.Length], Head = (HeadVariant)(index % 5),
            };
        }
    }
}
