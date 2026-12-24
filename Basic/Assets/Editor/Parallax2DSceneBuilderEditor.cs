using UnityEditor;
using UnityEngine;

/// <summary>
/// [Unity 2D 5단계 패럴랙스 & 무한 하늘 공간 에디터 전용 빌더]
/// - 이 파일은 반드시 Assets/Editor 폴더 안에 위치해야 빌드 시 오류 없이 동작합니다.
/// - 실행 메뉴: [Tools -> 2D Parallax Scene Builder -> Open Builder Window] 또는 [Build Infinite Sky Bird Scene]
/// </summary>
public class Parallax2DSceneBuilderEditor : EditorWindow
{
    private float sectionWidth = 24f;
    private float skyFlowSpeed = -0.35f;
    private float cloudFlowSpeed = -1.1f;
    private BirdPlayerController.ControlScheme defaultControlScheme = BirdPlayerController.ControlScheme.FreeFlight_WASD_Space;

    [MenuItem("Tools/2D Parallax Scene Builder/Open Builder Window")]
    public static void ShowWindow()
    {
        GetWindow<Parallax2DSceneBuilderEditor>("2D Sky Builder");
    }

    private void OnGUI()
    {
        GUILayout.Label("2D 5-Layer Infinite Sky Scene Builder", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        sectionWidth = EditorGUILayout.FloatField("무한 섹션 가로 폭 (Unit Width)", sectionWidth);
        skyFlowSpeed = EditorGUILayout.FloatField("하늘 공간 흐름 속도", skyFlowSpeed);
        cloudFlowSpeed = EditorGUILayout.FloatField("구름 바람 흐름 속도", cloudFlowSpeed);
        defaultControlScheme = (BirdPlayerController.ControlScheme)EditorGUILayout.EnumPopup("플레이어 입력 방식", defaultControlScheme);

        EditorGUILayout.Space();
        if (GUILayout.Button("Build Infinite Sky Bird Scene (씬 자동 생성)", GUILayout.Height(36)))
        {
            BuildScene(sectionWidth, skyFlowSpeed, cloudFlowSpeed, defaultControlScheme);
        }
    }

    [MenuItem("Tools/2D Parallax Scene Builder/Build Infinite Sky Bird Scene")]
    public static void BuildSceneDefault()
    {
        BuildScene(24f, -0.35f, -1.1f, BirdPlayerController.ControlScheme.FreeFlight_WASD_Space);
    }

    public static void BuildScene(
        float unitWidth,
        float skyAutoScrollSpeed,
        float cloudAutoScrollSpeed,
        BirdPlayerController.ControlScheme controlScheme)
    {
        string[] layerNames = new string[]
        {
            "FarBackground",
            "Background",
            "Midground",
            "Playfield",
            "Foreground"
        };
        EnsureSortingLayers(layerNames);

        GameObject existing = GameObject.Find("Generated_Infinite_Sky_World");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject worldRoot = new GameObject("Generated_Infinite_Sky_World");
        Undo.RegisterCreatedObjectUndo(worldRoot, "Create 2D Infinite Sky World");

        Sprite squareSprite = CreatePrimitiveSprite("Square");
        Sprite circleSprite = CreatePrimitiveSprite("Circle");
        Sprite triangleSprite = CreatePrimitiveSprite("Triangle");

        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        mainCam.orthographic = true;
        mainCam.orthographicSize = 5.5f;
        mainCam.transform.position = new Vector3(0f, 0.5f, -10f);
        mainCam.backgroundColor = new Color(0.45f, 0.78f, 0.98f);

        // [1단계] FarBackground (원경)
        GameObject farBgLayer = CreateInfiniteLayerRoot(worldRoot.transform, "1_FarBackground_Sky", 0.08f, unitWidth, skyAutoScrollSpeed);
        for (int i = -1; i <= 1; i++)
        {
            GameObject section = CreateSectionContainer(farBgLayer.transform, $"SkySection_{i}", i * unitWidth);
            CreateShape(section.transform, "Sky_Top", squareSprite, new Vector3(0f, 4.5f, 0f), new Vector3(unitWidth + 0.2f, 4.5f, 1f), new Color(0.32f, 0.68f, 0.96f), "FarBackground", -12);
            CreateShape(section.transform, "Sky_Mid", squareSprite, new Vector3(0f, 0.5f, 0f), new Vector3(unitWidth + 0.2f, 4.5f, 1f), new Color(0.50f, 0.82f, 0.99f), "FarBackground", -11);
            CreateShape(section.transform, "Sky_Horizon", squareSprite, new Vector3(0f, -2.5f, 0f), new Vector3(unitWidth + 0.2f, 3.0f, 1f), new Color(0.75f, 0.92f, 1.0f), "FarBackground", -10);

            CreateCloudCluster(section.transform, "FarCloud_A", circleSprite, new Vector3(-7f, 3.6f, 0f), 0.75f, "FarBackground", -4, 0.2f);
            CreateCloudCluster(section.transform, "FarCloud_B", circleSprite, new Vector3(3f, 4.2f, 0f), 0.65f, "FarBackground", -4, 0.15f);
            CreateCloudCluster(section.transform, "FarCloud_C", circleSprite, new Vector3(9f, 2.8f, 0f), 0.80f, "FarBackground", -4, 0.25f);
        }

        GameObject sunRoot = CreateInfiniteLayerRoot(worldRoot.transform, "1_FarBackground_Sun", 0.02f, 0f, 0f);
        GameObject sunGlow = CreateShape(sunRoot.transform, "Sun_Glow", circleSprite, new Vector3(6.0f, 3.8f, 0f), new Vector3(3.4f, 3.4f, 1f), new Color(1f, 0.95f, 0.55f, 0.35f), "FarBackground", -8);
        GameObject sunCore = CreateShape(sunRoot.transform, "Sun_Core", circleSprite, new Vector3(6.0f, 3.8f, 0f), new Vector3(2.1f, 2.1f, 1f), new Color(1f, 0.90f, 0.25f, 1f), "FarBackground", -7);
        sunGlow.AddComponent<AmbientFloatMover>().Configure(0.12f, 1.2f, 0f, 0.08f);
        sunCore.AddComponent<AmbientFloatMover>().Configure(0.12f, 1.2f, 0f, 0f);

        // [2단계] Background (배경)
        GameObject bgLayer = CreateInfiniteLayerRoot(worldRoot.transform, "2_Background_Mountains", 0.28f, unitWidth, 0f);
        for (int i = -1; i <= 1; i++)
        {
            GameObject section = CreateSectionContainer(bgLayer.transform, $"MountainSection_{i}", i * unitWidth);
            CreateShape(section.transform, "Mountain_Left", triangleSprite, new Vector3(-6f, -0.4f, 0f), new Vector3(12f, 7.8f, 1f), new Color(0.36f, 0.52f, 0.70f), "Background", 0);
            CreateShape(section.transform, "Mountain_Snow_Left", triangleSprite, new Vector3(-6f, 2.2f, 0f), new Vector3(3.9f, 2.6f, 1f), new Color(0.95f, 0.98f, 1f), "Background", 1);

            CreateShape(section.transform, "Mountain_Right", triangleSprite, new Vector3(5f, -0.7f, 0f), new Vector3(14f, 7.0f, 1f), new Color(0.30f, 0.45f, 0.63f), "Background", 2);
            CreateShape(section.transform, "Mountain_Snow_Right", triangleSprite, new Vector3(5f, 1.65f, 0f), new Vector3(4.5f, 2.3f, 1f), new Color(0.92f, 0.96f, 1f), "Background", 3);
        }

        GameObject movingCloudLayer = CreateInfiniteLayerRoot(worldRoot.transform, "2_Background_DriftingClouds", 0.35f, unitWidth, cloudAutoScrollSpeed);
        for (int i = -1; i <= 1; i++)
        {
            GameObject section = CreateSectionContainer(movingCloudLayer.transform, $"CloudSection_{i}", i * unitWidth);
            CreateCloudCluster(section.transform, "DriftCloud_1", circleSprite, new Vector3(-8f, 2.5f, 0f), 1.05f, "Background", 6, 0.1f);
            CreateCloudCluster(section.transform, "DriftCloud_2", circleSprite, new Vector3(0f, 3.3f, 0f), 0.90f, "Background", 6, 0.12f);
            CreateCloudCluster(section.transform, "DriftCloud_3", circleSprite, new Vector3(8f, 2.1f, 0f), 1.15f, "Background", 6, 0.08f);
        }

        // [3단계] Midground (중경)
        GameObject midLayer = CreateInfiniteLayerRoot(worldRoot.transform, "3_Midground_Hills", 0.58f, unitWidth, 0f);
        for (int i = -1; i <= 1; i++)
        {
            GameObject section = CreateSectionContainer(midLayer.transform, $"HillSection_{i}", i * unitWidth);
            CreateShape(section.transform, "Hill_A", circleSprite, new Vector3(-6f, -4.1f, 0f), new Vector3(15f, 6.8f, 1f), new Color(0.32f, 0.70f, 0.42f), "Midground", 0);
            CreateShape(section.transform, "Hill_B", circleSprite, new Vector3(6f, -4.3f, 0f), new Vector3(16f, 6.4f, 1f), new Color(0.25f, 0.62f, 0.35f), "Midground", 1);

            CreateTree(section.transform, "Tree_1", squareSprite, triangleSprite, new Vector3(-7f, -2.0f, 0f), 0.95f, "Midground", 3);
            CreateTree(section.transform, "Tree_2", squareSprite, triangleSprite, new Vector3(-1f, -2.2f, 0f), 1.15f, "Midground", 3);
            CreateTree(section.transform, "Tree_3", squareSprite, triangleSprite, new Vector3(6.5f, -2.1f, 0f), 1.0f, "Midground", 3);
        }

        // [4단계] Playfield (주경/플레이 영역)
        GameObject playfieldRoot = new GameObject("4_Playfield");
        playfieldRoot.transform.SetParent(worldRoot.transform);

        GameObject groundLayer = CreateInfiniteLayerRoot(playfieldRoot.transform, "Playfield_InfiniteGround", 1.0f, unitWidth, 0f);
        for (int i = -1; i <= 1; i++)
        {
            GameObject section = CreateSectionContainer(groundLayer.transform, $"GroundSection_{i}", i * unitWidth);
            CreateShape(section.transform, "Dirt", squareSprite, new Vector3(0f, -4.4f, 0f), new Vector3(unitWidth + 0.1f, 2.4f, 1f), new Color(0.45f, 0.30f, 0.18f), "Playfield", 0);
            CreateShape(section.transform, "Grass", squareSprite, new Vector3(0f, -3.1f, 0f), new Vector3(unitWidth + 0.1f, 0.38f, 1f), new Color(0.22f, 0.74f, 0.28f), "Playfield", 1);
            CreateShape(section.transform, "Pebble_1", circleSprite, new Vector3(-5f, -3.6f, 0f), new Vector3(0.5f, 0.35f, 1f), new Color(0.55f, 0.55f, 0.58f), "Playfield", 2);
            CreateShape(section.transform, "Pebble_2", circleSprite, new Vector3(4f, -3.8f, 0f), new Vector3(0.65f, 0.4f, 1f), new Color(0.50f, 0.50f, 0.54f), "Playfield", 2);
        }

        GameObject birdPlayer = CreateBirdPlayer(playfieldRoot.transform, circleSprite, triangleSprite, controlScheme);

        CameraFollow2D camFollow = mainCam.gameObject.GetComponent<CameraFollow2D>();
        if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<CameraFollow2D>();
        camFollow.target = birdPlayer.transform;

        // [5단계] Foreground (전경)
        GameObject fgLayer = CreateInfiniteLayerRoot(worldRoot.transform, "5_Foreground_Bushes", 1.38f, unitWidth, 0f);
        for (int i = -1; i <= 1; i++)
        {
            GameObject section = CreateSectionContainer(fgLayer.transform, $"ForegroundSection_{i}", i * unitWidth);
            CreateShape(section.transform, "ForeBush_1", circleSprite, new Vector3(-8f, -4.6f, 0f), new Vector3(3.8f, 2.3f, 1f), new Color(0.10f, 0.35f, 0.18f), "Foreground", 0);
            CreateShape(section.transform, "ForeBush_2", circleSprite, new Vector3(1f, -4.7f, 0f), new Vector3(4.5f, 2.5f, 1f), new Color(0.08f, 0.28f, 0.14f), "Foreground", 1);
            CreateShape(section.transform, "ForeGrass_1", triangleSprite, new Vector3(8f, -4.3f, 0f), new Vector3(1.6f, 2.2f, 1f), new Color(0.12f, 0.42f, 0.20f), "Foreground", 2);
        }

        Selection.activeGameObject = birdPlayer;
        Debug.Log("[2D Infinite Sky Builder] 개별 MonoBehaviour 클래스 분리 버전 씬 생성 완료!");
    }

    private static GameObject CreateInfiniteLayerRoot(Transform parent, string name, float parallaxFactor, float unitWidth, float autoScrollSpeedX)
    {
        GameObject layerObj = new GameObject(name);
        layerObj.transform.SetParent(parent);
        InfiniteParallaxLayer2D parallax = layerObj.AddComponent<InfiniteParallaxLayer2D>();
        parallax.parallaxFactor = parallaxFactor;
        parallax.unitWidth = unitWidth;
        parallax.autoScrollSpeedX = autoScrollSpeedX;
        return layerObj;
    }

    private static GameObject CreateSectionContainer(Transform parent, string name, float localX)
    {
        GameObject sec = new GameObject(name);
        sec.transform.SetParent(parent);
        sec.transform.localPosition = new Vector3(localX, 0f, 0f);
        return sec;
    }

    private static GameObject CreateShape(Transform parent, string name, Sprite sprite, Vector3 localPos, Vector3 scale, Color color, string sortingLayer, int orderInLayer)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = orderInLayer;
        return go;
    }

