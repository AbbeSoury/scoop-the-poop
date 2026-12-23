namespace ScoopThePoop.Core
{
    /// <summary>Hasard reproductible : une même toilette est toujours salie de la même façon.</summary>
    public sealed class Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)seed * 2654435761u + 1013904223u; if (s == 0) s = 1; }
        public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 16777216f; }
        public float Range(float a, float b) => a + (b - a) * Next();
        public int Int(int n) => (int)(Next() * n);
    }
}
