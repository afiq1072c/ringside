using UnityEngine;

namespace Ringside.Data
{
    /// <summary>Tier intro card (shown once on debut at a tier): promotion name, vibe, champion, why it matters. Static data only.</summary>
    [CreateAssetMenu(menuName = "Ringside/Tier Intro", fileName = "TierIntro")]
    public sealed class TierIntroData : ScriptableObject
    {
        [Range(0, 3)] public int Tier;
        public string PromotionName = "";
        [TextArea] public string Vibe = "";
        public string ChampionName = "";
        [TextArea] public string WhyItMatters = "";
        public Color AccentColor = Color.white;
    }
}
