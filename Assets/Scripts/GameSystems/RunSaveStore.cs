using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class RunSaveData
{
    public int format;
    public int generation;
    public int biomeMask;
    public bool completed;
    public string runId;
    public int seed;
    public double elapsedSeconds;
    public Vector3 position;
    public float facing;
    public int coins;
    public long pendingPayout;
    public int saleBonusRemainder;
    public List<SavedAmount> inventory = new();
    public List<SavedAmount> upgrades = new();
    public List<string> unlocks = new();
    public List<SavedExpansion> expansions = new();
    public List<SavedOffer> rerolledOffers = new();
    public int availableRerolls;
    public List<SavedNodeState> harvestedNodes = new();
    public List<SavedGroundPiece> groundPieces = new();
}

[Serializable]
public struct SavedNodeState
{
    public int q;
    public int r;
    public int index;
    public int health;
}

[Serializable]
public struct SavedGroundPiece
{
    public string resourceId;
    public int amount;
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 velocity;
    public Vector3 angularVelocity;
    public bool collectible;
    public bool sleeping;
    public int visualVariant;
    public Vector3 visualScale;
}

[Serializable]
public struct SavedOffer
{
    public int q;
    public int r;
    public int rerollIndex;
    public HexCoordinates Coordinates => new(q, r);

    public SavedOffer(HexCoordinates coordinates, int rerollIndex)
    {
        q = coordinates.Q;
        r = coordinates.R;
        this.rerollIndex = rerollIndex;
    }
}

[Serializable]
public struct SavedExpansion
{
    public SavedOffer offer;
    public int candidateIndex;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public string debugBiome;
#endif

    public SavedExpansion(SavedOffer offer, int candidateIndex)
    {
        this.offer = offer;
        this.candidateIndex = candidateIndex;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        debugBiome = null;
#endif
    }
}

[Serializable]
public struct SavedAmount
{
    public string id;
    public int amount;

    public SavedAmount(string id, int amount)
    {
        this.id = id;
        this.amount = amount;
    }
}

public static class RunSaveStore
{
    private const int FormatVersion = 5;
    private static bool launchPending;
    private static RunSaveData resumeData;
    public static string ProfileDirectory
    {
        get
        {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetString("ForestBuilder.TestSaveName", "").Length > 0)
                return SavePath + ".profile";
#endif
            return Application.persistentDataPath;
        }
    }
    private static string SavePath
    {
        get
        {
#if UNITY_EDITOR
            string testName = UnityEditor.SessionState.GetString("ForestBuilder.TestSaveName", "");
            if (testName.Length > 0)
                return Path.Combine(Application.persistentDataPath, testName);
#endif
            return Path.Combine(Application.persistentDataPath, "active-run.json");
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        launchPending = false;
        resumeData = null;
    }

    public static void PrepareLaunch(int seed, RunSaveData snapshot = null, int generation = RunSeed.LatestGenerationVersion, int biomeMask = 0)
    {
        RunSeed.Begin(seed, snapshot?.generation ?? generation, snapshot?.biomeMask ?? biomeMask);
        resumeData = snapshot;
        launchPending = true;
    }

    public static bool ConsumeLaunch(out RunSaveData snapshot)
    {
        snapshot = resumeData;
        bool pending = launchPending;
        Reset();
        return pending;
    }

    public static RunSaveData Load()
    {
        try
        {
            if (!File.Exists(SavePath))
                return null;

            RunSaveData data = JsonUtility.FromJson<RunSaveData>(File.ReadAllText(SavePath));
            if (data == null || data.completed || data.format < 1 || data.format > FormatVersion ||
                data.generation < 1 || data.generation > RunSeed.LatestGenerationVersion || data.coins < 0 ||
                !RunSeed.ValidPool(data.generation, data.biomeMask) ||
                data.pendingPayout < 0 || data.pendingPayout > int.MaxValue ||
                data.saleBonusRemainder < 0 || data.saleBonusRemainder >= 100 ||
                data.elapsedSeconds < 0 || !double.IsFinite(data.elapsedSeconds) ||
                !float.IsFinite(data.position.x) || !float.IsFinite(data.position.y) ||
                !float.IsFinite(data.position.z) || !float.IsFinite(data.facing) ||
                data.inventory == null || data.upgrades == null || data.unlocks == null ||
                (data.format >= 2 && (data.expansions == null || data.rerolledOffers == null ||
                    data.availableRerolls < 0)) ||
                (data.format >= 3 && (data.harvestedNodes == null || data.groundPieces == null)))
                return null;

            return data;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Debug.LogWarning($"Could not read the local run save: {exception.Message}");
            return null;
        }
    }

    public static bool Write(RunSaveData data)
    {
        try
        {
            data.format = FormatVersion;
            data.generation = RunSeed.GenerationVersion;
            data.biomeMask = RunSeed.BiomeMask;
            string path = SavePath;
            string temp = path + ".tmp";
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(temp, JsonUtility.ToJson(data));
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"Could not write the local run save: {exception.Message}");
            return false;
        }
    }
}
