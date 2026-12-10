using UnityEngine;

public static class RunSeed
{
    public const int LatestGenerationVersion = 3;
    public static int GenerationVersion { get; private set; } = LatestGenerationVersion;
    public const int DefaultSeed = 12345;
    public static int Value { get; private set; } = DefaultSeed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Begin(DefaultSeed);

    public static void Begin(int seed, int generation = LatestGenerationVersion)
    {
        Value = seed;
        GenerationVersion = generation;
    }

    public static int StartingRegionSeed => Derive(Value, 0, 0, 0, 1);

    public static int OfferSeed(HexCoordinates coordinates, int rerollIndex) =>
        Derive(Value, coordinates.Q, coordinates.R, rerollIndex, 2);

    private static int Derive(int seed, int q, int r, int index, uint stream)
    {
        unchecked
        {
            uint hash = SeededRandom.Mix((uint)seed ^ ((uint)GenerationVersion * 0x9E3779B9u));
            hash = SeededRandom.Mix(hash ^ stream);
            hash = SeededRandom.Mix(hash ^ (uint)q);
            hash = SeededRandom.Mix(hash ^ (uint)r);
            return (int)SeededRandom.Mix(hash ^ (uint)index);
        }
    }
}
