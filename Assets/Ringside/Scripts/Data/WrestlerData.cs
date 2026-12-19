using System.Collections.Generic;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Data
{
    /// <summary>
    /// STATIC wrestler template (spec: Wrestler data). All MUTABLE career state lives in plain C# classes
    /// elsewhere; never write to this asset at runtime. Build a per-match WrestlerSnapshot with <see cref="ToSnapshot"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Ringside/Wrestler Data", fileName = "Wrestler")]
    public sealed class WrestlerData : ScriptableObject
    {
        public string WrestlerName = "Wrestler";
        public Archetype Archetype = Archetype.Powerhouse;
        [Range(1, 100)] public int Power = 50, Speed = 50, Toughness = 50, Charisma = 50, Stamina = 50;
        public int Age = 25;
        public List<Trait> Traits = new List<Trait>();
        public string FinisherName = "Finisher";
        public FinishType FinisherType = FinishType.Pinfall;
        /// <summary>Named signature move ("" = SignatureMoves default for the name and archetype).</summary>
        public string SignatureName = "";
        [Range(0, 100)] public int Chemistry = 50;

        [Header("Narrative (commentary only, never mechanical)")]
        public string Hometown = "";
        public string Dream = "";
        public string Fear = "";
        public string SignatureTaunt = "";

        [Header("Look")]
        public WrestlerLook Look = new WrestlerLook();
        // SPRITE SWAP POINT: drawn part sprites per rig part (head, torso, armL, armR, legL, legR). Null = placeholder rects.
        public Sprite[] PartSprites = new Sprite[6];
        public Sprite Portrait;

        public WrestlerSnapshot ToSnapshot(int popularity = 50) => new WrestlerSnapshot
        {
            Name = WrestlerName, Archetype = Archetype,
            Power = Power, Speed = Speed, Toughness = Toughness, Charisma = Charisma, Stamina = Stamina,
            Traits = new List<Trait>(Traits), FinisherName = FinisherName, FinisherType = FinisherType, SignatureName = SignatureName,
            Popularity = popularity, Chemistry = Chemistry,
            Hometown = Hometown, Dream = Dream, Taunt = SignatureTaunt,
        };
    }
}
