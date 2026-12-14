using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class OceanBuilderEditor
{
    [MenuItem("Tools/Ocean Saver/Build Hierarchy", false, 1)]
    public static void CreateHierarchy()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded)
        {
            Debug.LogError("No active scene. Open Assets/Scenes/SampleScene.unity first.");
            return;
        }

        RegisterTags();

        // Remove any previously built OceanRoot
        var existingRoot = GameObject.Find("OceanRoot");
        if (existingRoot != null)
            GameObject.DestroyImmediate(existingRoot);

        var root = new GameObject("OceanRoot");

        // The single source of truth: build the whole world (beach, ocean, player,
        // bins, crafting, decor, island, sun, trash, GameManager, HUD, menu).
        // Same code + same seed as Play mode, so the baked scene always matches.
        OceanBuilder.BuildWorld(root.transform, new Vector2(60, 60), 15, 10);

        Debug.Log("Ocean Saver hierarchy built (unified BuildWorld v2 - no material leaks)! Select OceanRoot in the Hierarchy.");
    }

    static void RegisterTags()
    {
        var tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        var tagManager = new SerializedObject(tagManagerAsset);
        var tags = tagManager.FindProperty("tags");

        string[] requiredTags = { "Player", "Bottle", "RecyclingBin" };
        foreach (var tag in requiredTags)
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }
        }

        tagManager.ApplyModifiedProperties();
    }
}