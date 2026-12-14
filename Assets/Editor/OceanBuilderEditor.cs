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

        // GameManager (singleton)
        var gmGO = new GameObject("GameManager");
        gmGO.transform.SetParent(root.transform);
        gmGO.AddComponent<GameManager>();

        // Beach
        var beach = GameObject.CreatePrimitive(PrimitiveType.Plane);
        beach.name = "Beach";
        beach.transform.SetParent(root.transform);
        beach.transform.position = Vector3.zero;
        beach.transform.localScale = new Vector3(6f, 1f, 6f);
        OceanBuilder.SetColor(beach.GetComponent<Renderer>(), new Color(0.94f, 0.88f, 0.6f));

        // Ocean
        var ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ocean.name = "Ocean";
        ocean.transform.SetParent(root.transform);
        ocean.transform.position = new Vector3(0f, -0.2f, 18f);
        ocean.transform.localScale = new Vector3(9f, 1f, 9f);
        OceanBuilder.SetColor(ocean.GetComponent<Renderer>(), new Color(0.1f, 0.45f, 0.6f));

        // Player (robot)
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.SetParent(root.transform);
        player.transform.position = new Vector3(0f, 1f, -5f);
        player.transform.localScale = new Vector3(1f, 1.8f, 1f);
        player.tag = "Player";
        player.AddComponent<CharacterController>();
        var pc = player.AddComponent<PlayerController>();

        // Robot visuals + pickup hand (shared with the runtime builder)
        var hand = OceanBuilder.BuildRobot(player.transform);
        pc.hand = hand;
        pc.holdOffset = new Vector3(0, 0, 0.15f);

        // Camera
        var mainCam = GameObject.Find("Main Camera");
        if (mainCam == null)
        {
            mainCam = new GameObject("Main Camera");
            mainCam.transform.SetParent(root.transform);
        }
        mainCam.transform.position = new Vector3(0f, 3f, -8f);
        mainCam.transform.rotation = Quaternion.identity;
        var camScript = mainCam.AddComponent<ThirdPersonCamera>();
        camScript.target = player.transform;
        camScript.distance = 8f;
        camScript.height = 3f;

        // Recycling Bins (Blue for Plastic, Green for Paper, Yellow for Metal)
        Color blueBin = new Color(0.15f, 0.4f, 0.9f);
        Color greenBin = new Color(0.2f, 0.7f, 0.25f);
        Color yellowBin = new Color(0.95f, 0.8f, 0.15f);
        OceanBuilder.BuildBin(root.transform, WasteType.Plastic, "Blue Bin (Plastic)", blueBin, new Vector3(18f, 0, 18f));
        OceanBuilder.BuildBin(root.transform, WasteType.Paper, "Green Bin (Paper)", greenBin, new Vector3(16f, 0, 18f));
        OceanBuilder.BuildBin(root.transform, WasteType.Metal, "Yellow Bin (Metal)", yellowBin, new Vector3(14f, 0, 18f));

        // Crafting Station (Reuse: Plastic→Plant Pot, Paper→Recycled Paper, Metal→Metal Container)
        OceanBuilder.BuildCraftingStation(root.transform, new Vector3(-18f, 0, 24f));

        // Obstacles & beach decor (rocks, coral hurt you; grass/shells/starfish/driftwood decorate)
        OceanBuilder.BuildDecor(root.transform, 10, new Vector2(60f, 60f));

        // Tropical island look (palms, lighthouse, fence, clouds, poles) + sun/sky
        OceanBuilder.BuildTropicalIsland(root.transform, new Vector2(60f, 60f));
        OceanBuilder.BuildSun(root.transform);

        // 15 Mixed Trash Items (plastic bottles, crumpled paper, metal cans)
        for (int i = 0; i < 15; i++)
        {
            var trash = OceanBuilder.BuildTrash(root.transform, i);
            trash.transform.position = new Vector3(
                Random.Range(-26f, 26f), 0f, Random.Range(-26f, 26f));
        }

        if (GameManager.instance != null)
        {
            GameManager.instance.bottlesRemaining = 15;
            GameManager.instance.totalTrash = 15;
        }

        // HUD
        var hudGO = new GameObject("HUD");
        hudGO.transform.SetParent(root.transform);
        hudGO.AddComponent<HUD>();

        // Main Menu
        var menuGO = new GameObject("MainMenu");
        menuGO.transform.SetParent(root.transform);
        menuGO.AddComponent<MainMenu>();

        Debug.Log("Ocean Saver hierarchy built! Select OceanRoot in the Hierarchy.");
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