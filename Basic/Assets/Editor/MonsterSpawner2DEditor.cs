using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class MonsterSpawner2DEditor : EditorWindow
{
    private DefaultAsset prefabsFolder;
    private float spawnInterval = 5f;
    private Vector2 spawnAreaMin = new Vector2(-10f, -10f);
    private Vector2 spawnAreaMax = new Vector2(10f, 10f);
    private float checkRadius = 0.8f;
    private int selectedLayerMask = 0;

    [MenuItem("Tools/Monster Spawner 2D Setup Window")]
    public static void ShowWindow()
    {
        GetWindow<MonsterSpawner2DEditor>("Monster Spawner 2D");
    }

    private void OnEnable()
    {
        // Assets/prefabs (소문자) 또는 Assets/Prefabs 자동 탐색
        if (AssetDatabase.IsValidFolder("Assets/prefabs"))
        {
            prefabsFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/prefabs");
        }
        else if (AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            prefabsFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/Prefabs");
        }
    }

    private void OnGUI()
    {
        GUILayout.Label("MonsterSpawner2D 씬 자동 배치 에디터", EditorStyles.boldLabel);
        EditorGUILayout.Space(10);

        prefabsFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Prefabs 폴더",
            prefabsFolder,
            typeof(DefaultAsset),
            false
        );

        EditorGUILayout.Space(10);
        GUILayout.Label("스포너 초기 설정값", EditorStyles.boldLabel);

        spawnInterval = EditorGUILayout.FloatField("소환 주기 (초)", spawnInterval);
        spawnAreaMin = EditorGUILayout.Vector2Field("스폰 영역 최소 (Min)", spawnAreaMin);
        spawnAreaMax = EditorGUILayout.Vector2Field("스폰 영역 최대 (Max)", spawnAreaMax);
        checkRadius = EditorGUILayout.FloatField("빈자리 검사 반경", checkRadius);
        selectedLayerMask = EditorGUILayout.MaskField("장애물 레이어 (Obstacle)", selectedLayerMask, GetLayerNames());

        EditorGUILayout.Space(15);

        if (GUILayout.Button("프리팹 검색 및 씬에 스포너 배치", GUILayout.Height(35)))
        {
            PlaceSpawnerInScene();
        }
    }

    private string[] GetLayerNames()
    {
        string[] layers = new string[32];
        for (int i = 0; i < 32; i++)
        {
            string layerName = LayerMask.LayerToName(i);
            layers[i] = string.IsNullOrEmpty(layerName) ? $"Layer {i}" : layerName;
        }
        return layers;
    }

    private void PlaceSpawnerInScene()
    {
        string folderPath = prefabsFolder != null ? AssetDatabase.GetAssetPath(prefabsFolder) : "Assets/prefabs";

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            EditorUtility.DisplayDialog("오류", $"유효한 폴더가 아닙니다: {folderPath}", "확인");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
        List<GameObject> foundPrefabs = new List<GameObject>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                foundPrefabs.Add(prefab);
            }
        }

        if (foundPrefabs.Count == 0)
        {
            EditorUtility.DisplayDialog("알림", $"'{folderPath}' 폴더 안에 프리팹이 없습니다.", "확인");
            return;
        }

        GameObject spawnerObj = new GameObject("MonsterSpawner2D");
        MonsterSpawner2D spawner = spawnerObj.AddComponent<MonsterSpawner2D>();

        SerializedObject so = new SerializedObject(spawner);

        int count = Mathf.Min(foundPrefabs.Count, 4);
        SerializedProperty prefabsProp = so.FindProperty("monsterPrefabs");
        prefabsProp.arraySize = count;
        for (int i = 0; i < count; i++)
        {
            prefabsProp.GetArrayElementAtIndex(i).objectReferenceValue = foundPrefabs[i];
        }

        SerializedProperty intervalProp = so.FindProperty("spawnInterval");
        if (intervalProp != null) intervalProp.floatValue = spawnInterval;

        SerializedProperty minProp = so.FindProperty("spawnAreaMin");
        if (minProp != null) minProp.vector2Value = spawnAreaMin;

        SerializedProperty maxProp = so.FindProperty("spawnAreaMax");
        if (maxProp != null) maxProp.vector2Value = spawnAreaMax;

        SerializedProperty radiusProp = so.FindProperty("checkRadius");
        if (radiusProp != null) radiusProp.floatValue = checkRadius;

        SerializedProperty layerProp = so.FindProperty("obstacleLayer");
        if (layerProp != null) layerProp.intValue = selectedLayerMask;

        so.ApplyModifiedProperties();

        Undo.RegisterCreatedObjectUndo(spawnerObj, "Create MonsterSpawner2D");
        Selection.activeGameObject = spawnerObj;

        Debug.Log($"'MonsterSpawner2D'가 씬에 배치되었으며 '{folderPath}'에서 찾은 {count}개의 프리팹이 연결되었습니다.");
    }
}