    private static void CreateCloudCluster(Transform parent, string name, Sprite circleSprite, Vector3 pos, float scaleMultiplier, string sortingLayer, int order, float bobAmp)
    {
        GameObject cluster = new GameObject(name);
        cluster.transform.SetParent(parent);
        cluster.transform.localPosition = pos;
        cluster.transform.localScale = Vector3.one * scaleMultiplier;

        Color cloudColor = new Color(1f, 1f, 1f, 0.92f);
        CreateShape(cluster.transform, "Part_Center", circleSprite, new Vector3(0f, 0.15f, 0f), new Vector3(1.9f, 1.25f, 1f), cloudColor, sortingLayer, order);
        CreateShape(cluster.transform, "Part_Left", circleSprite, new Vector3(-0.85f, -0.05f, 0f), new Vector3(1.35f, 0.9f, 1f), cloudColor, sortingLayer, order);
        CreateShape(cluster.transform, "Part_Right", circleSprite, new Vector3(0.9f, -0.05f, 0f), new Vector3(1.45f, 0.95f, 1f), cloudColor, sortingLayer, order);

        AmbientFloatMover mover = cluster.AddComponent<AmbientFloatMover>();
        mover.Configure(bobAmp, 1.1f, 0f, 0f);
    }

    private static void CreateTree(Transform parent, string name, Sprite squareSprite, Sprite triangleSprite, Vector3 pos, float scaleMultiplier, string sortingLayer, int order)
    {
        GameObject tree = new GameObject(name);
        tree.transform.SetParent(parent);
        tree.transform.localPosition = pos;
        tree.transform.localScale = Vector3.one * scaleMultiplier;

        CreateShape(tree.transform, "Trunk", squareSprite, new Vector3(0f, 0f, 0f), new Vector3(0.35f, 1.2f, 1f), new Color(0.45f, 0.28f, 0.15f), sortingLayer, order);
        CreateShape(tree.transform, "Leaves_Bottom", triangleSprite, new Vector3(0f, 0.9f, 0f), new Vector3(1.6f, 1.4f, 1f), new Color(0.18f, 0.52f, 0.25f), sortingLayer, order + 1);
        CreateShape(tree.transform, "Leaves_Top", triangleSprite, new Vector3(0f, 1.6f, 0f), new Vector3(1.2f, 1.2f, 1f), new Color(0.22f, 0.60f, 0.30f), sortingLayer, order + 2);
    }

