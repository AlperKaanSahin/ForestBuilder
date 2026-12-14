using System;
using System.Globalization;
using UnityEngine;

public static class RunSeed
{
    public const int LatestGenerationVersion = 10;
    public static bool UsesResourceEconomy => GenerationVersion >= 10;
    public static int GenerationVersion { get; private set; } = LatestGenerationVersion;
    // Bit positions are the append-only order in DefaultRegionGenerationSettings.
    // Zero preserves the full generation-specific pool of pre-profile seeds.
    public static int BiomeMask { get; private set; }
    public static string Code => BiomeMask != 0
        ? FormattableString.Invariant($"v{GenerationVersion}:{Value}:{BiomeMask:X5}")
        : GenerationVersion == 9 ? Value.ToString(CultureInfo.InvariantCulture)
        : FormattableString.Invariant($"v{GenerationVersion}:{Value}");

    public static bool ValidPool(int version, int mask) =>
        mask == 0 || (version >= 9 && version <= LatestGenerationVersion && (mask & 0x33) == 0x33 && (mask & ~0xFFFFF) == 0);

    public static bool TryParse(string code, out int seed, out int version, out int mask)
    {
        seed = mask = 0;
        version = 9; // Unversioned codes were issued by v9.
        string[] parts = code.Trim().Split(':');
        if (parts.Length > 3) return false;
        if (parts.Length > 1 && (!parts[0].StartsWith("v", System.StringComparison.Ordinal) ||
            !int.TryParse(parts[0].Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out version) ||
            version < 1 || version > LatestGenerationVersion))
            return false;
        if (parts.Length == 3 && (parts[2].Length != 5 ||
            !int.TryParse(parts[2], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out mask) ||
            mask == 0 || !ValidPool(version, mask)))
            return false;
        return int.TryParse(parts[parts.Length == 1 ? 0 : 1], NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out seed);
    }

    public const int DefaultSeed = 12345;
    public static int Value { get; private set; } = DefaultSeed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Begin(DefaultSeed);

    public static void Begin(int seed, int generation = LatestGenerationVersion, int biomeMask = 0)
    {
        BiomeMask = biomeMask;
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
