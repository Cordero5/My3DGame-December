using UnityEngine;

// The single source of truth for the Ocean Saver world.
//
// BuildWorld() is the ONE builder. It is called by:
//   - the editor "Build Hierarchy" tool (bakes the scene), and
//   - OceanBuilder.Start() (builds at Play time from an empty scene).
// Both go through the same code + the same seeded RNG, so the baked scene
// and Play mode are always identical.
public class OceanBuilder : MonoBehaviour
{
    // Deterministic layout RNG: seeded identically in the editor tool and at
    // Play time, so every build places the same items in the same spots.
    static readonly int LayoutSeed = 20261210;
    static System.Random layoutRng;
    public static void ResetLayoutRng() => layoutRng = new System.Random(LayoutSeed);
    public static float RRange(float min, float max) =>
        (float)(min + (max - min) * layoutRng.NextDouble());

    void Start()
    {
        // If the scene is already baked by the editor tool (GameManager exists),
        // don't build a second, duplicated world under this object.
        if (FindAnyObjectByType<GameManager>() != null) return;

        BuildWorld(transform, new Vector2(60, 60), 15, 10);
    }

    // The one place the whole world is assembled.
    public static void BuildWorld(Transform root, Vector2 beachSize, int trashCount, int obstacleCount)
    {
        ResetLayoutRng();
        BuildBeach(root, beachSize);
        BuildOcean(root, beachSize);
        GameObject player = SpawnPlayer(root);
        SetupCamera(root, player);
        BuildBins(root);
        BuildCraftingStation(root, new Vector3(-18, 0, 24));
        BuildDecor(root, obstacleCount, beachSize);
        BuildTropicalIsland(root, beachSize);
        BuildSun(root);
        SpawnTrash(root, trashCount, beachSize);
        EnsureGameManager(root, trashCount);
        BuildHudAndMenu(root);
    }

    static void BuildBeach(Transform root, Vector2 b)
    {
        GameObject beach = GameObject.CreatePrimitive(PrimitiveType.Plane);
        beach.name = "Beach";
        beach.transform.SetParent(root, false);
        beach.transform.localScale = new Vector3(b.x / 10f, 1, b.y / 10f);
        beach.transform.position = Vector3.zero;
        SetColor(beach.GetComponent<Renderer>(), new Color(0.94f, 0.88f, 0.6f)); // sand

        // A lighter wet-sand strip toward the water for depth.
        GameObject wet = GameObject.CreatePrimitive(PrimitiveType.Plane);
        wet.name = "WetSand";
        wet.transform.SetParent(root, false);
        wet.transform.localScale = new Vector3(b.x / 10f, 1, b.y / 10f);
        wet.transform.position = new Vector3(0, 0.01f, -1f);
        SetColor(wet.GetComponent<Renderer>(), new Color(0.82f, 0.74f, 0.52f));
    }

    static void BuildOcean(Transform root, Vector2 b)
    {
        GameObject ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ocean.name = "Ocean";
        ocean.transform.SetParent(root, false);
        ocean.transform.localScale = new Vector3(b.x * 1.5f / 10f, 1, b.y * 1.5f / 10f);
        ocean.transform.position = new Vector3(0, -0.2f, b.y * 0.3f);
        SetColor(ocean.GetComponent<Renderer>(), new Color(0.1f, 0.45f, 0.6f)); // ocean blue

        // Shallow-water band right at the shoreline (lighter blue).
        GameObject shallow = GameObject.CreatePrimitive(PrimitiveType.Plane);
        shallow.name = "ShallowWater";
        shallow.transform.SetParent(root, false);
        shallow.transform.localScale = new Vector3(b.x / 10f, 1, 3f);
        shallow.transform.position = new Vector3(0, -0.05f, b.y * 0.5f - 2f);
        SetColor(shallow.GetComponent<Renderer>(), new Color(0.35f, 0.7f, 0.8f));
    }

