using System.IO;
using Fusion;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class FusionRacePrefabInstaller
{
    private const string FolderPath = "Assets/Resources/FusionMultiplayer";
    private const string PrefabPath = FolderPath + "/FusionRacePlayer.prefab";
    private const string CharacterModelPath = "Assets/GameObject/Character Model.prefab";
    private static bool _isCreating;

    static FusionRacePrefabInstaller()
    {
        EditorApplication.delayCall += EnsurePrefabExists;
    }

    [MenuItem("Tools/Cracker2022/Regenerate Fusion Race Player Prefab")]
    private static void RegeneratePrefab()
    {
        CreateOrAdaptPrefab();
    }

    private static void EnsurePrefabExists()
    {
        if (_isCreating || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            return;
        }

        CreateOrAdaptPrefab();
    }

    private static void CreateOrAdaptPrefab()
    {
        if (_isCreating)
        {
            return;
        }

        _isCreating = true;
        GameObject prefabContents = null;
        bool loadedContents = false;
        try
        {
            Directory.CreateDirectory(FolderPath);
            if (File.Exists(PrefabPath))
            {
                prefabContents = PrefabUtility.LoadPrefabContents(PrefabPath);
                loadedContents = true;
            }
            else
            {
                prefabContents = new GameObject("FusionRacePlayer");
            }

            if (prefabContents.GetComponent<NetworkObject>() == null)
            {
                prefabContents.AddComponent<NetworkObject>();
            }
            if (prefabContents.GetComponent<FusionRacePlayerState>() == null)
            {
                prefabContents.AddComponent<FusionRacePlayerState>();
            }
            if (prefabContents.GetComponent<NetworkTransform>() == null)
            {
                prefabContents.AddComponent<NetworkTransform>();
            }

            CapsuleCollider avatarCollider = prefabContents.GetComponent<CapsuleCollider>();
            if (avatarCollider == null)
            {
                avatarCollider = prefabContents.AddComponent<CapsuleCollider>();
            }
            avatarCollider.isTrigger = true;
            avatarCollider.direction = 1;
            avatarCollider.center = new Vector3(0f, 1f, 0f);
            avatarCollider.radius = 0.6f;
            avatarCollider.height = 2f;

            EnsureCharacterVisual(prefabContents.transform);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(prefabContents, PrefabPath);
            bool needsPrefabTableRebuild = false;
            if (savedPrefab != null)
            {
                string[] labels = AssetDatabase.GetLabels(savedPrefab);
                bool hasFusionPrefabLabel = false;
                foreach (string label in labels)
                {
                    if (label == "FusionPrefab")
                    {
                        hasFusionPrefabLabel = true;
                        break;
                    }
                }
                needsPrefabTableRebuild = !hasFusionPrefabLabel;
            }

            if (!loadedContents)
            {
                Object.DestroyImmediate(prefabContents);
            }
            else
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (needsPrefabTableRebuild)
            {
                // Fusion's official rebuild labels NetworkObject prefabs and imports the .fusion prefab table.
                Fusion.Editor.NetworkProjectConfigUtilities.RebuildPrefabTable();
            }
            Debug.Log("Photon Fusion: prefab do corredor criado/adaptado sem substituir seu GUID em " + PrefabPath +
                      (savedPrefab != null ? " e registrado na tabela de prefabs." : "; verifique o resultado no Unity Editor."));
        }
        catch (System.Exception exception)
        {
            if (loadedContents && prefabContents != null)
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }
            else if (prefabContents != null)
            {
                Object.DestroyImmediate(prefabContents);
            }
            Debug.LogError("Photon Fusion: não foi possível preparar o prefab do corredor: " + exception);
        }
        finally
        {
            _isCreating = false;
        }
    }

    private static void EnsureCharacterVisual(Transform prefabRoot)
    {
        Transform existingVisual = prefabRoot.Find("Character Model");
        if (existingVisual != null)
        {
            return;
        }

        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterModelPath);
        if (modelPrefab == null)
        {
            Debug.LogWarning("Photon Fusion: não foi localizado '" + CharacterModelPath + "'; o avatar remoto usará apenas o collider.");
            return;
        }

        GameObject visual = PrefabUtility.InstantiatePrefab(modelPrefab) as GameObject;
        if (visual == null)
        {
            Debug.LogWarning("Photon Fusion: não foi possível instanciar o modelo visual; o avatar remoto usará apenas o collider.");
            return;
        }

        visual.name = "Character Model";
        visual.transform.SetParent(prefabRoot, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
    }
}
