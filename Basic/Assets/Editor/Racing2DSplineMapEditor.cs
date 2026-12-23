using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class Racing2DSplineMapEditor : EditorWindow
{
    [MenuItem("Tools/2D 스플라인 서킷 레이싱 자동 생성")]
    public static void BuildSplineCircuitMap()
    {
        EnsureFolder("Assets", "CarData");
        EnsureFolder("Assets", "CarSprites");
        EnsureFolder("Assets", "CarPrefabs");

        Sprite squareSprite = CreateAndSaveSquareSprite("Assets/CarSprites/CarSquareSprite.png");
        Sprite circleSprite = CreateAndSaveCircleSprite("Assets/CarSprites/DecoCircleSprite.png");
        Material lineMat = CreateOrLoadLineMaterial("Assets/CarSprites/TrackLineMat.mat");

        // 1. 기존 오브젝트 정리 후 루트 생성
        GameObject existing = GameObject.Find("2D_Spline_Racing_World");
        if (existing != null) DestroyImmediate(existing);

        GameObject root = new GameObject("2D_Spline_Racing_World");

        // 2. 스플라인 트랙 데이터 오브젝트 생성
        GameObject trackObj = new GameObject("SplineTrack");
        trackObj.transform.SetParent(root.transform);
        SplineTrack2D spline = trackObj.AddComponent<SplineTrack2D>();
        spline.RebuildSpline();

        // 3. 화려한 다중 레이어 스플라인 도로 렌더링 (외곽 연석 + 아스팔트 + 중앙 점선 + 네온 가이드)
        CreateTrackLineLayer(trackObj.transform, spline.sampledPoints, "Road_Curb_Outer", spline.roadWidth + 0.55f, new Color(0.85f, 0.18f, 0.22f), lineMat, -4, false);
        CreateTrackLineLayer(trackObj.transform, spline.sampledPoints, "Road_Curb_White", spline.roadWidth + 0.35f, new Color(0.95f, 0.95f, 0.95f), lineMat, -3, false);
        CreateTrackLineLayer(trackObj.transform, spline.sampledPoints, "Road_Asphalt", spline.roadWidth, new Color(0.16f, 0.17f, 0.20f), lineMat, -2, false);
        CreateTrackLineLayer(trackObj.transform, spline.sampledPoints, "Road_CenterLine", 0.08f, new Color(1f, 0.85f, 0.2f, 0.85f), lineMat, -1, false);

        // 좌/우 네온 트랙 경계선 추가
        List<Vector3> leftEdge = OffsetSplinePoints(spline.sampledPoints, -spline.roadWidth * 0.48f);
        List<Vector3> rightEdge = OffsetSplinePoints(spline.sampledPoints, spline.roadWidth * 0.48f);
        CreateTrackLineLayer(trackObj.transform, leftEdge, "Neon_Border_Left", 0.07f, new Color(0.1f, 0.9f, 1f), lineMat, 0, false);
        CreateTrackLineLayer(trackObj.transform, rightEdge, "Neon_Border_Right", 0.07f, new Color(1f, 0.2f, 0.75f), lineMat, 0, false);

        // 4. 서킷 주변 화려한 환경 오브젝트(연석 블록, 관중석, 나무, 가로등) 자동 장식
        GameObject decoGroup = new GameObject("Environment_Decorations");
        decoGroup.transform.SetParent(root.transform);
        DecorateCircuitEnvironment(decoGroup.transform, spline, squareSprite, circleSprite);

        // 5. 결승선 (스플라인 0번 지점 기준 위치 및 진행 방향 자동 정렬)
        Vector3 startPos = spline.sampledPoints[0];
        Vector3 startDir = spline.GetTangentAtIndex(0);
        float startAngle = Mathf.Atan2(startDir.y, startDir.x) * Mathf.Rad2Deg - 90f;

        GameObject finishLine = CreateCheckeredFinishLine(root.transform, squareSprite, startPos, startAngle, spline.roadWidth);

        // 6. 4종 차량 ScriptableObject 및 프리팹 생성 후 스플라인 출발선에 배치
        CarStatData[] carDataList = new CarStatData[]
        {
            CreateOrLoadCarData("Assets/CarData", "Player_Balanced", new Color(0.15f, 1f, 0.4f), new Vector3(0.45f, 0.9f, 1f), 7.2f, 175f, 130f, 1.15f, 0f),
            CreateOrLoadCarData("Assets/CarData", "AI_Speedster", new Color(1f, 0.25f, 0.25f), new Vector3(0.42f, 1.05f, 1f), 7.8f, 145f, 110f, 0.8f, 0.6f),
            CreateOrLoadCarData("Assets/CarData", "AI_DriftMaster", new Color(0.2f, 0.85f, 1f), new Vector3(0.5f, 0.85f, 1f), 6.9f, 200f, 120f, 1.5f, 0.3f),
            CreateOrLoadCarData("Assets/CarData", "AI_EcoRunner", new Color(1f, 0.85f, 0.15f), new Vector3(0.45f, 0.9f, 1f), 6.4f, 165f, 170f, 1.25f, -0.3f)
        };

        float[] laneOffsets = new float[] { -0.9f, -0.3f, 0.3f, 0.9f };
        Vector3 rightNormal = new Vector3(startDir.y, -startDir.x, 0f);

        for (int i = 0; i < carDataList.Length; i++)
        {
            CarStatData data = carDataList[i];
            string prefabPath = $"Assets/CarPrefabs/Car_{data.carName}.prefab";

            GameObject tempCar = new GameObject("Car_" + data.carName);
            SpriteRenderer sr = tempCar.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = data.carColor;
            sr.sortingOrder = 3;
            tempCar.transform.localScale = data.carScale;

            // 차량에 화려한 주행 궤적(TrailRenderer) 추가
            TrailRenderer trail = tempCar.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.startWidth = 0.25f;
            trail.endWidth = 0.02f;
            trail.material = lineMat;
            trail.startColor = new Color(data.carColor.r, data.carColor.g, data.carColor.b, 0.6f);
            trail.endColor = new Color(data.carColor.r, data.carColor.g, data.carColor.b, 0f);
            trail.sortingOrder = 2;

            RacingCar2DCompetitor comp = tempCar.AddComponent<RacingCar2DCompetitor>();
            comp.isPlayer = (i == 0);
            comp.carData = data;
            comp.laneOffset = laneOffsets[i];
            comp.targetLaps = 3;

            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(tempCar, prefabPath);
            DestroyImmediate(tempCar);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
            instance.transform.SetParent(root.transform);

            // 결승선 바로 뒤(-startDir) 각 레인 위치에 정렬 배치
            Vector3 spawnPos = startPos - startDir * 0.9f + rightNormal * laneOffsets[i];
            instance.transform.position = spawnPos;
            instance.transform.rotation = Quaternion.Euler(0f, 0f, startAngle);

            RacingCar2DCompetitor instComp = instance.GetComponent<RacingCar2DCompetitor>();
            instComp.splineTrack = spline;
            instComp.finishLine = finishLine.transform;
        }

        // 7. 카메라 서킷 전체 뷰 및 잔디 배경색 설정
        if (Camera.main != null)
        {
            Camera.main.orthographic = true;
            Camera.main.orthographicSize = 8.5f;
            Camera.main.transform.position = new Vector3(-1.2f, 0.2f, -10f);
            Camera.main.backgroundColor = new Color(0.11f, 0.28f, 0.14f);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeGameObject = root;
        Debug.Log("화려한 2D 스플라인 서킷 레이싱 맵 생성 완료! WASD 또는 방향키로 초록색 차량을 조종하세요.");
    }

    private static void CreateTrackLineLayer(Transform parent, List<Vector3> points, string name, float width, Color color, Material mat, int sortingOrder, bool dashed)
    {
        GameObject lineObj = new GameObject(name);
        lineObj.transform.SetParent(parent);

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.positionCount = points.Count;
        lr.SetPositions(points.ToArray());
        lr.loop = true;
        lr.useWorldSpace = true;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.numCornerVertices = 6;
        lr.numCapVertices = 6;
        lr.material = mat;
        lr.startColor = color;
        lr.endColor = color;
        lr.sortingOrder = sortingOrder;
    }

    private static List<Vector3> OffsetSplinePoints(List<Vector3> points, float offset)
    {
        List<Vector3> result = new List<Vector3>(points.Count);
        int count = points.Count;
        for (int i = 0; i < count; i++)
        {
            Vector3 prev = points[(i - 1 + count) % count];
            Vector3 next = points[(i + 1) % count];
            Vector3 tangent = (next - prev).normalized;
            Vector3 right = new Vector3(tangent.y, -tangent.x, 0f);
            result.Add(points[i] + right * offset);
        }
        return result;
    }

    private static GameObject CreateCheckeredFinishLine(Transform parent, Sprite square, Vector3 pos, float angleZ, float width)
    {
        GameObject finishObj = new GameObject("FinishLine");
        finishObj.transform.SetParent(parent);
        finishObj.transform.position = pos;
        finishObj.transform.rotation = Quaternion.Euler(0f, 0f, angleZ);

        // 체크무늬 블록 생성
        int cols = 10;
        int rows = 2;
        float cellW = width / cols;
        float cellH = 0.22f;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                GameObject cell = new GameObject($"Check_{r}_{c}");
                cell.transform.SetParent(finishObj.transform);
                float localX = -width * 0.5f + cellW * (c + 0.5f);
                float localY = -cellH * 0.5f + cellH * r;
                cell.transform.localPosition = new Vector3(localX, localY, 0f);
                cell.transform.localScale = new Vector3(cellW, cellH, 1f);

                SpriteRenderer sr = cell.AddComponent<SpriteRenderer>();
                sr.sprite = square;
                sr.color = ((r + c) % 2 == 0) ? Color.white : Color.black;
                sr.sortingOrder = 1;
            }
        }
        return finishObj;
    }

    private static void DecorateCircuitEnvironment(Transform parent, SplineTrack2D spline, Sprite square, Sprite circle)
    {
        List<Vector3> pts = spline.sampledPoints;
        float safeRadius = spline.roadWidth * 0.72f;

        // 1) 트랙 외곽을 따라 관중석 및 타이어 방호벽 배치
        for (int i = 0; i < pts.Count; i += 14)
        {
            Vector3 tangent = spline.GetTangentAtIndex(i);
            Vector3 right = new Vector3(tangent.y, -tangent.x, 0f);
            float angleZ = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;

            Vector3 standPos = pts[i] + right * (spline.roadWidth * 0.78f);
            if (!IsNearTrack(standPos, pts, safeRadius))
            {
                GameObject stand = new GameObject("GrandStand_" + i);
                stand.transform.SetParent(parent);
                stand.transform.position = standPos;
                stand.transform.rotation = Quaternion.Euler(0f, 0f, angleZ);
                stand.transform.localScale = new Vector3(1.6f, 0.55f, 1f);

                SpriteRenderer sr = stand.AddComponent<SpriteRenderer>();
                sr.sprite = square;
                sr.color = new Color(0.35f, 0.42f, 0.55f);
                sr.sortingOrder = -1;
            }
        }

        // 2) 트랙 내/외부 잔디 위에 나무 및 조경 장식 배치
        System.Random rng = new System.Random(42);
        for (int i = 0; i < 65; i++)
        {
            float rx = Mathf.Lerp(-12.5f, 10.5f, (float)rng.NextDouble());
            float ry = Mathf.Lerp(-8.0f, 8.5f, (float)rng.NextDouble());
            Vector3 pos = new Vector3(rx, ry, 0f);

            if (!IsNearTrack(pos, pts, spline.roadWidth * 0.85f))
            {
                float size = Mathf.Lerp(0.45f, 1.05f, (float)rng.NextDouble());
                GameObject tree = new GameObject("Tree_" + i);
                tree.transform.SetParent(parent);
                tree.transform.position = pos;
                tree.transform.localScale = new Vector3(size, size, 1f);

                SpriteRenderer sr = tree.AddComponent<SpriteRenderer>();
                sr.sprite = circle;
                sr.color = (i % 2 == 0) ? new Color(0.08f, 0.38f, 0.14f) : new Color(0.14f, 0.48f, 0.18f);
                sr.sortingOrder = -1;
            }
        }
    }

    private static bool IsNearTrack(Vector3 pos, List<Vector3> trackPoints, float threshold)
    {
        float sqrThresh = threshold * threshold;
        for (int i = 0; i < trackPoints.Count; i++)
        {
            if ((trackPoints[i] - pos).sqrMagnitude < sqrThresh)
                return true;
        }
        return false;
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{folderName}"))
            AssetDatabase.CreateFolder(parent, folderName);
    }

    private static CarStatData CreateOrLoadCarData(string folder, string name, Color color, Vector3 scale, float maxSpeed, float turnSpeed, float fuel, float drift, float offset)
    {
        string assetPath = $"{folder}/{name}Data.asset";
        CarStatData data = AssetDatabase.LoadAssetAtPath<CarStatData>(assetPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<CarStatData>();
            AssetDatabase.CreateAsset(data, assetPath);
        }

        data.carName = name;
        data.carColor = color;
        data.carScale = scale;
        data.maxSpeed = maxSpeed;
        data.turnSpeed = turnSpeed;
        data.maxFuel = fuel;
        data.driftAbility = drift;
        data.startOffset = offset;

        EditorUtility.SetDirty(data);
        return data;
    }

    private static Material CreateOrLoadLineMaterial(string assetPath)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        return mat;
    }

    private static Sprite CreateAndSaveSquareSprite(string assetPath)
    {
        if (!System.IO.File.Exists(assetPath))
        {
            Texture2D tex = new Texture2D(32, 32);
            Color[] cols = new Color[32 * 32];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();

            System.IO.File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 32f;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite CreateAndSaveCircleSprite(string assetPath)
    {
        if (!System.IO.File.Exists(assetPath))
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size);
            Vector2 center = new Vector2(size / 2f, size / 2f);
            float radius = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    tex.SetPixel(x, y, dist <= radius ? Color.white : Color.clear);
                }
            }
            tex.Apply();

            System.IO.File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = size;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }
}
