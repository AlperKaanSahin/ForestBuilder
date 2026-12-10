using UnityEngine;

// The sequence is independent of UnityEngine.Random and the runtime's System.Random version.
public sealed class SeededRandom
{
    private uint state;

    public SeededRandom(int seed) => state = unchecked((uint)seed);

    internal static uint Mix(uint value)
    {
        unchecked
        {
            value ^= value >> 16;
            value *= 0x85EBCA6Bu;
            value ^= value >> 13;
            value *= 0xC2B2AE35u;
            return value ^ (value >> 16);
        }
    }

    public int NextSeed()
    {
        state = unchecked(state + 0x9E3779B9u);
        return unchecked((int)Mix(state));
    }

    public double NextDouble() => unchecked((uint)NextSeed()) / 4294967296.0;

    public int Range(int min, int maxExclusive) =>
        min + (int)(NextDouble() * (maxExclusive - min));

    public float Range(float min, float max) => min + (max - min) * (float)NextDouble();

    public Vector2 InsideUnitCircle()
    {
        Vector2 point;
        do
        {
            point = new Vector2(Range(-1f, 1f), Range(-1f, 1f));
        } while (point.sqrMagnitude > 1f);

        return point;
    }
}
