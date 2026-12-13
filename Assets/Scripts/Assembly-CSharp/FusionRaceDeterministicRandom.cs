using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Deterministic random choices for Fusion race track generation. Stream-based calls are
/// reserved for run-sequenced decisions; context overloads derive each result independently
/// from the configured seed and a stable Transform hierarchy key.
/// </summary>
/// <remarks>
/// Context keys include hierarchy names, sibling indices, cached local positions, and the
/// nearest TrackChunk's world position. Coordinate-keyed calls support track selection and
/// jetpack lane changes without depending on local frame timing. Online SpawnPointManager
/// selection uses the same seeded context roll and omits account-specific Daily Letters.
/// </remarks>
public static class FusionRaceDeterministicRandom
{
    private static bool enabled;
    private static uint configuredSeed;
    private static uint streamState;
    private static readonly Dictionary<Transform, Vector3> stableLocalPositions = new Dictionary<Transform, Vector3>();

    /// <summary>True while deterministic race generation is configured.</summary>
    public static bool IsEnabled
    {
        get { return enabled; }
    }

    /// <summary>Enable deterministic generation with the shared race seed.</summary>
    public static void Configure(int seed)
    {
        configuredSeed = unchecked((uint)seed);
        enabled = true;
        ResetRun();
    }

    /// <summary>Reset the run-sequenced generator to the configured seed.</summary>
    public static void ResetRun()
    {
        streamState = Mix(configuredSeed ^ 0x9E3779B9u);
        if (streamState == 0u)
        {
            streamState = 0x6D2B79F5u;
        }
    }

    /// <summary>Disable deterministic generation; callers retain their original Unity random behavior.</summary>
    public static void Disable()
    {
        enabled = false;
        stableLocalPositions.Clear();
    }

    /// <summary>Return a run-sequenced integer in [minInclusive, maxExclusive).</summary>
    public static int Range(int minInclusive, int maxExclusive)
    {
        if (!enabled)
        {
            return UnityEngine.Random.Range(minInclusive, maxExclusive);
        }
        return RangeFromStream(minInclusive, maxExclusive);
    }

    /// <summary>Return an integer keyed by the stable hierarchy identity of context.</summary>
    public static int Range(int minInclusive, int maxExclusive, Transform context)
    {
        if (!enabled)
        {
            return UnityEngine.Random.Range(minInclusive, maxExclusive);
        }
        if (context == null)
        {
            return RangeFromStream(minInclusive, maxExclusive);
        }
        if (maxExclusive <= minInclusive)
        {
            return minInclusive;
        }
        uint key = ContextKey(context);
        key = Mix(key ^ unchecked((uint)minInclusive));
        key = Mix(key ^ unchecked((uint)maxExclusive) ^ 0xA511E9B3u);
        return RangeFromKey(minInclusive, maxExclusive, key);
    }

    /// <summary>
    /// Return an integer keyed by a world-space coordinate and a local decision index.
    /// This keeps repeated track/flight choices stable even when peers reach them on different frames.
    /// </summary>
    public static int Range(int minInclusive, int maxExclusive, float worldPosition, int decisionIndex)
    {
        if (!enabled)
        {
            return UnityEngine.Random.Range(minInclusive, maxExclusive);
        }
        if (maxExclusive <= minInclusive)
        {
            return minInclusive;
        }

        uint key = Mix(configuredSeed ^ FloatBits(worldPosition));
        key = Mix(key ^ unchecked((uint)decisionIndex) ^ 0xD1B54A35u);
        key = Mix(key ^ unchecked((uint)minInclusive));
        key = Mix(key ^ unchecked((uint)maxExclusive) ^ 0xA511E9B3u);
        return RangeFromKey(minInclusive, maxExclusive, NextKeyUInt(key));
    }

