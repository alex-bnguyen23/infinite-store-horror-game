namespace InfiniteStore
{
    // Small allocation-free xorshift RNG. Seeded per showroom so a cell always rebuilds the same way.
    public struct Rng
    {
        uint state;

        public Rng(uint seed)
        {
            state = seed == 0 ? 0x9E3779B9u : seed;
        }

        public uint NextUInt()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        // [0, 1)
        public float Value() => (NextUInt() & 0xFFFFFF) / 16777216f;

        // [min, max)
        public int Range(int min, int max) => max <= min ? min : min + (int)(NextUInt() % (uint)(max - min));

        public float Range(float min, float max) => min + (max - min) * Value();

        public bool Chance(float probability) => Value() < probability;

        public static uint Hash(int seed, int x, int z)
        {
            unchecked
            {
                uint h = (uint)seed * 0x27D4EB2Du;
                h ^= (uint)x * 0x165667B1u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)z * 0xD3A2646Cu;
                h *= 0x9E3779B1u;
                h ^= h >> 15;
                h *= 0x85EBCA77u;
                h ^= h >> 13;
                return h == 0 ? 1u : h;
            }
        }
    }
}