    private static GameObject CreateBirdPlayer(Transform parent, Sprite circleSprite, Sprite triangleSprite, BirdPlayerController.ControlScheme controlScheme)
    {
        GameObject bird = new GameObject("Player_Bird");
        bird.transform.SetParent(parent);
        bird.transform.position = new Vector3(0f, 0.8f, 0f);

        CreateShape(bird.transform, "Body", circleSprite, Vector3.zero, new Vector3(1.1f, 0.85f, 1f), new Color(1f, 0.82f, 0.15f), "Playfield", 10);
        CreateShape(bird.transform, "Head", circleSprite, new Vector3(0.42f, 0.25f, 0f), new Vector3(0.65f, 0.65f, 1f), new Color(1f, 0.86f, 0.22f), "Playfield", 11);
        CreateShape(bird.transform, "Eye", circleSprite, new Vector3(0.55f, 0.32f, 0f), new Vector3(0.14f, 0.14f, 1f), Color.black, "Playfield", 12);

        GameObject beak = CreateShape(bird.transform, "Beak", triangleSprite, new Vector3(0.82f, 0.22f, 0f), new Vector3(0.32f, 0.38f, 1f), new Color(1f, 0.45f, 0.10f), "Playfield", 10);
        beak.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);

        GameObject tail = CreateShape(bird.transform, "Tail", triangleSprite, new Vector3(-0.62f, 0.08f, 0f), new Vector3(0.42f, 0.48f, 1f), new Color(0.95f, 0.68f, 0.10f), "Playfield", 9);
        tail.transform.localRotation = Quaternion.Euler(0f, 0f, 65f);