    /// <summary>Return a float keyed by the stable hierarchy identity of context.</summary>
    public static float Range(float minInclusive, float maxInclusive, Transform context)
    {
        if (!enabled)
        {
            return UnityEngine.Random.Range(minInclusive, maxInclusive);
        }
        if (context == null)
        {
            uint value = NextStreamUInt();
            return FloatRange(minInclusive, maxInclusive, value);
        }
        if (maxInclusive <= minInclusive)
        {
            return minInclusive;
        }
        uint key = ContextKey(context);
        key = Mix(key ^ FloatBits(minInclusive));
        key = Mix(key ^ FloatBits(maxInclusive) ^ 0x63D83595u);
        return FloatRange(minInclusive, maxInclusive, NextKeyUInt(key));
    }

    private static int RangeFromStream(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            return minInclusive;
        }
        return RangeFromKey(minInclusive, maxExclusive, NextStreamUInt());
    }

    private static int RangeFromKey(int minInclusive, int maxExclusive, uint firstValue)
    {
        uint bound = unchecked((uint)((long)maxExclusive - (long)minInclusive));
        if (bound == 0u)
        {
            return minInclusive;
        }
        uint threshold = unchecked(0u - bound) % bound;
        uint value = firstValue;
        while (value < threshold)
        {
            value = NextKeyUInt(value ^ 0xB5297A4Du);
        }
        long result = (long)minInclusive + (long)(value % bound);
        return (int)result;
    }

    private static float FloatRange(float minInclusive, float maxInclusive, uint value)
    {
        float unit = (value >> 8) * (1f / 16777216f);
        return minInclusive + (maxInclusive - minInclusive) * unit;
    }

    private static uint ContextKey(Transform context)
    {
        uint hash = 2166136261u;
        List<Transform> path = new List<Transform>();
        for (Transform current = context; current != null; current = current.parent)
        {
            path.Add(current);
        }
        for (int i = path.Count - 1; i >= 0; i--)
        {
            Transform current = path[i];
            hash = AddString(hash, current.name);
            hash = AddUInt(hash, unchecked((uint)current.GetSiblingIndex()));
            Vector3 position = GetStableLocalPosition(current);
            hash = AddUInt(hash, FloatBits(position.x));
            hash = AddUInt(hash, FloatBits(position.y));
            hash = AddUInt(hash, FloatBits(position.z));
        }

        TrackChunk chunk = context.GetComponentInParent<TrackChunk>();
        if (chunk != null)
        {
            Vector3 placement = chunk.transform.position;
            hash = AddUInt(hash, FloatBits(placement.x));
            hash = AddUInt(hash, FloatBits(placement.y));
            hash = AddUInt(hash, FloatBits(placement.z));
        }
        hash = AddUInt(hash, configuredSeed);
        return Mix(hash);
    }

    private static Vector3 GetStableLocalPosition(Transform target)
    {
        Vector3 position;
        if (!stableLocalPositions.TryGetValue(target, out position))
        {
            position = target.localPosition;
            stableLocalPositions.Add(target, position);
        }
        return position;
    }

    private static uint AddString(uint hash, string value)
    {
        if (value == null)
        {
            return AddUInt(hash, 0u);
        }
        for (int i = 0; i < value.Length; i++)
        {
            hash = AddUInt(hash, value[i]);
        }
        return AddUInt(hash, 0xFFu);
    }

    private static uint AddUInt(uint hash, uint value)
    {
        for (int i = 0; i < 4; i++)
        {
            hash ^= (byte)(value & 0xFFu);
            hash *= 16777619u;
            value >>= 8;
        }
        return hash;
    }

    private static uint FloatBits(float value)
    {
        return unchecked((uint)BitConverter.ToInt32(BitConverter.GetBytes(value), 0));
    }

    private static uint NextStreamUInt()
    {
        streamState += 0x9E3779B9u;
        return Mix(streamState);
    }

    private static uint NextKeyUInt(uint value)
    {
        return Mix(value + 0x9E3779B9u);
    }

    private static uint Mix(uint value)
    {
        value ^= value >> 16;
        value *= 0x7FEB352Du;
        value ^= value >> 15;
        value *= 0x846CA68Bu;
        value ^= value >> 16;
        return value;
    }
}
