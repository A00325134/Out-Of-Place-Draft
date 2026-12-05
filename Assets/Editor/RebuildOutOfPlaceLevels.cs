using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class RebuildOutOfPlaceLevels
{
    private const string ScenePath = "Assets/Scenes/OutOfPlace_ThreeRooms.unity";
    private const string BackupPath = "Assets/Scenes/OutOfPlace_ThreeRooms_PreRework.unity";
    private const float Half = 20f;
    private const float Anchor = 23f;

    [MenuItem("Tools/Out Of Place/Rebuild Two Rotation Levels")]
    public static void Rebuild()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Stop Play mode before rebuilding the levels.");
            return;
        }

        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var worldRotation = UnityEngine.Object.FindAnyObjectByType<WorldRotation>();
        if (worldRotation == null || worldRotation.worldRoot == null || worldRotation.player == null)
        {
            Debug.LogError("Rebuild stopped: the existing WorldRotation, world root, or player reference is missing.");
            return;
        }

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        string sceneFullPath = Path.GetFullPath(ScenePath);
        string backupFullPath = Path.GetFullPath(BackupPath);
        if (!File.Exists(backupFullPath))
            File.Copy(sceneFullPath, backupFullPath);

        var palette = CreatePalette();
        var hud = worldRotation.GetComponent<RotationHUD>();
        if (hud == null) hud = worldRotation.gameObject.AddComponent<RotationHUD>();
        ClearRoot(worldRotation.worldRoot);
        worldRotation.worldRoot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        worldRotation.player.SetPositionAndRotation(new Vector3(0f, 1.05f, -17f), Quaternion.identity);
        worldRotation.rotationAngle = 90f;
        worldRotation.rotationDuration = 0.9f;
        worldRotation.startingAllowedRotations = WorldRotation.RotationDirection.Right;
        worldRotation.startingMaxRotations = 1;

        var first = BuildLevel(worldRotation, palette, 0f, 1, "THE DROWNED INDEX",
            "The door hangs over the drowned well. Reach the east compass, roll right, and walk the fallen shelves to three memories.",
            WorldRotation.RotationDirection.Right,
            new[] { new Vector3(Half, 2f, -6f), new Vector3(Half, 4.2f, 0f), new Vector3(Half, 6.4f, 6f) },
            new[] { "The shelves leaned toward the tide.", "I kept your place beside the window.", "The door was here before the house." },
            out var entry, out _);

        BuildLevel(worldRotation, palette, 66f, 2, "THE UNREMEMBERED CONSERVATORY",
            "The quiet door is across a drowned glasshouse. Reach the west compass, roll left, and follow the lowered trellis to what the room kept.",
            WorldRotation.RotationDirection.Left,
            new[] { new Vector3(-Half, 2f, -6f), new Vector3(-Half, 4.2f, 0f), new Vector3(-Half, 6.4f, 6f) },
            new[] { "The glass never showed the same season twice.", "Someone watered the empty chair.", "I heard the house breathing under the roots." },
            out _, out _);

        var arrival = new GameObject("Arrival — conservatory gallery").transform;
        arrival.SetParent(worldRotation.transform, false);
        arrival.localPosition = new Vector3(66f, 1.05f, -17f);
        arrival.localRotation = Quaternion.identity;
        entry.destination = arrival;

        var playerController = worldRotation.player.GetComponentInChildren<StarterAssets.ThirdPersonController>(true);
        if (playerController != null)
        {
            playerController.MoveSpeed = 3.7f;
            playerController.SprintSpeed = 5.4f;
            playerController.RotationSmoothTime = 0.18f;
            playerController.SpeedChangeRate = 7.5f;
            playerController.LookSensitivity = 0.12f;
            playerController.LockCameraPosition = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(playerController);
        }

        var fallRecovery = worldRotation.player.GetComponent<FallRecovery>();
        if (fallRecovery == null) fallRecovery = worldRotation.player.gameObject.AddComponent<FallRecovery>();
        var recoverySettings = new SerializedObject(fallRecovery);
        recoverySettings.FindProperty("worldRotation").objectReferenceValue = worldRotation;
        recoverySettings.FindProperty("fallDistance").floatValue = 4.5f;
        recoverySettings.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(fallRecovery);

        ConfigureLightStory(palette);
        foreach (var door in worldRotation.worldRoot.GetComponentsInChildren<DoorTeleport>(true))
        {
            door.worldRotation = worldRotation;
            door.rotationHUD = hud;
            door.screenFader = worldRotation.screenFader;
        }

        worldRotation.cameraTransform = Camera.main != null ? Camera.main.transform : worldRotation.cameraTransform;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.Refresh();
        Debug.Log("Out Of Place rebuilt as two larger rotation puzzle levels. Previous scene backup: " + BackupPath);
    }

    private static GameObject BuildLevel(WorldRotation manager, Palette p, float x, int number, string title,
        string objective, WorldRotation.RotationDirection allowed, Vector3[] fragments, string[] captions,
        out DoorTeleport transitionDoor, out LevelEnding ending)
    {
        var level = new GameObject(number.ToString("00") + " — " + title);
        level.transform.SetParent(manager.worldRoot, false);
        level.transform.localPosition = new Vector3(x, 0f, 0f);

        BuildRoomShell(level.transform, p, number);
        AddDecor(level.transform, p, number);
        BuildTurnSurface(level.transform, p, number);
        var areaObject = new GameObject("Rotation rules — " + title, typeof(BoxCollider), typeof(RotationArea));
        areaObject.transform.SetParent(manager.transform, false);
        areaObject.transform.localPosition = new Vector3(x, 5.5f, 0f);
        var areaTrigger = areaObject.GetComponent<BoxCollider>();
        areaTrigger.isTrigger = true;
        areaTrigger.size = new Vector3(52f, 14f, 52f);
        var area = areaObject.GetComponent<RotationArea>();
        area.worldRotation = manager;
        area.areaTitle = number.ToString("00") + "   /   " + title;
        area.objective = objective;
        area.allowedRotations = allowed;
        area.maxRotations = 1;
        area.requiredMemoryFragments = 3;
        string roll = number == 1 ? "Roll right" : "Roll left";
        area.orderedObjectives = new[]
        {
            new RotationArea.ObjectiveMilestone { description = number == 1 ? "Reach the east compass dais" : "Reach the west compass dais", rotationsRequired = 0, rotationAnchorRequired = true },
            new RotationArea.ObjectiveMilestone { description = roll + " to lay the wall across the well", rotationsRequired = 1 },
            new RotationArea.ObjectiveMilestone { description = "Gather 3 memories and cross to the door", rotationsRequired = 1, memoriesRequired = 3 }
        };

        for (int i = 0; i < fragments.Length; i++)
            BuildFragment(level.transform, area, p, fragments[i], captions[i], i + 1, number);

        Transform turnDais = BuildTurnDais(manager.transform, p, x, number);
        area.rotationAnchor = turnDais;
        float thresholdX = x + (number == 1 ? Anchor : -Anchor);
        BuildStaticThreshold(manager.transform, p, thresholdX, number);
        transitionDoor = null;
        ending = null;
        if (number == 1)
        {
            var doorGo = new GameObject("Threshold to the Conservatory", typeof(BoxCollider), typeof(DoorTeleport));
            doorGo.transform.SetParent(manager.transform, false);
            doorGo.transform.localPosition = new Vector3(thresholdX, 3.6f, 0f);
            var collider = doorGo.GetComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(2.2f, 6.8f, 5.2f);
            var door = doorGo.GetComponent<DoorTeleport>();
            door.worldRotation = manager;
            door.rotationsRequired = 1;
            door.memoryFragmentsRequired = 3;
            door.lockedMessage = "Three memories are missing. They are waiting along the fallen shelves.";
            transitionDoor = door;
        }
        else
        {
            var endingGo = new GameObject("The last quiet doorway", typeof(BoxCollider), typeof(LevelEnding));
            endingGo.transform.SetParent(manager.transform, false);
            endingGo.transform.localPosition = new Vector3(thresholdX, 3.6f, 0f);
            var collider = endingGo.GetComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(2.2f, 6.8f, 5.2f);
            ending = endingGo.GetComponent<LevelEnding>();
            var endingSettings = new SerializedObject(ending);
            endingSettings.FindProperty("rotationsRequired").intValue = 1;
            endingSettings.FindProperty("memoryFragmentsRequired").intValue = 3;
            endingSettings.FindProperty("worldRotation").objectReferenceValue = manager;
            endingSettings.FindProperty("hud").objectReferenceValue = manager.GetComponent<RotationHUD>();
            endingSettings.FindProperty("screenFader").objectReferenceValue = manager.screenFader;
            endingSettings.ApplyModifiedPropertiesWithoutUndo();
        }
        return level;
    }

    private static void BuildRoomShell(Transform root, Palette p, int stage)
    {
        // Broad side galleries stop well short of the drowned center. The side wall must fold
        // down to connect them to the fixed doorway hanging over the well.
        Cube(root, "South gallery — arrival shore", new Vector3(0, -0.3f, -14f), new Vector3(40, 0.6f, 12f), p.floor);
        Cube(root, "North gallery — quiet shore", new Vector3(0, -0.3f, 14f), new Vector3(40, 0.6f, 12f), p.floor);
        Cube(root, "Pool below — dark mirror", new Vector3(0, -8.4f, 0f), new Vector3(40, 0.25f, 16f), p.water, false);

        // Four surfaces remain visible at once; the east/west surface is the route across the void.
        Cube(root, "East wall — rotating walk", new Vector3(Half, 7f, 0f), new Vector3(0.6f, 14f, 40f), p.wall);
        Cube(root, "West wall — rotating walk", new Vector3(-Half, 7f, 0f), new Vector3(0.6f, 14f, 40f), p.wall);
        Cube(root, "North wall — veiled glass", new Vector3(0f, 7f, Half), new Vector3(40f, 14f, 0.6f), p.wall);
        Cube(root, "South wall — faded archive", new Vector3(0f, 7f, -Half), new Vector3(40f, 14f, 0.6f), p.wall);
        // A broken open canopy keeps the room bright and avoids a solid roof becoming a wall when rolled.

        for (int z = -18; z <= 18; z += 4)
        {
            if (Mathf.Abs(z) < 8) continue;
            Cube(root, "Floor inlay — long seam", new Vector3(0f, 0.015f, z), new Vector3(37f, 0.04f, 0.065f), p.brass, false);
        }
        for (int z = -16; z <= 16; z += 8)
        {
            Cube(root, "Broken canopy rib", new Vector3(0f, 13.5f, z), new Vector3(40f, 0.16f, 0.22f), p.trim, false);
        }

        BuildWallBands(root, p);
        BuildGlassLights(root, p, stage);
    }

    private static void BuildSplitEndWall(Transform root, Palette p, float z, string label)
    {
        Cube(root, label + " — left pier", new Vector3(-9.15f, 7f, z), new Vector3(11.7f, 14f, 0.6f), p.wall);
        Cube(root, label + " — right pier", new Vector3(9.15f, 7f, z), new Vector3(11.7f, 14f, 0.6f), p.wall);
        Cube(root, label + " — lintel", new Vector3(0, 11.15f, z), new Vector3(6.6f, 5.7f, 0.6f), p.wall);
        Cube(root, label + " — low sill", new Vector3(0, 0.25f, z), new Vector3(6.6f, 0.5f, 0.6f), p.trim);
    }

    private static void BuildThresholdFrame(Transform root, Palette p, float z, string label)
    {
        Cube(root, label + " — left brass jamb", new Vector3(-2.4f, 3f, z - Math.Sign(z) * 0.18f), new Vector3(0.22f, 6f, 0.3f), p.brass, false);
        Cube(root, label + " — right brass jamb", new Vector3(2.4f, 3f, z - Math.Sign(z) * 0.18f), new Vector3(0.22f, 6f, 0.3f), p.brass, false);
        Cube(root, label + " — luminous lintel", new Vector3(0, 6.05f, z - Math.Sign(z) * 0.18f), new Vector3(5f, 0.22f, 0.3f), p.memory, false);
        Cube(root, label + " — dark opening", new Vector3(0, 3f, z + Math.Sign(z) * 0.28f), new Vector3(4.4f, 5.5f, 0.08f), p.voidMaterial, false);
    }

    private static void BuildWallBands(Transform root, Palette p)
    {
        for (int y = 1; y <= 12; y += 3)
        {
            Cube(root, "East wall brass seam", new Vector3(Half - 0.32f, y, 0f), new Vector3(0.08f, 0.09f, 29f), p.brass, false);
            Cube(root, "West wall brass seam", new Vector3(-Half + 0.32f, y, 0f), new Vector3(0.08f, 0.09f, 29f), p.brass, false);
        }
        for (int x = -12; x <= 12; x += 4)
        {
            Cube(root, "Far wall tile seam", new Vector3(x, 7f, Half - 0.32f), new Vector3(0.08f, 13.4f, 0.08f), p.trim, false);
            Cube(root, "Rear wall tile seam", new Vector3(x, 7f, -Half + 0.32f), new Vector3(0.08f, 13.4f, 0.08f), p.trim, false);
        }
    }

    private static void BuildTurnSurface(Transform root, Palette p, int stage)
    {
        float targetX = stage == 1 ? Half - 0.32f : -Half + 0.32f;
        string rollKey = stage == 1 ? "E / ROLL RIGHT" : "Q / ROLL LEFT";
        Cube(root, "Turn mark — stand at the wall", new Vector3(stage == 1 ? Half - 0.8f : -Half + 0.8f, 0.045f, -8.8f),
            new Vector3(2.4f, 0.09f, 2.4f), p.memory, false);
        AddWorldText(root, "LOOK UP.\n" + rollKey, new Vector3(stage == 1 ? Half - 1.8f : -Half + 1.8f, 2.1f, -7.7f),
            stage == 1 ? Quaternion.Euler(0, -90, 0) : Quaternion.Euler(0, 90, 0), p.paper, 0.55f, new Vector2(4.2f, 1.8f));

        // Etched ladders sit on the wall and become walkable bands when that wall is rolled down.
        for (int row = 0; row < 5; row++)
        {
            float y = 1.2f + row * 2.1f;
            for (int col = 0; col < 5; col++)
            {
                float z = -11f + col * 5.2f + (row % 2) * 1.1f;
                Cube(root, "Raised wall shelf — turning path", new Vector3(targetX, y, z), new Vector3(0.42f, 0.18f, 3.8f),
                    (row + col) % 3 == 0 ? p.paper : p.trim);
                Cube(root, "Shelf brass nose", new Vector3(stage == 1 ? Half - 0.57f : -Half + 0.57f, y + 0.12f, z),
                    new Vector3(0.06f, 0.055f, 3.7f), p.brass, false);
            }
        }

    }

    private static void BuildFragment(Transform root, RotationArea area, Palette p, Vector3 position, string caption, int index, int stage)
    {
        var fragment = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fragment.name = "Memory " + index.ToString("00") + " — " + caption;
        fragment.transform.SetParent(root, false);
        fragment.transform.localPosition = position;
        fragment.transform.localScale = Vector3.one * 0.55f;
        fragment.GetComponent<MeshRenderer>().sharedMaterial = stage == 1 ? p.memory : p.memoryCool;
        var meshCollider = fragment.GetComponent<Collider>();
        UnityEngine.Object.DestroyImmediate(meshCollider);
        fragment.AddComponent<SphereCollider>().isTrigger = true;
        var memory = fragment.AddComponent<MemoryFragment>();
        var glow = fragment.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = stage == 1 ? new Color(1f, 0.69f, 0.35f) : new Color(0.48f, 1f, 0.78f);
        glow.intensity = 2.4f;
        glow.range = 9f;
        glow.shadows = LightShadows.None;
        var so = new SerializedObject(memory);
        so.FindProperty("area").objectReferenceValue = area;
        so.FindProperty("worldRotation").objectReferenceValue = area.worldRotation;
        so.FindProperty("caption").stringValue = caption;
        so.ApplyModifiedPropertiesWithoutUndo();

        for (int i = 0; i < 4; i++)
        {
            var glint = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glint.name = "Memory frame glint";
            glint.transform.SetParent(fragment.transform, false);
            float angle = i * 90f;
            glint.transform.localPosition = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * 0.72f,
                Mathf.Sin(angle * Mathf.Deg2Rad) * 0.72f, 0f);
            glint.transform.localScale = new Vector3(0.26f, 0.045f, 0.045f);
            glint.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            glint.GetComponent<MeshRenderer>().sharedMaterial = stage == 1 ? p.halo : p.haloCool;
            UnityEngine.Object.DestroyImmediate(glint.GetComponent<Collider>());
        }
    }

    private static void AddPortal(Transform root, Palette p, int stage)
    {
        float z = stage == 1 ? Half - 0.3f : -Half + 0.3f;
        Cube(root, "Threshold reflection", new Vector3(0f, 2.9f, z), new Vector3(3.1f, 4.8f, 0.05f), p.memory, false);
        for (int side = -1; side <= 1; side += 2)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Weathered threshold pillar";
            pillar.transform.SetParent(root, false);
            pillar.transform.localPosition = new Vector3(side * 3.2f, 3f, z);
            pillar.transform.localScale = new Vector3(0.34f, 3f, 0.34f);
            pillar.GetComponent<MeshRenderer>().sharedMaterial = p.trim;
            Cube(root, "Pillar cap", new Vector3(side * 3.2f, 6.1f, z), new Vector3(0.95f, 0.32f, 0.9f), p.brass, false);
        }
    }

    private static void BuildStaticThreshold(Transform parent, Palette p, float x, int stage)
    {
        // The threshold floats over the central well and stays fixed while the chamber turns.
        var frame = new GameObject(stage == 1 ? "Drowned Index — fixed doorway" : "Conservatory — fixed doorway");
        frame.transform.SetParent(parent, false);
        frame.transform.localPosition = new Vector3(x, 0f, 0f);
        Cube(frame.transform, "Dark doorway", Vector3.up * 3f, new Vector3(0.18f, 5.8f, 4.1f), p.voidMaterial, false);
        for (int side = -1; side <= 1; side += 2)
        {
            Cube(frame.transform, "Carved stone jamb", new Vector3(0f, 3f, side * 2.45f), new Vector3(0.55f, 6f, 0.34f), p.trim, false);
            Cube(frame.transform, "Memory brass inlay", new Vector3(0.34f, 3f, side * 2.45f), new Vector3(0.07f, 5.6f, 0.08f), p.brass, false);
        }
        Cube(frame.transform, "Lintel", new Vector3(0f, 6.05f, 0f), new Vector3(0.6f, 0.34f, 5.2f), p.brass, false);
        var beacon = new GameObject("Door beacon");
        beacon.transform.SetParent(frame.transform, false);
        beacon.transform.localPosition = new Vector3(0f, 3f, 0f);
        var light = beacon.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = stage == 1 ? new Color(1f, 0.67f, 0.32f) : new Color(0.43f, 0.83f, 0.7f);
        light.intensity = 4f;
        light.range = 10f;
        light.shadows = LightShadows.None;
    }

    private static Transform BuildTurnDais(Transform parent, Palette p, float roomX, int stage)
    {
        float side = stage == 1 ? 1f : -1f;
        Vector3 center = new Vector3(roomX + side * (Half - 1f), -0.12f, -12f);
        var dais = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        dais.name = stage == 1 ? "Stable turn dais — right" : "Stable turn dais — left";
        dais.transform.SetParent(parent, false);
        dais.transform.localPosition = center;
        dais.transform.localScale = new Vector3(4.4f, 0.18f, 4.4f);
        dais.GetComponent<Renderer>().sharedMaterial = p.trim;

        var inlay = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        inlay.name = "Brass compass inlay";
        inlay.transform.SetParent(parent, false);
        inlay.transform.localPosition = center + Vector3.up * 0.11f;
        inlay.transform.localScale = new Vector3(3.55f, 0.025f, 3.55f);
        inlay.GetComponent<Renderer>().sharedMaterial = p.brass;
        UnityEngine.Object.DestroyImmediate(inlay.GetComponent<Collider>());

        string instruction = stage == 1 ? "E   ROLL RIGHT" : "Q   ROLL LEFT";
        AddWorldText(parent, "STAND ON THE COMPASS\n" + instruction,
            center + new Vector3(0f, 0.2f, -2.5f), Quaternion.identity, p.paper, 0.5f, new Vector2(6f, 1.4f));

        var net = GameObject.CreatePrimitive(PrimitiveType.Cube);
        net.name = "Well safety catch — hidden below route";
        net.transform.SetParent(parent, false);
        net.transform.localPosition = new Vector3(roomX, -12f, 0f);
        net.transform.localScale = new Vector3(42f, 0.3f, 42f);
        net.GetComponent<Renderer>().sharedMaterial = p.voidMaterial;
        return dais.transform;
    }

    private static void AddDecor(Transform root, Palette p, int stage)
    {
        // A quiet visual language: repeated brass seams, tall empty frames, low benches and brittle growth.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = -5; z <= 7; z += 6)
            {
                float x = side * 12.3f;
                Cube(root, "Tall brass frame", new Vector3(x, 8f, z), new Vector3(0.18f, 10f, 0.2f), p.brass, false);
                Cube(root, "Frame crossbar", new Vector3(x, 11f, z), new Vector3(0.28f, 0.18f, 3.3f), p.brass, false);
            }
        }

        for (int side = -1; side <= 1; side += 2)
        {
            Cube(root, "Quiet bench seat", new Vector3(side * 7.4f, 0.72f, -8.4f), new Vector3(3.2f, 0.22f, 1.05f), p.wood);
            for (int leg = -1; leg <= 1; leg += 2)
                Cube(root, "Bench leg", new Vector3(side * 7.4f + leg * 1.1f, 0.35f, -8.4f), new Vector3(0.18f, 0.75f, 0.18f), p.brass, false);
        }

        for (int i = 0; i < 8; i++)
        {
            float x = -11.8f + (i % 4) * 7.9f;
            float z = i < 4 ? -9.5f : 9.5f;
            AddPlant(root, p, new Vector3(x, 0f, z), i % 3);
        }

        // Hanging remnants silhouette against the bright glazed canopy.
        for (int i = 0; i < 9; i++)
        {
            float x = -12f + i * 3f;
            var strip = Cube(root, stage == 1 ? "Suspended index ribbon" : "Hanging greenhouse root",
                new Vector3(x, 12.8f, (i % 2 == 0) ? -4f : 4f), new Vector3(0.13f, 2.6f, 0.16f),
                i % 2 == 0 ? p.moss : p.paper, false);
            strip.transform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1 : -1) * 8f);
        }

        var plaque = Cube(root, "Level title plaque", new Vector3(-10f, 8.5f, -Half + 0.42f), new Vector3(8f, 2.4f, 0.12f), p.voidMaterial, false);
        AddWorldText(root, stage == 1 ? "THE DROWNED INDEX\nSOME PAGES ARE STILL WET" : "THE CONSERVATORY\nIT GREW AROUND THE SILENCE",
            plaque.transform.localPosition + new Vector3(0f, 0.15f, 0.12f), Quaternion.identity, p.paper, 0.48f, new Vector2(7.3f, 2f));

        for (int i = 0; i < 3; i++)
        {
            Cube(root, "Memory trail inlay", new Vector3(0f, 0.025f, -7f + i * 3.2f), new Vector3(0.38f, 0.05f, 1.5f), p.memory, false);
        }
    }

    private static void AddPlant(Transform parent, Palette p, Vector3 basePosition, int variation)
    {
        var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pot.name = "Cracked ceramic planter";
        pot.transform.SetParent(parent, false);
        pot.transform.localPosition = basePosition + new Vector3(0, 0.34f, 0);
        pot.transform.localScale = new Vector3(0.9f, 0.34f, 0.9f);
        pot.GetComponent<MeshRenderer>().sharedMaterial = p.ceramic;

        var stem = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        stem.name = "Quiet stem";
        stem.transform.SetParent(parent, false);
        stem.transform.localPosition = basePosition + new Vector3(0, 1.45f, 0);
        stem.transform.localScale = new Vector3(0.13f, 1.15f + variation * 0.2f, 0.13f);
        stem.transform.localRotation = Quaternion.Euler(0, 0, variation % 2 == 0 ? 6f : -8f);
        stem.GetComponent<MeshRenderer>().sharedMaterial = p.moss;
        UnityEngine.Object.DestroyImmediate(stem.GetComponent<CapsuleCollider>());

        for (int leaf = 0; leaf < 4; leaf++)
        {
            var blade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            blade.name = "Dry broad leaf";
            blade.transform.SetParent(parent, false);
            float angle = leaf * 90f + variation * 23f;
            blade.transform.localPosition = basePosition + new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * 0.58f, 1.5f + leaf * 0.32f, Mathf.Sin(angle * Mathf.Deg2Rad) * 0.58f);
            blade.transform.localScale = new Vector3(0.27f, 0.8f, 0.22f);
            blade.transform.localRotation = Quaternion.Euler(0, angle, (leaf % 2 == 0 ? -30f : 30f));
            blade.GetComponent<MeshRenderer>().sharedMaterial = leaf % 2 == 0 ? p.moss : p.wood;
            UnityEngine.Object.DestroyImmediate(blade.GetComponent<SphereCollider>());
        }
    }

    private static void BuildGlassLights(Transform root, Palette p, int stage)
    {
        for (int i = 0; i < 5; i++)
        {
            float x = -10f + i * 5f;
            float z = stage == 1 ? -3f : 3f;
            Cube(root, "Aged brass pendant rim", new Vector3(x, 13.45f, z), new Vector3(1.05f, 0.14f, 0.85f), p.brass, false);
            var aperture = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            aperture.name = "Warm glass pendant";
            aperture.transform.SetParent(root, false);
            aperture.transform.localPosition = new Vector3(x, 13.31f, z);
            aperture.transform.localScale = new Vector3(0.7f, 0.18f, 0.55f);
            aperture.GetComponent<MeshRenderer>().sharedMaterial = stage == 1 ? p.halo : p.haloCool;
            UnityEngine.Object.DestroyImmediate(aperture.GetComponent<Collider>());

            var lightObject = new GameObject("Warm aperture light");
            lightObject.transform.SetParent(root, false);
            lightObject.transform.localPosition = new Vector3(x, 13.1f, z);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 18f;
            light.intensity = 3.5f;
            light.color = stage == 1 ? new Color(1f, 0.76f, 0.52f) : new Color(0.47f, 0.78f, 0.65f);
            light.shadows = LightShadows.None;
        }
    }

    private static void AddWorldText(Transform root, string value, Vector3 position, Quaternion rotation,
        Material mat, float fontSize, Vector2 size)
    {
        var textObject = new GameObject("Inscription — " + value.Replace('\n', ' '));
        textObject.transform.SetParent(root, false);
        textObject.transform.localPosition = position;
        textObject.transform.localRotation = rotation;
        var text = textObject.AddComponent<TMPro.TextMeshPro>();
        text.text = value;
        text.fontSize = fontSize;
        text.color = new Color(0.89f, 0.85f, 0.73f, 1f);
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.textWrappingMode = TMPro.TextWrappingModes.Normal;
        text.rectTransform.sizeDelta = size;
        if (TMPro.TMP_Settings.defaultFontAsset != null)
            text.GetComponent<MeshRenderer>().sharedMaterial = TMPro.TMP_Settings.defaultFontAsset.material;
    }

    private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static void ClearRoot(Transform root)
    {
        while (root.childCount > 0)
            UnityEngine.Object.DestroyImmediate(root.GetChild(0).gameObject);
    }

    private static void ConfigureLightStory(Palette p)
    {
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.27f, 0.34f, 0.31f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0028f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.67f);
        RenderSettings.ambientEquatorColor = new Color(0.43f, 0.5f, 0.43f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.26f, 0.21f);
        RenderSettings.ambientIntensity = 1.65f;
        var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
        foreach (var light in lights)
        {
            if (light.type != LightType.Directional) continue;
            light.color = new Color(1f, 0.82f, 0.62f);
            light.intensity = 2.45f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            break;
        }
        DynamicGI.UpdateEnvironment();
    }

    private sealed class Palette
    {
        public Material floor, wall, ceiling, trim, brass, paper, wood, moss, ceramic, water, memory, halo, memoryCool, haloCool, voidMaterial;
    }

    private static Palette CreatePalette()
    {
        string folder = "Assets/OutOfPlaceSlice/Materials";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/OutOfPlaceSlice", "Materials");
        return new Palette
        {
            floor = PaletteMaterial(folder, "M_Rework_Floor", new Color(0.26f, 0.34f, 0.31f)),
            wall = PaletteMaterial(folder, "M_Rework_DeepJade", new Color(0.19f, 0.30f, 0.28f)),
            ceiling = PaletteMaterial(folder, "M_Rework_GlassStone", new Color(0.43f, 0.52f, 0.46f)),
            trim = PaletteMaterial(folder, "M_Rework_AgedTimber", new Color(0.34f, 0.28f, 0.20f)),
            brass = PaletteMaterial(folder, "M_Rework_Brass", new Color(0.61f, 0.44f, 0.22f)),
            paper = PaletteMaterial(folder, "M_Rework_Parchment", new Color(0.76f, 0.72f, 0.59f)),
            wood = PaletteMaterial(folder, "M_Rework_WornWood", new Color(0.28f, 0.23f, 0.19f)),
            moss = PaletteMaterial(folder, "M_Rework_Moss", new Color(0.25f, 0.39f, 0.29f)),
            ceramic = PaletteMaterial(folder, "M_Rework_Ceramic", new Color(0.48f, 0.43f, 0.33f)),
            water = PaletteMaterial(folder, "M_Rework_StillWater", new Color(0.12f, 0.25f, 0.26f), new Color(0.045f, 0.12f, 0.13f)),
            memory = PaletteMaterial(folder, "M_Rework_MemoryLight", new Color(0.82f, 0.64f, 0.34f), new Color(0.75f, 0.44f, 0.12f)),
            halo = PaletteMaterial(folder, "M_Rework_MemoryHalo", new Color(0.55f, 0.43f, 0.25f), new Color(0.15f, 0.07f, 0.01f)),
            memoryCool = PaletteMaterial(folder, "M_Rework_MemoryCool", new Color(0.46f, 0.88f, 0.69f), new Color(0.17f, 0.62f, 0.40f)),
            haloCool = PaletteMaterial(folder, "M_Rework_HaloCool", new Color(0.24f, 0.54f, 0.43f), new Color(0.08f, 0.32f, 0.22f)),
            voidMaterial = PaletteMaterial(folder, "M_Rework_Ink", new Color(0.045f, 0.07f, 0.065f))
        };
    }

    private static Material PaletteMaterial(string folder, string name, Color albedo, Color? emission = null)
    {
        string path = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", albedo);
        if (material.HasProperty("_Color")) material.SetColor("_Color", albedo);
        if (emission.HasValue && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(material);
        return material;
    }
}