        GameObject wingPivot = new GameObject("Wing_Pivot");
        wingPivot.transform.SetParent(bird.transform);
        wingPivot.transform.localPosition = new Vector3(-0.05f, 0.08f, 0f);
        GameObject wing = CreateShape(wingPivot.transform, "Wing", triangleSprite, new Vector3(-0.1f, -0.22f, 0f), new Vector3(0.55f, 0.65f, 1f), new Color(0.95f, 0.65f, 0.08f), "Playfield", 13);
        wing.transform.localRotation = Quaternion.Euler(0f, 0f, 160f);

        BirdPlayerController controller = bird.AddComponent<BirdPlayerController>();
        controller.wingPivot = wingPivot.transform;
        controller.controlScheme = controlScheme;

        return bird;
    }

    private static void EnsureSortingLayers(string[] layerNames)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");

        foreach (string layerName in layerNames)
        {
            bool exists = false;
            for (int i = 0; i < sortingLayers.arraySize; i++)
            {
                SerializedProperty t = sortingLayers.GetArrayElementAtIndex(i);
                if (t.FindPropertyRelative("name").stringValue.Equals(layerName))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                sortingLayers.InsertArrayElementAtIndex(sortingLayers.arraySize);
                SerializedProperty newLayer = sortingLayers.GetArrayElementAtIndex(sortingLayers.arraySize - 1);
                newLayer.FindPropertyRelative("name").stringValue = layerName;
                newLayer.FindPropertyRelative("uniqueID").intValue = layerName.GetHashCode();
            }
        }
        tagManager.ApplyModifiedProperties();
    }

    private static Sprite CreatePrimitiveSprite(string shapeType)
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] colors = new Color[size * size];

        float center = (size - 1) * 0.5f;
        float radius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = false;
                if (shapeType == "Square")
                {
                    inside = true;
                }
                else if (shapeType == "Circle")
                {
                    float dx = x - center;
                    float dy = y - center;
                    inside = (dx * dx + dy * dy) <= (radius * radius);
                }
                else if (shapeType == "Triangle")
                {
                    float nx = (float)x / (size - 1);
                    float ny = (float)y / (size - 1);
                    float halfWidthAtY = 0.5f * (1f - ny);
                    inside = Mathf.Abs(nx - 0.5f) <= halfWidthAtY;
                }
                colors[y * size + x] = inside ? Color.white : Color.clear;
            }
        }

        tex.SetPixels(colors);
        tex.Apply();

        string dir = "Assets/GeneratedPrimitiveSprites";
        if (!AssetDatabase.IsValidFolder(dir))
        {
            AssetDatabase.CreateFolder("Assets", "GeneratedPrimitiveSprites");
        }
        string path = $"{dir}/Primitive_{shapeType}.png";
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 128f;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
