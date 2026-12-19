using System;

namespace Ringside.Career
{
    /// <summary>
    /// Deterministic per-week RNG streams: Random(hash(seed, week, stream)). Same seed + same actions = same
    /// career, and a loaded save continues exactly as the unsaved run would have.
    /// </summary>
    public static class CareerRng
    {
        public const int StreamAction = 1, StreamWorld = 2, StreamMatch = 3, StreamOffers = 4, StreamEvents = 5, StreamFall = 6, StreamText = 7, StreamSetup = 8;

        public static int Hash(int seed, int week, int stream, int salt = 0)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)seed) * 16777619u;
                h = (h ^ (uint)week) * 16777619u;
                h = (h ^ (uint)stream) * 16777619u;
                h = (h ^ (uint)salt) * 16777619u;
                h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
                return (int)(h & 0x7fffffff);
            }
        }

        public static Random For(int seed, int week, int stream, int salt = 0) => new Random(Hash(seed, week, stream, salt));
    }
}
