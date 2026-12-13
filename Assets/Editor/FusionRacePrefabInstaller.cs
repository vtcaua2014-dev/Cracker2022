using System.IO;
using Fusion;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class FusionRacePrefabInstaller
{
    private const string FolderPath = "Assets/Resources/FusionMultiplayer";
    private const string PrefabPath = FolderPath + "/FusionRacePlayer.prefab";
    private static bool _isCreating;

    static FusionRacePrefabInstaller()
    {
        EditorApplication.delayCall += EnsurePrefabExists;
    }

    [MenuItem("Tools/Cracker2022/Regenerate Fusion Race Player Prefab")]
    private static void RegeneratePrefab()
    {
        CreatePrefab();
    }

    private static void EnsurePrefabExists()
    {
        if (_isCreating || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            return;
        }

        if (File.Exists(PrefabPath))
        {
            return;
        }

        CreatePrefab();
    }

    private static void CreatePrefab()
    {
        if (_isCreating)
        {
            return;
        }

        _isCreating = true;
        try
        {
            Directory.CreateDirectory(FolderPath);
            GameObject playerObject = new GameObject("FusionRacePlayer");
            playerObject.AddComponent<NetworkObject>();
            playerObject.AddComponent<FusionRacePlayerState>();

            PrefabUtility.SaveAsPrefabAsset(playerObject, PrefabPath);
            Object.DestroyImmediate(playerObject);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Photon Fusion: prefab de estado do corredor criado em " + PrefabPath);
        }
        finally
        {
            _isCreating = false;
        }
    }
}