    static GameObject SpawnPlayer(Transform root)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.SetParent(root, false);
        player.transform.position = new Vector3(0, 1, -5);
        player.transform.localScale = new Vector3(1, 1.8f, 1);
        player.tag = "Player";
        if (player.GetComponent<CharacterController>() == null)
            player.AddComponent<CharacterController>();
        var pc = player.AddComponent<PlayerController>();
        // Robot visuals + pickup hand (shared builder).
        pc.hand = BuildRobot(player.transform);
        pc.holdOffset = new Vector3(0, 0, 0.15f);
        return player;
    }

    static void SetupCamera(Transform root, GameObject player)
    {
        GameObject camGO = GameObject.Find("Main Camera");
        if (camGO == null)
        {
            camGO = new GameObject("Main Camera");
            camGO.transform.SetParent(root, false);
        }
        camGO.transform.position = new Vector3(0, 3, -8);
        camGO.transform.rotation = Quaternion.identity;
        var cam = camGO.GetComponent<ThirdPersonCamera>();
        if (cam == null) cam = camGO.AddComponent<ThirdPersonCamera>();
        cam.target = player.transform;
        cam.distance = 8f;
        cam.height = 3f;
    }

    static void BuildBins(Transform root)
    {
        BuildBin(root, WasteType.Plastic, "Blue Bin (Plastic)", new Color(0.15f, 0.4f, 0.9f), new Vector3(18, 0, 18));
        BuildBin(root, WasteType.Paper, "Green Bin (Paper)", new Color(0.2f, 0.7f, 0.25f), new Vector3(16, 0, 18));
        BuildBin(root, WasteType.Metal, "Yellow Bin (Metal)", new Color(0.95f, 0.8f, 0.15f), new Vector3(14, 0, 18));
    }

    static void EnsureGameManager(Transform root, int trashCount)
    {
        var gm = GameManager.instance;
        if (gm == null)
        {
            var go = new GameObject("GameManager");
            go.transform.SetParent(root, false);
            gm = go.AddComponent<GameManager>();
        }
        gm.totalTrash = trashCount;
        gm.bottlesRemaining = trashCount;
    }

    static void BuildHudAndMenu(Transform root)
    {
        var hudGO = new GameObject("HUD");
        hudGO.transform.SetParent(root, false);
        hudGO.AddComponent<HUD>();

        var menuGO = new GameObject("MainMenu");
        menuGO.transform.SetParent(root, false);
        menuGO.AddComponent<MainMenu>();
    }

    // ----- Shared primitive builders -----

    static void KillCollider(GameObject g)
    {
        var c = g.GetComponent<Collider>();
        if (c == null) return;
        if (Application.isPlaying) Destroy(c);
        else UnityEngine.Object.DestroyImmediate(c);
    }

    // Assigns a colored material without touching the .material getter, which
    // auto-instantiates a per-object copy and leaks materials in edit mode.
    public static void SetColor(Renderer renderer, Color color)
    {
        var mat = new Material(renderer.sharedMaterial);
        mat.color = color;
        renderer.sharedMaterial = mat;
    }

    static GameObject Part(string name, PrimitiveType type, Transform parent,
        Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        KillCollider(go);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        SetColor(go.GetComponent<Renderer>(), color);
        return go;
    }

    static Color Shade(Color c, float amt) =>
        new Color(Mathf.Clamp01(c.r + amt), Mathf.Clamp01(c.g + amt), Mathf.Clamp01(c.b + amt));

    // Builds the little robot. Hides the capsule and returns the pickup hand transform.
    public static Transform BuildRobot(Transform root)
    {
        var visual = new GameObject("Robot");
        visual.transform.SetParent(root, false);
        var cap = root.GetComponent<Renderer>();
        if (cap != null) cap.enabled = false;

        Color white = new Color(0.92f, 0.93f, 0.96f);
        Color dark = new Color(0.30f, 0.33f, 0.40f);
        Color cyan = new Color(0.15f, 0.7f, 0.85f);
        Color eye = new Color(0.25f, 0.9f, 1f);

        Part("LeftLeg", PrimitiveType.Capsule, visual.transform, new Vector3(-0.2f, -0.9f, 0), new Vector3(0.26f, 0.8f, 0.26f), dark);
        Part("RightLeg", PrimitiveType.Capsule, visual.transform, new Vector3(0.2f, -0.9f, 0), new Vector3(0.26f, 0.8f, 0.26f), dark);
        Part("LeftFoot", PrimitiveType.Cube, visual.transform, new Vector3(-0.2f, -1.32f, 0.08f), new Vector3(0.3f, 0.16f, 0.5f), dark);
        Part("RightFoot", PrimitiveType.Cube, visual.transform, new Vector3(0.2f, -1.32f, 0.08f), new Vector3(0.3f, 0.16f, 0.5f), dark);
        // Upper body pivots at the waist so the robot can bend forward to grab
        // trash while its legs stay planted. When un-rotated the part world
        // positions are identical to building them directly under the robot.
        var upper = new GameObject("UpperBody");
        upper.transform.SetParent(visual.transform, false);
        upper.transform.localPosition = new Vector3(0, -0.35f, 0);

        Part("Torso", PrimitiveType.Cube, upper.transform, new Vector3(0, 0.20f, 0), new Vector3(0.5f, 0.55f, 0.4f), white);
        Part("ChestPanel", PrimitiveType.Cube, upper.transform, new Vector3(0, 0.30f, 0.2f), new Vector3(0.3f, 0.3f, 0.05f), cyan);
        Part("BellyLight", PrimitiveType.Sphere, upper.transform, new Vector3(0, 0.03f, 0.2f), new Vector3(0.12f, 0.12f, 0.12f), eye);
        Part("LeftShoulder", PrimitiveType.Sphere, upper.transform, new Vector3(-0.32f, 0.47f, 0), new Vector3(0.18f, 0.18f, 0.18f), dark);
        Part("RightShoulder", PrimitiveType.Sphere, upper.transform, new Vector3(0.32f, 0.47f, 0), new Vector3(0.18f, 0.18f, 0.18f), dark);
        Part("LeftArm", PrimitiveType.Capsule, upper.transform, new Vector3(-0.42f, 0.23f, 0), new Vector3(0.16f, 0.5f, 0.16f), dark);
        Part("RightArm", PrimitiveType.Capsule, upper.transform, new Vector3(0.42f, 0.23f, 0), new Vector3(0.16f, 0.5f, 0.16f), dark);
        Part("LeftHand", PrimitiveType.Sphere, upper.transform, new Vector3(-0.44f, -0.01f, 0.08f), new Vector3(0.16f, 0.16f, 0.2f), white);
        Part("RightHandMesh", PrimitiveType.Sphere, upper.transform, new Vector3(0.44f, -0.01f, 0.08f), new Vector3(0.16f, 0.16f, 0.2f), white);
        Part("Neck", PrimitiveType.Cylinder, upper.transform, new Vector3(0, 0.55f, 0), new Vector3(0.2f, 0.12f, 0.2f), dark);
        Part("Head", PrimitiveType.Cube, upper.transform, new Vector3(0, 0.75f, 0), new Vector3(0.44f, 0.4f, 0.4f), white);
        Part("Screen", PrimitiveType.Cube, upper.transform, new Vector3(0, 0.75f, 0.2f), new Vector3(0.34f, 0.22f, 0.04f), dark);
        Part("EyeL", PrimitiveType.Sphere, upper.transform, new Vector3(-0.08f, 0.78f, 0.24f), new Vector3(0.09f, 0.09f, 0.09f), eye);
        Part("EyeR", PrimitiveType.Sphere, upper.transform, new Vector3(0.08f, 0.78f, 0.24f), new Vector3(0.09f, 0.09f, 0.09f), eye);
        Part("Antenna", PrimitiveType.Cylinder, upper.transform, new Vector3(0, 1.07f, 0), new Vector3(0.04f, 0.24f, 0.04f), dark);
        Part("AntennaTip", PrimitiveType.Sphere, upper.transform, new Vector3(0, 1.21f, 0), new Vector3(0.09f, 0.09f, 0.09f), eye);
        Part("EarL", PrimitiveType.Cylinder, upper.transform, new Vector3(-0.23f, 0.75f, 0), new Vector3(0.06f, 0.16f, 0.12f), dark);
        Part("EarR", PrimitiveType.Cylinder, upper.transform, new Vector3(0.23f, 0.75f, 0), new Vector3(0.06f, 0.16f, 0.12f), dark);

        var handGO = new GameObject("RightHand");
        handGO.transform.SetParent(upper.transform, false);
        handGO.transform.localPosition = new Vector3(0.44f, -0.01f, 0.14f);
        return handGO.transform;
    }

    // Spawns `count` mixed trash items across the beach using the seeded layout
    // RNG, so the editor build and Play mode place them identically.
    public static void SpawnTrash(Transform parent, int count, Vector2 area)
    {
        for (int i = 0; i < count; i++)
        {
            var trash = BuildTrash(parent, i);
            trash.transform.position = new Vector3(
                RRange(-area.x / 2f, area.x / 2f), 0f,
                RRange(-area.y / 2f, area.y / 2f));
        }
    }

    // One distinct item per waste type: plastic bottle, crumpled paper, metal can.
    public static GameObject BuildTrash(Transform parent, int i)
    {
        WasteType t = (WasteType)(i % 3);
        var go = new GameObject(t + " Trash");
        go.transform.SetParent(parent, false);
        go.tag = "Bottle";

        var bs = go.AddComponent<Bottle>();
        bs.wasteType = t;
        var col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.6f, 0.7f, 0.6f);
        col.center = new Vector3(0, 0.35f, 0);

        Color blue = new Color(0.45f, 0.72f, 0.95f);
        Color capBlue = new Color(0.2f, 0.45f, 0.9f);
        Color paper = new Color(0.85f, 0.95f, 0.8f);
        Color mint = new Color(0.6f, 0.85f, 0.7f);
        Color silver = new Color(0.8f, 0.82f, 0.86f);
        Color silverTop = new Color(0.92f, 0.94f, 0.97f);
        Color gold = new Color(0.95f, 0.78f, 0.2f);

        switch (t)
        {
            case WasteType.Plastic:
                Part("Body", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.3f, 0), new Vector3(0.16f, 0.5f, 0.16f), blue);
                Part("Label", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.26f, 0), new Vector3(0.17f, 0.14f, 0.17f), new Color(0.95f, 0.95f, 0.95f));
                Part("Neck", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.56f, 0), new Vector3(0.08f, 0.06f, 0.08f), capBlue);
                Part("Cap", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.6f, 0), new Vector3(0.14f, 0.08f, 0.14f), capBlue);
                break;
            case WasteType.Paper:
                var cr1 = Part("Crumple", PrimitiveType.Cube, go.transform, new Vector3(0, 0.3f, 0), new Vector3(0.34f, 0.24f, 0.38f), paper);
                cr1.transform.localEulerAngles = new Vector3(10f, 25f, -8f);
                var cr2 = Part("Crumple2", PrimitiveType.Cube, go.transform, new Vector3(0.08f, 0.34f, 0.05f), new Vector3(0.2f, 0.18f, 0.24f), mint);
                cr2.transform.localEulerAngles = new Vector3(-15f, 40f, 20f);
                break;
            case WasteType.Metal:
                Part("Can", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.32f, 0), new Vector3(0.22f, 0.42f, 0.22f), silver);
                Part("CanBand", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.32f, 0), new Vector3(0.235f, 0.12f, 0.235f), gold);
                Part("CanTop", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.56f, 0), new Vector3(0.2f, 0.04f, 0.2f), silverTop);
                Part("Tab", PrimitiveType.Cube, go.transform, new Vector3(0.05f, 0.58f, 0), new Vector3(0.09f, 0.03f, 0.05f), gold);
                break;
        }
        return go;
    }

    // A bin with a rim, a dark opening, a label stripe and little feet.
    public static void BuildBin(Transform parent, WasteType type, string name, Color color, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, 0f, pos.z);

        Part("Body", PrimitiveType.Cube, go.transform, new Vector3(0, 0.55f, 0), new Vector3(1.4f, 1.1f, 1.4f), color);
        Part("Rim", PrimitiveType.Cube, go.transform, new Vector3(0, 1.12f, 0), new Vector3(1.5f, 0.14f, 1.5f), Shade(color, -0.15f));
        Part("Opening", PrimitiveType.Cube, go.transform, new Vector3(0, 1.06f, 0), new Vector3(1.1f, 0.1f, 1.1f), new Color(0.05f, 0.05f, 0.08f));
        Part("Stripe", PrimitiveType.Cube, go.transform, new Vector3(0, 0.55f, 0.72f), new Vector3(0.9f, 0.35f, 0.05f), new Color(1f, 1f, 1f, 0.85f));
        Part("FootL", PrimitiveType.Cube, go.transform, new Vector3(-0.5f, 0.05f, -0.5f), new Vector3(0.3f, 0.1f, 0.3f), Shade(color, -0.2f));
        Part("FootR", PrimitiveType.Cube, go.transform, new Vector3(0.5f, 0.05f, 0.5f), new Vector3(0.3f, 0.1f, 0.3f), Shade(color, -0.2f));

        var tc = go.AddComponent<BoxCollider>();
        tc.isTrigger = true;
        tc.size = new Vector3(1.8f, 1.4f, 1.8f);
        tc.center = new Vector3(0, 0.7f, 0);
        var rb = go.AddComponent<RecyclingBin>();
        rb.acceptedWasteType = type;
    }

    // A wooden workbench with a glowing "reuse" light and a sign.
    public static void BuildCraftingStation(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Crafting Station");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, 0f, pos.z);

        Part("Base", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.25f, 0), new Vector3(2f, 0.5f, 2f), new Color(0.5f, 0.32f, 0.16f));
        Part("Top", PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.6f, 0), new Vector3(1.7f, 0.2f, 1.7f), new Color(0.65f, 0.45f, 0.25f));
        Part("ReuseLight", PrimitiveType.Sphere, go.transform, new Vector3(0, 0.85f, 0), new Vector3(0.25f, 0.25f, 0.25f), new Color(0.2f, 0.85f, 0.6f));
        Part("SignPost", PrimitiveType.Cube, go.transform, new Vector3(0.8f, 1.2f, 0.8f), new Vector3(0.1f, 1.6f, 0.1f), new Color(0.5f, 0.32f, 0.16f));
        Part("SignPanel", PrimitiveType.Cube, go.transform, new Vector3(0.8f, 1.9f, 0.8f), new Vector3(0.9f, 0.5f, 0.06f), new Color(0.95f, 0.9f, 0.7f));

        var tc = go.AddComponent<BoxCollider>();
        tc.isTrigger = true;
        tc.size = new Vector3(2.6f, 2.2f, 2.6f);
        tc.center = new Vector3(0, 1.1f, 0);
        go.AddComponent<CraftingStation>();
    }

    // Rocks + coral (hurt the player) and beach decor: grass, shells, starfish, driftwood.
    public static void BuildDecor(Transform parent, int count, Vector2 area)
    {
        // Rocks (solid, hurt)
        for (int i = 0; i < count; i++)
        {
            var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "Rock";
            rock.transform.SetParent(parent, false);
            float s = RRange(0.8f, 1.6f);
            rock.transform.localScale = new Vector3(s, s * 0.7f, s);
            rock.transform.position = new Vector3(
                RRange(-area.x / 2f + 3f, area.x / 2f - 3f),
                0.3f,
                RRange(-area.y / 2f + 3f, area.y / 2f - 3f));
            SetColor(rock.GetComponent<Renderer>(), new Color(0.45f, 0.45f, 0.5f));
            rock.AddComponent<Obstacle>();
        }

        // Coral (solid, hurt) - cylinder with a rounded tip
        for (int i = 0; i < count; i++)
        {
            var coral = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coral.name = "Coral";
            coral.transform.SetParent(parent, false);
            coral.transform.localScale = new Vector3(0.5f, 1.6f, 0.5f);
            coral.transform.position = new Vector3(
                RRange(-area.x / 2f + 3f, area.x / 2f - 3f),
                0.8f,
                RRange(-area.y / 2f + 3f, area.y / 2f - 3f));
            Color coralColor = i % 2 == 0 ? new Color(1f, 0.45f, 0.6f) : new Color(1f, 0.6f, 0.25f);
            SetColor(coral.GetComponent<Renderer>(), coralColor);
            Part("CoralTip", PrimitiveType.Sphere, coral.transform, new Vector3(0, 0.8f, 0), new Vector3(0.4f, 0.4f, 0.4f), coralColor);
            coral.AddComponent<Obstacle>();
        }

        // Beach grass (decor, no collider) - thin green blades
        for (int i = 0; i < count * 2; i++)
        {
            var grass = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            grass.name = "BeachGrass";
            grass.transform.SetParent(parent, false);
            grass.transform.localScale = new Vector3(0.12f, RRange(1.2f, 2.2f), 0.12f);
            grass.transform.position = new Vector3(
                RRange(-area.x / 2f, area.x / 2f),
                0.8f,
                RRange(-area.y / 2f, area.y / 2f));
            SetColor(grass.GetComponent<Renderer>(), new Color(0.2f, 0.6f, 0.25f));
            KillCollider(grass);
        }

        // Shells (decor) - small flattened spheres
        for (int i = 0; i < count; i++)
        {
            Color shellColor = i % 2 == 0 ? new Color(0.95f, 0.9f, 0.85f) : new Color(0.95f, 0.7f, 0.75f);
            Part("Shell", PrimitiveType.Sphere, parent, new Vector3(
                RRange(-area.x / 2f, area.x / 2f), 0.06f, RRange(-area.y / 2f, area.y / 2f)),
                new Vector3(0.3f, 0.12f, 0.3f), shellColor);
        }

        // Starfish (decor) - a small flattened cross
        for (int i = 0; i < 5; i++)
        {
            var star = new GameObject("Starfish");
            star.transform.SetParent(parent, false);
            star.transform.position = new Vector3(
                RRange(-area.x / 2f, area.x / 2f), 0.04f, RRange(-area.y / 2f, area.y / 2f));
            var sColor = new Color(0.95f, 0.5f, 0.25f);
            Part("Arm1", PrimitiveType.Cube, star.transform, Vector3.zero, new Vector3(0.5f, 0.06f, 0.12f), sColor);
            var a2 = Part("Arm2", PrimitiveType.Cube, star.transform, Vector3.zero, new Vector3(0.12f, 0.06f, 0.5f), sColor);
            a2.transform.localEulerAngles = new Vector3(0, 90f, 0);
        }

        // Driftwood (decor) - fallen logs
        for (int i = 0; i < count; i++)
        {
            var log = Part("Driftwood", PrimitiveType.Capsule, parent, new Vector3(
                RRange(-area.x / 2f, area.x / 2f), 0.1f, RRange(-area.y / 2f, area.y / 2f)),
                new Vector3(0.3f, 1.4f, 0.3f), new Color(0.45f, 0.3f, 0.18f));
            log.transform.localEulerAngles = new Vector3(0, RRange(0f, 360f), 90f);
        }
    }

    // ----- Tropical island look (shared by the editor tool and runtime) -----

    public static void BuildTropicalIsland(Transform parent, Vector2 area)
    {
        Color sandWood = new Color(0.55f, 0.4f, 0.2f);
        Color trunk = new Color(0.55f, 0.42f, 0.22f);
        Color leaf = new Color(0.15f, 0.6f, 0.25f);
        Color leafLight = new Color(0.35f, 0.75f, 0.3f);

        // Palm trees
        Vector3[] palmSpots =
        {
            new Vector3(-10f, 0, 13f), new Vector3(5f, 0, 11f), new Vector3(15f, 0, 6f),
            new Vector3(-20f, 0, 8f), new Vector3(12f, 0, -8f)
        };
        foreach (var p in palmSpots)
        {
            var palm = new GameObject("PalmTree");
            palm.transform.SetParent(parent, false);
            palm.transform.position = p;
            palm.transform.localEulerAngles = new Vector3(0, RRange(0f, 360f), 0);
            Part("Trunk", PrimitiveType.Cylinder, palm.transform, new Vector3(0, 1.7f, 0), new Vector3(0.3f, 3.4f, 0.3f), trunk);
            Part("TrunkTop", PrimitiveType.Cylinder, palm.transform, new Vector3(0.12f, 3.6f, 0), new Vector3(0.24f, 1.2f, 0.24f), trunk);
            for (int f = 0; f < 6; f++)
            {
                var frond = Part(f % 2 == 0 ? "Leaf" : "LeafL", PrimitiveType.Cube, palm.transform,
                    new Vector3(0.12f, 4.1f, 0), new Vector3(2.2f, 0.08f, 0.6f), f % 2 == 0 ? leaf : leafLight);
                frond.transform.localEulerAngles = new Vector3(f % 2 == 0 ? -18f : 12f, f * 60f, 0);
            }
            Part("Coconut", PrimitiveType.Sphere, palm.transform, new Vector3(0.12f, 3.95f, 0.25f), new Vector3(0.22f, 0.22f, 0.22f), new Color(0.45f, 0.3f, 0.15f));
            Part("Coconut2", PrimitiveType.Sphere, palm.transform, new Vector3(0.3f, 3.9f, 0.1f), new Vector3(0.18f, 0.18f, 0.18f), new Color(0.45f, 0.3f, 0.15f));
        }

        // Lighthouse on a rocky islet (left side)
        var lighthouse = new GameObject("Lighthouse");
        lighthouse.transform.SetParent(parent, false);
        lighthouse.transform.position = new Vector3(-36f, 0f, 26f);
        Part("Islet", PrimitiveType.Sphere, lighthouse.transform, new Vector3(0, -0.4f, 0), new Vector3(14f, 6f, 11f), new Color(0.45f, 0.45f, 0.5f));
        Part("IsletGrass", PrimitiveType.Sphere, lighthouse.transform, new Vector3(0, 0.6f, 0), new Vector3(10f, 3f, 8f), new Color(0.25f, 0.55f, 0.3f));
        Part("Tower", PrimitiveType.Cylinder, lighthouse.transform, new Vector3(0, 3.6f, 0), new Vector3(1.4f, 4f, 1.4f), Color.white);
        Part("TowerBand", PrimitiveType.Cylinder, lighthouse.transform, new Vector3(0, 4.6f, 0), new Vector3(1.5f, 1f, 1.5f), new Color(0.9f, 0.25f, 0.25f));
        Part("TowerCap", PrimitiveType.Sphere, lighthouse.transform, new Vector3(0, 6f, 0), new Vector3(1.2f, 1.4f, 1.2f), new Color(0.9f, 0.25f, 0.25f));
        var lamp = Part("Lamp", PrimitiveType.Sphere, lighthouse.transform, new Vector3(0, 5.4f, 0), new Vector3(0.6f, 0.6f, 0.6f), new Color(1f, 0.95f, 0.6f));
        var lampMat = new Material(lamp.GetComponent<Renderer>().sharedMaterial);
        lampMat.EnableKeyword("_EMISSION");
        lampMat.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.5f));
        lamp.GetComponent<Renderer>().sharedMaterial = lampMat;

        // Distant islands out on the water
        BuildIslet(parent, "Islet A", new Vector3(-48f, -0.5f, 46f), new Vector3(30f, 8f, 18f));
        BuildIslet(parent, "Islet B", new Vector3(50f, -0.6f, 52f), new Vector3(24f, 6f, 14f));

        // Wooden fence along the shore (decorative, gap-free visual)
        var fence = new GameObject("Fence");
        fence.transform.SetParent(parent, false);
        for (int i = 0; i < 8; i++)
        {
            Part("Post" + i, PrimitiveType.Cylinder, fence.transform,
                new Vector3(-21f + i * 6f, 0.6f, 14f), new Vector3(0.16f, 1.2f, 0.16f), sandWood);
        }
        Part("RailLow", PrimitiveType.Cube, fence.transform, new Vector3(0, 0.75f, 14f), new Vector3(42f, 0.12f, 0.12f), sandWood);
        Part("RailHigh", PrimitiveType.Cube, fence.transform, new Vector3(0, 1.15f, 14f), new Vector3(42f, 0.12f, 0.12f), sandWood);

        // Colorful pole markers around the beach (decor)
        Color[] poleColors = { new Color(0.1f, 0.7f, 0.3f), new Color(0.95f, 0.35f, 0.6f),
            new Color(0.2f, 0.45f, 0.9f), new Color(0.95f, 0.6f, 0.15f), new Color(0.95f, 0.9f, 0.3f) };
        for (int i = 0; i < 12; i++)
        {
            Part("Pole" + i, PrimitiveType.Cylinder, parent,
                new Vector3(RRange(-26f, 26f), 0.45f, RRange(-24f, 20f)),
                new Vector3(0.24f, 0.9f, 0.24f), poleColors[i % poleColors.Length]);
        }

        // Trash bags + a cardboard box (visual clutter like the mockup)
        BuildTrashBag(parent, new Vector3(-8f, 0, 9f));
        BuildTrashBag(parent, new Vector3(11f, 0, 12f));
        BuildTrashBag(parent, new Vector3(2f, 0, -7f));
        Part("Cardboard", PrimitiveType.Cube, parent, new Vector3(-5f, 0.4f, 12f), new Vector3(0.9f, 0.8f, 0.9f), new Color(0.7f, 0.55f, 0.35f));

        // Fluffy clouds
        Vector3[] cloudSpots =
        {
            new Vector3(-20f, 24f, 30f), new Vector3(10f, 27f, 35f), new Vector3(30f, 23f, 25f),
            new Vector3(-35f, 26f, 10f), new Vector3(45f, 25f, 5f), new Vector3(0f, 28f, 45f)
        };
        foreach (var c in cloudSpots)
        {
            Part("Cloud", PrimitiveType.Sphere, parent, c, new Vector3(9f, 3f, 6f), new Color(1f, 1f, 1f, 0.9f));
        }
    }

    static void BuildIslet(Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Part("Hill", PrimitiveType.Sphere, go.transform, Vector3.zero, scale, new Color(0.2f, 0.5f, 0.28f));
        Part("RockCap", PrimitiveType.Sphere, go.transform, new Vector3(0, scale.y * 0.45f, 0),
            new Vector3(scale.x * 0.45f, scale.y * 0.35f, scale.z * 0.45f), new Color(0.4f, 0.4f, 0.45f));
    }

    static void BuildTrashBag(Transform parent, Vector3 pos)
    {
        var go = new GameObject("TrashBag");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localEulerAngles = new Vector3(0, RRange(0f, 360f), 0);
        Part("Bag", PrimitiveType.Sphere, go.transform, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.8f, 0.9f), new Color(0.12f, 0.12f, 0.13f));
        Part("Tie", PrimitiveType.Sphere, go.transform, new Vector3(0, 0.85f, 0), new Vector3(0.3f, 0.3f, 0.3f), new Color(0.2f, 0.2f, 0.22f));
    }

    // A warm sun with soft shadows + a glowing sun disc + clear tropical sky.
    public static void BuildSun(Transform parent)
    {
        var sun = new GameObject("Sun");
        sun.transform.SetParent(parent, false);
        var light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.color = new Color(1f, 0.95f, 0.85f);
        light.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(55f, -20f, 0f);

        Part("SunDisc", PrimitiveType.Sphere, sun.transform, new Vector3(0, 30f, 10f),
            new Vector3(10f, 10f, 10f), new Color(1f, 0.92f, 0.55f));
        var disc = sun.transform.Find("SunDisc");
        var discMat = new Material(disc.GetComponent<Renderer>().sharedMaterial);
        discMat.EnableKeyword("_EMISSION");
        discMat.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.4f));
        disc.GetComponent<Renderer>().sharedMaterial = discMat;

        RenderSettings.ambientLight = new Color(0.65f, 0.75f, 0.85f);
        // Set the sky background via the main camera instead of the old
        // RenderSettings.defaultClearColor API, which no longer exists in Unity 6.
        var cam = Camera.main ?? FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.72f, 0.95f);
        }
    }

    // Compatibility wrapper so the editor tool keeps working unchanged.
    public static void SpawnObstaclesStatic(Transform parent, int count, Vector2 area)
    {
        BuildDecor(parent, count, area);
    }
}
