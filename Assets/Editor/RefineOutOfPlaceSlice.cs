using System;
using System.Linq;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RefineOutOfPlaceSlice
{
    private const string ScenePath = "Assets/Scenes/OutOfPlace_ThreeRooms.unity";
    private const string CameraPrefabPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerFollowCamera.prefab";

    [MenuItem("Tools/Out Of Place/Refine Three Room Slice")]
    public static void Refine()
    {
        if (!EditorSceneManager.GetActiveScene().path.Equals(ScenePath, StringComparison.OrdinalIgnoreCase))
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var rotation = UnityEngine.Object.FindAnyObjectByType<WorldRotation>();
        if (rotation == null || rotation.worldRoot == null || rotation.player == null)
        {
            Debug.LogError("Out Of Place refinement stopped: WorldRotation is missing a world root or player reference.");
            return;
        }

        ConfigureCamera(rotation);
        ConfigureMovement(rotation);
        ConfigureRooms(rotation);
        ConfigureDoors(rotation);
        AddEnding(rotation);
        ConfigureHud(rotation);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("Out Of Place three room slice refined and saved.");
    }

    private static void ConfigureCamera(WorldRotation rotation)
    {
        var playerCamera = rotation.player.GetComponentInChildren<StarterAssets.ThirdPersonController>(true);
        var target = playerCamera != null ? playerCamera.CinemachineCameraTarget : null;
        var mainCamera = Camera.main;
        if (target == null || mainCamera == null)
        {
            Debug.LogError("Camera refinement stopped: player camera target or Main Camera is missing.");
            return;
        }

        var brain = mainCamera.GetComponent("CinemachineBrain") as MonoBehaviour;
        if (brain == null)
        {
            Debug.LogError("Camera refinement stopped: Main Camera has no CinemachineBrain.");
            return;
        }
        brain.enabled = true;
        var brainData = new SerializedObject(brain);
        var blend = brainData.FindProperty("m_DefaultBlend");
        if (blend != null)
            blend.FindPropertyRelative("m_Time").floatValue = 0.35f;
        brainData.ApplyModifiedPropertiesWithoutUndo();

        mainCamera.transform.SetParent(null, true);
        mainCamera.fieldOfView = 54f;
        mainCamera.nearClipPlane = 0.12f;
        mainCamera.transform.position = rotation.player.position + new Vector3(0, 3.4f, -6f);
        mainCamera.transform.rotation = Quaternion.LookRotation(rotation.player.position + Vector3.up * 1.2f - mainCamera.transform.position);

        Component virtualCamera = FindSceneComponent("CinemachineCamera");
        if (virtualCamera == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath);
            if (prefab == null)
            {
                Debug.LogError("Camera refinement stopped: the existing Starter Assets Cinemachine camera prefab is missing.");
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = "Player Follow Camera — Interior";
            virtualCamera = instance.GetComponent("CinemachineCamera");
        }

        if (virtualCamera == null)
        {
            Debug.LogError("The Starter Assets camera prefab has no CinemachineCamera component.");
            return;
        }

        var cameraData = new SerializedObject(virtualCamera);
        cameraData.FindProperty("Target").FindPropertyRelative("TrackingTarget").objectReferenceValue = target.transform;
        var priority = cameraData.FindProperty("Priority");
        priority.FindPropertyRelative("Enabled").boolValue = true;
        priority.FindPropertyRelative("m_Value").intValue = 25;
        cameraData.FindProperty("Lens").FindPropertyRelative("FieldOfView").floatValue = 54f;
        cameraData.ApplyModifiedPropertiesWithoutUndo();
        virtualCamera.transform.position = rotation.player.position + new Vector3(0, 3.4f, -6f);

        var follow = virtualCamera.GetComponent("CinemachineThirdPersonFollow");
        if (follow != null)
        {
            var followData = new SerializedObject(follow);
            followData.FindProperty("CameraDistance").floatValue = 5.2f;
            followData.FindProperty("ShoulderOffset").vector3Value = new Vector3(0.25f, 0.12f, 0f);
            followData.FindProperty("Damping").vector3Value = new Vector3(0.28f, 0.4f, 0.36f);
            var avoidance = followData.FindProperty("AvoidObstacles");
            avoidance.FindPropertyRelative("Enabled").boolValue = true;
            avoidance.FindPropertyRelative("CameraRadius").floatValue = 0.28f;
            avoidance.FindPropertyRelative("DampingIntoCollision").floatValue = 0.08f;
            avoidance.FindPropertyRelative("DampingFromCollision").floatValue = 0.18f;
            avoidance.FindPropertyRelative("IgnoreTag").stringValue = "Player";
            followData.ApplyModifiedPropertiesWithoutUndo();
        }

        rotation.cameraTransform = mainCamera.transform;
    }

    private static Component FindSceneComponent(string typeName)
    {
        foreach (var component in Resources.FindObjectsOfTypeAll<Component>())
        {
            if (component != null && component.gameObject.scene.IsValid() && component.GetType().Name == typeName)
                return component;
        }
        return null;
    }

    private static void ConfigureMovement(WorldRotation rotation)
    {
        var controller = rotation.player.GetComponentInChildren<StarterAssets.ThirdPersonController>(true);
        if (controller == null)
            return;

        controller.MoveSpeed = 3.25f;
        controller.SprintSpeed = 5.1f;
        controller.RotationSmoothTime = 0.18f;
        controller.SpeedChangeRate = 7.5f;
        controller.LookSensitivity = 0.22f;
        controller.TopClamp = 65f;
        controller.BottomClamp = -22f;
        controller.LockCameraPosition = true;

        var look = controller.GetComponent<SliceCameraLook>();
        if (look == null)
            look = controller.gameObject.AddComponent<SliceCameraLook>();
        var lookData = new SerializedObject(look);
        lookData.FindProperty("target").objectReferenceValue = controller.CinemachineCameraTarget.transform;
        lookData.FindProperty("sensitivity").floatValue = 0.12f;
        lookData.ApplyModifiedPropertiesWithoutUndo();

        rotation.rotationDuration = 0.78f;
        rotation.rotationAngle = 90f;
    }

    private static void ConfigureRooms(WorldRotation rotation)
    {
        var areas = rotation.worldRoot.GetComponentsInChildren<RotationArea>(true)
            .OrderBy(a => a.transform.position.x).ToArray();

        string[] titles = { "01   THE LISTENING ROOM", "02   THE INDEX OF LOST DAYS", "03   THE ROOTED OBSERVATORY" };
        string[] objectives =
        {
            "A stair hangs on the eastern wall. Stand by its brass mark and roll the room right to lay it down.",
            "The archive stair faces the doorway but points into the floor. Tilt forward once to bring the gallery level.",
            "The roots cross overhead. Turn the room twice to gather them around the last threshold."
        };
        WorldRotation.RotationDirection[] allowed =
        {
            WorldRotation.RotationDirection.Right,
            WorldRotation.RotationDirection.Forward,
            WorldRotation.RotationDirection.Left | WorldRotation.RotationDirection.Right |
            WorldRotation.RotationDirection.Forward | WorldRotation.RotationDirection.Backward
        };
        int[] limits = { 1, 1, -1 };

        for (int i = 0; i < areas.Length && i < titles.Length; i++)
        {
            areas[i].areaTitle = titles[i];
            areas[i].objective = objectives[i];
            areas[i].allowedRotations = allowed[i];
            areas[i].maxRotations = limits[i];
        }

        var mats = new SliceMaterials();
        string[] roomPrefixes = { "01", "02", "03" };
        var rooms = rotation.worldRoot.Cast<Transform>()
            .Where(t => roomPrefixes.Any(prefix => t.name.StartsWith(prefix, StringComparison.Ordinal)))
            .OrderBy(t => t.position.x).ToArray();

        for (int i = 0; i < rooms.Length && i < 3; i++)
        {
            if (rooms[i].localScale.x < 1.05f)
                rooms[i].localScale = Vector3.one * 1.16f;
            if (rooms[i].Find("Rotation landmark") != null)
                continue;

            var set = new GameObject("Rotation landmark").transform;
            set.SetParent(rooms[i], false);
            if (i == 0)
                BuildWallStair(set, true, mats, "WALL STAIR — ROLL RIGHT");
            else if (i == 1)
                BuildWallStair(set, false, mats, "HANGING GALLERY — TILT FORWARD");
            else
                BuildRootShrine(set, mats);

            BuildInscription(rooms[i], i, mats);
            BuildRoomLight(rooms[i], i);
        }
    }

    private static void BuildWallStair(Transform parent, bool onEastWall, SliceMaterials mats, string label)
    {
        float wallLine = onEastWall ? 6.4f : 6.4f;
        Vector3 panelPosition = onEastWall
            ? new Vector3(wallLine, 3.05f, 0f)
            : new Vector3(0f, 3.05f, wallLine);
        Vector3 panelSize = onEastWall
            ? new Vector3(0.24f, 5.9f, 11f)
            : new Vector3(11f, 5.9f, 0.24f);
        Cube(parent, label + " — face", panelPosition, panelSize, mats.trim, false);

        for (int i = 0; i < 6; i++)
        {
            float depth = 0.25f * (5 - i);
            Vector3 p = onEastWall
                ? new Vector3(wallLine - depth, 0.42f + i * 0.78f, -4.1f + i * 1.32f)
                : new Vector3(-4.1f + i * 1.32f, 0.42f + i * 0.78f, wallLine - depth);
            Vector3 size = onEastWall ? new Vector3(0.58f, 0.22f, 2.4f) : new Vector3(2.4f, 0.22f, 0.58f);
            Cube(parent, "Pale stair tread " + (i + 1), p, size, i == 5 ? mats.glow : mats.paper, false);
            Vector3 lip = p + (onEastWall ? new Vector3(-0.31f, 0.04f, 0f) : new Vector3(0f, 0.04f, -0.31f));
            Vector3 lipSize = onEastWall ? new Vector3(0.08f, 0.08f, 2.4f) : new Vector3(2.4f, 0.08f, 0.08f);
            Cube(parent, "Brass stair inlay " + (i + 1), lip, lipSize, mats.glow, false);
        }

        Vector3 glyphPosition = onEastWall ? new Vector3(5.25f, 0.12f, -0.9f) : new Vector3(-0.9f, 0.12f, 5.25f);
        Cube(parent, "Stand here — turn glyph", glyphPosition, new Vector3(1.6f, 0.035f, 1.6f), mats.glow, false);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            Vector3 mark = glyphPosition + new Vector3(Mathf.Cos(a) * 0.78f, 0.035f, Mathf.Sin(a) * 0.78f);
            Cube(parent, "Glyph dash", mark, new Vector3(0.08f, 0.04f, 0.28f), mats.paper, false);
        }
    }

    private static void BuildRootShrine(Transform parent, SliceMaterials mats)
    {
        Cube(parent, "Sunken pool", new Vector3(0, 0.08f, -0.5f), new Vector3(6.2f, 0.12f, 6.2f), mats.water, false);
        Cube(parent, "Shrine plinth", new Vector3(0, 0.55f, -0.5f), new Vector3(2.5f, 1.05f, 2.5f), mats.stone, false);
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "The remembered light";
        orb.transform.SetParent(parent, false);
        orb.transform.localPosition = new Vector3(0, 2.35f, -0.5f);
        orb.transform.localScale = Vector3.one * 0.74f;
        orb.GetComponent<Renderer>().sharedMaterial = mats.glow;
        var orbCollider = orb.GetComponent<Collider>();
        if (orbCollider != null) UnityEngine.Object.DestroyImmediate(orbCollider);

        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            var root = Cube(parent, "Suspended root rib", new Vector3(Mathf.Cos(angle) * 6.8f, 6.4f, Mathf.Sin(angle) * 6.8f),
                new Vector3(0.38f, 5.4f, 0.48f), i % 2 == 0 ? mats.moss : mats.wood, false);
            root.transform.localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
        }

        Cube(parent, "Final turn glyph", new Vector3(5.4f, 0.12f, 0f), new Vector3(1.7f, 0.035f, 1.7f), mats.glow, false);
        for (int i = 0; i < 3; i++)
            Cube(parent, "Three turn markers", new Vector3(5.4f - 0.42f * i, 0.16f, 0f), new Vector3(0.15f, 0.045f, 0.52f), mats.paper, false);
    }

    private static void BuildInscription(Transform room, int index, SliceMaterials mats)
    {
        string[] notes =
        {
            "DON'T MOVE THE CHAIR.\nTHE ROOM MOVES AROUND IT.",
            "WE FILED THE YEARS\nBY WHAT WE COULDN'T SAY.",
            "LET THE ROOM TURN.\nIT KNOWS THE WAY HOME."
        };

        var plaque = Cube(room, "Handwritten memory plaque", new Vector3(0, 3.25f, -7.62f),
            new Vector3(5.8f, 1.9f, 0.16f), mats.trim, false);
        plaque.transform.localPosition = new Vector3(-2.6f, 3.25f, -7.6f);
        var textObject = new GameObject("Memory fragment");
        textObject.transform.SetParent(room, false);
        textObject.transform.localPosition = new Vector3(-2.6f, 3.55f, -7.49f);
        textObject.transform.localRotation = Quaternion.identity;
        var text = textObject.AddComponent<TMPro.TextMeshPro>();
        text.text = notes[index];
        text.fontSize = 0.36f;
        text.color = new Color(0.88f, 0.84f, 0.72f, 1f);
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.textWrappingMode = TMPro.TextWrappingModes.Normal;
        text.rectTransform.sizeDelta = new Vector2(5.2f, 1.3f);
        text.GetComponent<MeshRenderer>().sharedMaterial = TMPro.TMP_Settings.defaultFontAsset.material;
    }

    private static void BuildRoomLight(Transform room, int index)
    {
        var lightObject = new GameObject("Warm pool of remembered light");
        lightObject.transform.SetParent(room, false);
        lightObject.transform.localPosition = index == 2 ? new Vector3(0, 6.9f, -0.5f) : new Vector3(0, 6.6f, 1.6f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 11f;
        light.intensity = 1.15f;
        light.color = new Color(1f, 0.77f, 0.48f);
        light.shadows = LightShadows.Soft;
    }

    private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, bool trigger)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (trigger)
        {
            var collider = go.GetComponent<BoxCollider>();
            collider.isTrigger = true;
        }
        return go;
    }

    private static void ConfigureDoors(WorldRotation rotation)
    {
        var doors = rotation.worldRoot.GetComponentsInChildren<DoorTeleport>(true).OrderBy(d => d.transform.position.x).ToArray();
        string[] messages =
        {
            "The pale stair is still upright. Roll the room right before crossing.",
            "The archive stair is still folded. Tilt the room forward before crossing."
        };
        for (int i = 0; i < doors.Length; i++)
        {
            doors[i].rotationsRequired = 1;
            doors[i].lockedMessage = messages[Mathf.Min(i, messages.Length - 1)];
            var position = rotation.worldRoot.InverseTransformPoint(doors[i].transform.position);
            position.z = 8.1f;
            doors[i].transform.position = rotation.worldRoot.TransformPoint(position);
        }
    }

    private static void AddEnding(WorldRotation rotation)
    {
        var existing = rotation.worldRoot.GetComponentInChildren<LevelEnding>(true);
        if (existing != null)
            return;

        var ending = new GameObject("The final threshold — press V");
        ending.transform.SetParent(rotation.worldRoot, false);
        ending.transform.localPosition = new Vector3(44f, 1.35f, 7.7f);
        var trigger = ending.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(2.3f, 3f, 1.3f);
        ending.AddComponent<LevelEnding>();
    }

    private static void ConfigureHud(WorldRotation rotation)
    {
        var old = GameObject.Find("Quiet guidance");
        if (old != null)
            UnityEngine.Object.DestroyImmediate(old);

        if (rotation.GetComponent<RotationHUD>() == null)
            rotation.gameObject.AddComponent<RotationHUD>();
    }

    private sealed class SliceMaterials
    {
        public readonly Material stone = MaterialAt("M_QuietStone");
        public readonly Material trim = MaterialAt("M_AgedTrim");
        public readonly Material paper = MaterialAt("M_OldPaper");
        public readonly Material glow = MaterialAt("M_DoorLight");
        public readonly Material moss = MaterialAt("M_Moss");
        public readonly Material wood = MaterialAt("M_DeadWood");
        public readonly Material water = MaterialAt("M_StillWater");

        private static Material MaterialAt(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"Assets/OutOfPlaceSlice/Materials/{name}.mat");
    }
}
