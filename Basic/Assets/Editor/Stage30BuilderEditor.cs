#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 기존에 작성한 스크립트(Player, CameraFollow, DisappearingBlock, ShrinkingRectV2,
/// ClockHandBlock, BlockHealthBar, DamageBlock, HealthText)를 바탕으로
/// 난이도가 점점 올라가는 가로 30블럭 스테이지를 자동 생성하는 유니티 6 에디터 도구입니다.
/// 반드시 Assets/Editor/ 폴더 안에 넣어 사용하세요.
/// </summary>
public class Stage30BuilderEditor : EditorWindow
{
    private const string GeneratedFolder = "Assets/GeneratedStage";
    private const string SquareSpritePath = GeneratedFolder + "/StageSquare.png";
    private const string NoFrictionMatPath = GeneratedFolder + "/PlayerNoFriction.physicsMaterial2D";
    private const string StageRootName = "Stage_30Blocks";

    [Header("블럭 개수 / 크기 / 간격")]
    private int blockCount = 30;
    private Vector2 startPosition = new Vector2(0f, -2f);
    private float blockHeight = 0.7f;
    private float startWidth = 4.0f;
    private float endWidth = 2.0f;
    private float startGap = 1.2f;
    private float endGap = 3.0f;
    private bool useHeightWave = true;

    [Header("사라지는 블럭 (DisappearingBlock) 난이도 상승")]
    private float startDisappearDelay = 1.6f;
    private float endDisappearDelay = 0.30f;
    private float startRespawnTime = 2.0f;
    private float endRespawnTime = 4.5f;
    private bool disappearOnStep = true; // true: OnStep (밟자마자 카운트 시작), false: OnExit

    [Header("줄어드는 블럭 (ShrinkingRectV2) 난이도 상승")]
    private float startShrinkTime = 1.6f;
    private float endShrinkTime = 0.45f;
    private float startExpandTime = 1.4f;
    private float endExpandTime = 0.40f;
    private float startHoldLongTime = 0.9f;
    private float endHoldLongTime = 0.15f;
    private float startHoldShortTime = 0.3f;
    private float endHoldShortTime = 0.85f;
    private float startMinWidthRatio = 0.45f;
    private float endMinWidthRatio = 0.25f;

    [Header("초침 장애물 (ClockHandBlock) 난이도 상승")]
    private float startClockTickInterval = 1.0f;
    private float endClockTickInterval = 0.30f;
    private float startClockTickAngle = 15f;
    private float endClockTickAngle = 30f;

    [Header("데미지 블럭 (DamageBlock) 난이도 상승")]
    private float startDamage = 15f;
    private float endDamage = 30f;
    private float startDamageInterval = 0.6f;
    private float endDamageInterval = 0.25f;

    [Header("플레이어 / 카메라 / UI 설정")]
    private bool setupPlayerCameraAndUI = true;
    private bool reuseExistingPlayer = true;
    private bool replaceExistingStage = true;
    private bool updatePlayerSurviveTime = true;
    private float surviveTime = 35f;

    private Vector2 scrollPos;

    private enum BlockKind
    {
        SafeStart,
        Disappear,
        Shrink,
        Clock,
        Damage,
        Goal
    }

    [MenuItem("Tools/30블럭 스테이지 생성기")]
    public static void OpenWindow()
    {
        Stage30BuilderEditor window = GetWindow<Stage30BuilderEditor>("30블럭 스테이지 생성기");
        window.minSize = new Vector2(400f, 560f);
        window.Show();
    }

    [MenuItem("Tools/30블럭 스테이지 즉시 생성 (기본값)")]
    public static void GenerateWithDefaults()
    {
        Stage30BuilderEditor builder = CreateInstance<Stage30BuilderEditor>();
        try
        {
            builder.GenerateStage();
        }
        finally
        {
            DestroyImmediate(builder);
        }
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.LabelField("30블럭 연속 스테이지 자동 생성기 (Unity 6)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "앞(1번)에서 뒤(30번)로 갈수록 발판 폭이 좁아지고 간격이 넓어지며, " +
            "사라지는 시간·줄어드는 시간·초침 회전 간격·데미지 간격이 점점 짧아집니다.",
            MessageType.Info);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("1. 배치 / 크기 / 간격", EditorStyles.boldLabel);
        blockCount = EditorGUILayout.IntSlider("블럭 개수", blockCount, 5, 100);
        startPosition = EditorGUILayout.Vector2Field("시작 블럭 위치 (X, Y)", startPosition);
        blockHeight = EditorGUILayout.FloatField("블럭 높이", Mathf.Max(0.2f, blockHeight));
        startWidth = EditorGUILayout.FloatField("시작 가로 길이 (1번)", Mathf.Max(0.5f, startWidth));
        endWidth = EditorGUILayout.FloatField("끝 가로 길이 (마지막)", Mathf.Max(0.5f, endWidth));
        startGap = EditorGUILayout.FloatField("시작 간격", Mathf.Max(0.2f, startGap));
        endGap = EditorGUILayout.FloatField("끝 간격 (단일 점프 최대 약 3.8)", Mathf.Max(0.2f, endGap));
        useHeightWave = EditorGUILayout.Toggle("완만한 높낮이 변화", useHeightWave);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("2. 사라지는 블럭 (DisappearingBlock)", EditorStyles.boldLabel);
        disappearOnStep = EditorGUILayout.Toggle("밟는 즉시 카운트 (OnStep)", disappearOnStep);
        startDisappearDelay = EditorGUILayout.FloatField("사라짐 시간 - 시작(초)", Mathf.Max(0.05f, startDisappearDelay));
        endDisappearDelay = EditorGUILayout.FloatField("사라짐 시간 - 끝(초)", Mathf.Max(0.05f, endDisappearDelay));
        startRespawnTime = EditorGUILayout.FloatField("재생성 시간 - 시작(초)", Mathf.Max(0.2f, startRespawnTime));
        endRespawnTime = EditorGUILayout.FloatField("재생성 시간 - 끝(초)", Mathf.Max(0.2f, endRespawnTime));

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("3. 줄어드는 블럭 (ShrinkingRectV2)", EditorStyles.boldLabel);
        startShrinkTime = EditorGUILayout.FloatField("줄어듦 시간 - 시작(초)", Mathf.Max(0.1f, startShrinkTime));
        endShrinkTime = EditorGUILayout.FloatField("줄어듦 시간 - 끝(초)", Mathf.Max(0.1f, endShrinkTime));
        startExpandTime = EditorGUILayout.FloatField("늘어남 시간 - 시작(초)", Mathf.Max(0.1f, startExpandTime));
        endExpandTime = EditorGUILayout.FloatField("늘어남 시간 - 끝(초)", Mathf.Max(0.1f, endExpandTime));
        startHoldLongTime = EditorGUILayout.FloatField("긴 상태 유지 - 시작(초)", Mathf.Max(0f, startHoldLongTime));
        endHoldLongTime = EditorGUILayout.FloatField("긴 상태 유지 - 끝(초)", Mathf.Max(0f, endHoldLongTime));
        startHoldShortTime = EditorGUILayout.FloatField("짧은 상태 유지 - 시작(초)", Mathf.Max(0f, startHoldShortTime));
        endHoldShortTime = EditorGUILayout.FloatField("짧은 상태 유지 - 끝(초)", Mathf.Max(0f, endHoldShortTime));
        startMinWidthRatio = EditorGUILayout.Slider("최소 폭 비율 - 시작", startMinWidthRatio, 0.1f, 0.9f);
        endMinWidthRatio = EditorGUILayout.Slider("최소 폭 비율 - 끝", endMinWidthRatio, 0.1f, 0.9f);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("4. 초침 장애물 (ClockHandBlock)", EditorStyles.boldLabel);
        startClockTickInterval = EditorGUILayout.FloatField("틱 간격 - 시작(초)", Mathf.Max(0.08f, startClockTickInterval));
        endClockTickInterval = EditorGUILayout.FloatField("틱 간격 - 끝(초)", Mathf.Max(0.08f, endClockTickInterval));
        startClockTickAngle = EditorGUILayout.FloatField("1틱 회전 각도 - 시작(도)", Mathf.Max(1f, startClockTickAngle));
        endClockTickAngle = EditorGUILayout.FloatField("1틱 회전 각도 - 끝(도)", Mathf.Max(1f, endClockTickAngle));

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("5. 데미지 블럭 (DamageBlock)", EditorStyles.boldLabel);
        startDamage = EditorGUILayout.FloatField("데미지 - 시작", Mathf.Max(1f, startDamage));
        endDamage = EditorGUILayout.FloatField("데미지 - 끝", Mathf.Max(1f, endDamage));
        startDamageInterval = EditorGUILayout.FloatField("데미지 간격 - 시작(초)", Mathf.Max(0.05f, startDamageInterval));
        endDamageInterval = EditorGUILayout.FloatField("데미지 간격 - 끝(초)", Mathf.Max(0.05f, endDamageInterval));

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("6. 플레이어 / 카메라 / UI 자동 세팅", EditorStyles.boldLabel);
        setupPlayerCameraAndUI = EditorGUILayout.Toggle("Player / Camera / UI 함께 생성·연결", setupPlayerCameraAndUI);
        reuseExistingPlayer = EditorGUILayout.Toggle("기존 Player가 있으면 재사용", reuseExistingPlayer);
        updatePlayerSurviveTime = EditorGUILayout.Toggle("Player 버티기 시간 갱신", updatePlayerSurviveTime);
        surviveTime = EditorGUILayout.FloatField("버티기 시간 (초)", Mathf.Max(1f, surviveTime));
        replaceExistingStage = EditorGUILayout.Toggle("기존 Stage_30Blocks 교체", replaceExistingStage);

        EditorGUILayout.Space(10);
        GUI.backgroundColor = new Color(0.28f, 0.72f, 0.42f);
        if (GUILayout.Button("30블럭 스테이지 한 번에 생성", GUILayout.Height(38)))
        {
            GenerateStage();
        }

        GUI.backgroundColor = new Color(0.85f, 0.35f, 0.35f);
        if (GUILayout.Button("기존 Stage_30Blocks 삭제", GUILayout.Height(26)))
        {
            DeleteExistingStage();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndScrollView();
    }

    private void DeleteExistingStage()
    {
        GameObject existing = GameObject.Find(StageRootName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[Stage30Builder] 기존 " + StageRootName + " 오브젝트를 삭제했습니다.");
        }
        else
        {
            Debug.Log("[Stage30Builder] 삭제할 " + StageRootName + " 오브젝트가 없습니다.");
        }
    }

    private void GenerateStage()
    {
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generate 30-Block Stage");

        List<string> missingScripts = new List<string>();

        // 1. 태그("Ground", "Player"), 기본 정사각형 스프라이트, 무마찰 물리 머티리얼 준비
        EnsureTagExists("Ground");
        EnsureTagExists("Player");
        Sprite squareSprite = EnsureSquareSprite();
        PhysicsMaterial2D noFrictionMat = EnsureNoFrictionMaterial();

        // 2. 기존 스테이지 루트 정리
        if (replaceExistingStage)
        {
            GameObject oldStage = GameObject.Find(StageRootName);
            if (oldStage != null)
            {
                Undo.DestroyObjectImmediate(oldStage);
            }
        }

        // 3. 플레이어, 머리 위 체력바, 카메라, UI 준비
        GameObject playerObj = null;
        Component blockHealthBarComp = null;

        if (setupPlayerCameraAndUI)
        {
            Canvas canvas = EnsureCanvas();
            EnsureEventSystem();
            TMP_Text timerTmp = EnsureTimerText(canvas.transform);

            Vector3 spawnPos = new Vector3(startPosition.x, startPosition.y + blockHeight * 0.5f + 1.15f, 0f);
            playerObj = EnsurePlayer(spawnPos, squareSprite, noFrictionMat, timerTmp, missingScripts);
            blockHealthBarComp = EnsureOverheadHealthBar(playerObj, squareSprite, missingScripts);

            EnsureHealthText(canvas.transform, blockHealthBarComp != null ? blockHealthBarComp.gameObject : null, missingScripts);
            EnsureMainCamera(playerObj, missingScripts);
        }
        else
        {
            playerObj = GameObject.Find("Player");
            if (playerObj == null)
            {
                try { playerObj = GameObject.FindWithTag("Player"); } catch { }
            }

            Type barType = FindType("BlockHealthBar");
            if (barType != null)
            {
                UnityEngine.Object foundBar = FindFirstObjectByType(barType);
                blockHealthBarComp = foundBar as Component;
            }
        }

        // 4. 스테이지 루트 생성
        GameObject stageRoot = new GameObject(StageRootName);
        Undo.RegisterCreatedObjectUndo(stageRoot, "Create " + StageRootName);

        Color startColor = new Color(0.30f, 0.72f, 0.35f);     // 안전 시작 (초록)
        Color disappearColorA = new Color(0.92f, 0.94f, 0.98f);// 초반 사라짐 (밝은 회백)
        Color disappearColorB = new Color(0.45f, 0.32f, 0.68f);// 후반 사라짐 (진한 보라)
        Color shrinkColor = new Color(0.16f, 0.71f, 0.96f);    // 줄어드는 발판 (하늘/파랑)
        Color clockBaseColor = new Color(0.95f, 0.65f, 0.22f); // 초침 발판 (주황)
        Color clockHandColor = new Color(0.85f, 0.16f, 0.24f); // 초침 바늘 (진빨강)
        Color damageColor = new Color(0.90f, 0.22f, 0.21f);    // 데미지 발판 (빨강)
        Color goalColor = new Color(1.00f, 0.84f, 0.20f);      // 골인 발판 (골드)

        float cursorX = startPosition.x;
        float prevWidth = startWidth;
        int disappearCount = 0, shrinkCount = 0, clockCount = 0, damageCount = 0;

        for (int i = 0; i < blockCount; i++)
        {
            int num = i + 1;
            float t = blockCount > 1 ? (float)i / (blockCount - 1) : 0f;

            BlockKind kind = GetBlockKind(num, blockCount);
            float width = Mathf.Lerp(startWidth, endWidth, t);
            if (kind == BlockKind.Goal)
            {
                width = Mathf.Max(width, 2.5f); // 마지막 골인 발판은 착지감이 좋게 최소 2.5 유지
            }

            float gap = Mathf.Lerp(startGap, endGap, t);
            float centerX;
            if (i == 0)
            {
                centerX = cursorX;
            }
            else
            {
                centerX = cursorX + prevWidth * 0.5f + gap + width * 0.5f;
                cursorX = centerX;
            }
            prevWidth = width;

            float yOffset = 0f;
            if (useHeightWave && kind != BlockKind.SafeStart && kind != BlockKind.Goal)
            {
                yOffset = Mathf.Sin(i * 0.65f) * (0.25f + 0.55f * t);
            }
            float centerY = startPosition.y + yOffset;

            // 진행도별 난이도 수치 보간
            float disappearDelay = Mathf.Lerp(startDisappearDelay, endDisappearDelay, t);
            float respawnTime = Mathf.Lerp(startRespawnTime, endRespawnTime, t);
            float shrinkTime = Mathf.Lerp(startShrinkTime, endShrinkTime, t);
            float expandTime = Mathf.Lerp(startExpandTime, endExpandTime, t);
            float holdLongTime = Mathf.Lerp(startHoldLongTime, endHoldLongTime, t);
            float holdShortTime = Mathf.Lerp(startHoldShortTime, endHoldShortTime, t);
            float minWidthRatio = Mathf.Lerp(startMinWidthRatio, endMinWidthRatio, t);
            float tickInterval = Mathf.Lerp(startClockTickInterval, endClockTickInterval, t);
            float tickAngle = Mathf.Lerp(startClockTickAngle, endClockTickAngle, t);
            float dmg = Mathf.Round(Mathf.Lerp(startDamage, endDamage, t));
            float dmgInterval = Mathf.Lerp(startDamageInterval, endDamageInterval, t);

            Color blockColor = kind switch
            {
                BlockKind.SafeStart => startColor,
                BlockKind.Shrink => shrinkColor,
                BlockKind.Clock => clockBaseColor,
                BlockKind.Damage => damageColor,
                BlockKind.Goal => goalColor,
                _ => Color.Lerp(disappearColorA, disappearColorB, t)
            };

            string blockName = $"Block_{num:00}_{kind}";
            GameObject block = CreateBlockObject(
                blockName,
                new Vector3(centerX, centerY, 0f),
                new Vector3(width, blockHeight, 1f),
                blockColor,
                squareSprite,
                stageRoot.transform,
                sortingOrder: 0,
                isGround: true,
                isTrigger: false);

            switch (kind)
            {
                case BlockKind.Disappear:
                    AttachDisappearingBlock(block, disappearDelay, respawnTime, missingScripts);
                    disappearCount++;
                    break;

                case BlockKind.Shrink:
                    AttachShrinkingRect(block, shrinkTime, expandTime, holdLongTime, holdShortTime, minWidthRatio, missingScripts);
                    shrinkCount++;
                    break;

                case BlockKind.Clock:
                    AttachDisappearingBlock(block, disappearDelay + 0.15f, respawnTime, missingScripts);
                    CreateClockHazard(num, centerX, centerY, squareSprite, clockHandColor, stageRoot.transform,
                        tickInterval, tickAngle, dmg, dmgInterval, blockHealthBarComp, missingScripts);
                    clockCount++;
                    break;

                case BlockKind.Damage:
                    AttachDamageBlock(block, dmg, dmgInterval, true, blockHealthBarComp, missingScripts);
                    damageCount++;
                    break;

                case BlockKind.Goal:
                    CreateGoalFlag(centerX, centerY + blockHeight * 0.5f, squareSprite, block.transform);
                    break;
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = stageRoot;

        float totalLength = (cursorX + prevWidth * 0.5f) - (startPosition.x - startWidth * 0.5f);
        string summary =
            $"[Stage30Builder] 완료! 총 {blockCount}개 블럭 (전체 길이 약 {totalLength:F1} 유닛)\n" +
            $"- 시작(1) / 사라짐({disappearCount}) / 줄어듦({shrinkCount}) / 초침+사라짐({clockCount}) / 데미지({damageCount}) / 골인(1)\n" +
            $"- 사라짐 지연: {startDisappearDelay:F2}초 -> {endDisappearDelay:F2}초 | " +
            $"줄어듦: {startShrinkTime:F2}초 -> {endShrinkTime:F2}초 | " +
            $"초침 간격: {startClockTickInterval:F2}초 -> {endClockTickInterval:F2}초";

        Debug.Log(summary);

        if (missingScripts.Count > 0)
        {
            Debug.LogWarning(
                "[Stage30Builder] 다음 스크립트를 프로젝트에서 찾지 못해 해당 컴포넌트 부착을 건너뛰었습니다: " +
                string.Join(", ", missingScripts) +
                "\n해당 .cs 파일을 Assets 폴더에 넣은 뒤 다시 생성 버튼을 눌러 주세요.");
        }
    }

    private static BlockKind GetBlockKind(int num, int total)
    {
        if (num == 1) return BlockKind.SafeStart;
        if (num == total) return BlockKind.Goal;
        if (num >= 14 && num % 7 == 0) return BlockKind.Damage; // 14, 21, 28 ...
        if (num >= 10 && num % 5 == 0) return BlockKind.Shrink; // 10, 15, 20, 25 ...
        if (num >= 12 && num % 6 == 0) return BlockKind.Clock;  // 12, 18, 24 ...
        return BlockKind.Disappear;
    }

    private GameObject CreateBlockObject(
        string name,
        Vector3 position,
        Vector3 scale,
        Color color,
        Sprite sprite,
        Transform parent,
        int sortingOrder,
        bool isGround,
        bool isTrigger)
    {
        GameObject obj = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(obj, "Create " + name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.localScale = scale;

        if (isGround)
        {
            obj.tag = "Ground";
        }

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
        col.isTrigger = isTrigger;
        col.size = Vector2.one;

        return obj;
    }

    private void CreateClockHazard(
        int blockNum,
        float baseCenterX,
        float baseCenterY,
        Sprite sprite,
        Color handColor,
        Transform stageParent,
        float tickInterval,
        float tickAngle,
        float damage,
        float damageInterval,
        Component healthBarComp,
        List<string> missingScripts)
    {
        // 발판 윗면(baseCenterY + blockHeight * 0.5)보다 위에 회전축 배치:
        // 가로일 때는 서서 통과 가능, 세로일 때는 점프/타이밍 필요
        Vector3 pivotPos = new Vector3(baseCenterX, baseCenterY + blockHeight * 0.5f + 1.65f, 0f);

        GameObject hand = CreateBlockObject(
            $"ClockHand_{blockNum:00}",
            pivotPos,
            new Vector3(0.30f, 2.80f, 1f),
            handColor,
            sprite,
            stageParent,
            sortingOrder: 1,
            isGround: false,
            isTrigger: true);

        Rigidbody2D rb = hand.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        // 중심축 점 장식 (충돌 없음)
        GameObject hub = new GameObject($"ClockHub_{blockNum:00}");
        Undo.RegisterCreatedObjectUndo(hub, "Create ClockHub");
        hub.transform.SetParent(stageParent, false);
        hub.transform.position = new Vector3(pivotPos.x, pivotPos.y, -0.05f);
        hub.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        SpriteRenderer hubSr = hub.AddComponent<SpriteRenderer>();
        hubSr.sprite = sprite;
        hubSr.color = new Color(0.18f, 0.18f, 0.22f);
        hubSr.sortingOrder = 2;

        // ClockHandBlock 부착 및 난이도 값 적용
        Component clockComp = AddScriptSafely(hand, "ClockHandBlock", missingScripts);
        if (clockComp != null)
        {
            SetEnumField(clockComp, "mode", "Tick");
            SetEnumField(clockComp, "pivotMode", "Center");
            SetField(clockComp, "clockwise", true);
            SetField(clockComp, "tickAngle", tickAngle);
            SetField(clockComp, "tickInterval", tickInterval);
            SetField(clockComp, "snapDuration", Mathf.Min(0.05f, tickInterval * 0.2f));
        }

        // 초침에 닿았을 때도 체력이 줄어들도록 DamageBlock 연결
        AttachDamageBlock(hand, damage, Mathf.Max(0.35f, damageInterval), false, healthBarComp, missingScripts);
    }

    private void CreateGoalFlag(float x, float topY, Sprite sprite, Transform parent)
    {
        GameObject flagRoot = new GameObject("Goal_Flag");
        Undo.RegisterCreatedObjectUndo(flagRoot, "Create Goal Flag");
        flagRoot.transform.SetParent(parent.parent, false);
        flagRoot.transform.position = new Vector3(x, topY, 0f);

        GameObject pole = new GameObject("Pole");
        pole.transform.SetParent(flagRoot.transform, false);
        pole.transform.localPosition = new Vector3(0f, 1.3f, 0f);
        pole.transform.localScale = new Vector3(0.14f, 2.6f, 1f);
        SpriteRenderer poleSr = pole.AddComponent<SpriteRenderer>();
        poleSr.sprite = sprite;
        poleSr.color = new Color(0.95f, 0.95f, 0.95f);
        poleSr.sortingOrder = 1;

        GameObject banner = new GameObject("Banner");
        banner.transform.SetParent(flagRoot.transform, false);
        banner.transform.localPosition = new Vector3(0.62f, 2.15f, 0f);
        banner.transform.localScale = new Vector3(1.1f, 0.65f, 1f);
        SpriteRenderer bannerSr = banner.AddComponent<SpriteRenderer>();
        bannerSr.sprite = sprite;
        bannerSr.color = new Color(1.0f, 0.45f, 0.12f);
        bannerSr.sortingOrder = 2;
    }

    private void AttachDisappearingBlock(GameObject obj, float delay, float respawnTime, List<string> missingScripts)
    {
        Component comp = AddScriptSafely(obj, "DisappearingBlock", missingScripts);
        if (comp == null) return;

        SetEnumField(comp, "triggerMode", disappearOnStep ? "OnStep" : "OnExit");
        SetField(comp, "onlyTopStep", true);
        SetField(comp, "playerTag", "Player");
        SetField(comp, "disappearDelay", delay);
        SetField(comp, "fadeOut", true);
        SetField(comp, "respawn", true);
        SetField(comp, "respawnTime", respawnTime);
    }

    private void AttachShrinkingRect(
        GameObject obj,
        float shrinkTime,
        float expandTime,
        float holdLongTime,
        float holdShortTime,
        float minWidthRatio,
        List<string> missingScripts)
    {
        Component comp = AddScriptSafely(obj, "ShrinkingRectV2", missingScripts);
        if (comp == null) return;

        SetEnumField(comp, "anchor", "Center");
        SetField(comp, "minWidthRatio", minWidthRatio);
        SetField(comp, "shrinkTime", shrinkTime);
        SetField(comp, "holdShortTime", holdShortTime);
        SetField(comp, "expandTime", expandTime);
        SetField(comp, "holdLongTime", holdLongTime);
        SetField(comp, "smoothMove", true);
    }

    private void AttachDamageBlock(
        GameObject obj,
        float damage,
        float damageInterval,
        bool onlyTopStep,
        Component targetBar,
        List<string> missingScripts)
    {
        Component comp = AddScriptSafely(obj, "DamageBlock", missingScripts);
        if (comp == null) return;

        SetField(comp, "damage", damage);
        SetField(comp, "damageInterval", damageInterval);
        SetField(comp, "onlyTopStep", onlyTopStep);
        if (targetBar != null)
        {
            SetField(comp, "targetBar", targetBar);
        }
    }

    private GameObject EnsurePlayer(
        Vector3 spawnPos,
        Sprite squareSprite,
        PhysicsMaterial2D noFrictionMat,
        TMP_Text timerTmp,
        List<string> missingScripts)
    {
        GameObject playerObj = null;
        if (reuseExistingPlayer)
        {
            playerObj = GameObject.Find("Player");
            if (playerObj == null)
            {
                try { playerObj = GameObject.FindWithTag("Player"); } catch { }
            }
        }

        if (playerObj == null)
        {
            playerObj = new GameObject("Player");
            Undo.RegisterCreatedObjectUndo(playerObj, "Create Player");
            playerObj.transform.localScale = Vector3.one;

            SpriteRenderer sr = playerObj.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0.20f, 0.50f, 0.96f);
            sr.sortingOrder = 5;
        }
        else
        {
            Undo.RecordObject(playerObj.transform, "Move Player");
            SpriteRenderer sr = playerObj.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite == null) sr.sprite = squareSprite;
            if (sr != null && sr.sortingOrder < 5) sr.sortingOrder = 5;
        }

        playerObj.name = "Player";
        playerObj.tag = "Player";
        playerObj.transform.position = spawnPos;

        BoxCollider2D col = playerObj.GetComponent<BoxCollider2D>();
        if (col == null) col = Undo.AddComponent<BoxCollider2D>(playerObj);
        col.isTrigger = false;
        col.sharedMaterial = noFrictionMat;

        Rigidbody2D rb = playerObj.GetComponent<Rigidbody2D>();
        if (rb == null) rb = Undo.AddComponent<Rigidbody2D>(playerObj);
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 5f;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.05f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        Type playerType = FindType("Player");
        bool alreadyHadPlayerScript = playerType != null && playerObj.GetComponent(playerType) != null;
        Component playerComp = alreadyHadPlayerScript
            ? playerObj.GetComponent(playerType)
            : AddScriptSafely(playerObj, "Player", missingScripts);

        if (playerComp != null)
        {
            if (!alreadyHadPlayerScript)
            {
                SetField(playerComp, "moveSpeed", 7f);
                SetField(playerComp, "jumpPower", 15f);
                SetField(playerComp, "jumpCut", 0.5f);
                SetField(playerComp, "riseGravity", 5f);
                SetField(playerComp, "fallGravity", 8f);
                SetField(playerComp, "coyoteTime", 0.18f);
                SetField(playerComp, "jumpBufferTime", 0.15f);
                SetField(playerComp, "jumpShake", 0.08f);
                SetField(playerComp, "doubleJumpShake", 0.14f);
                SetField(playerComp, "landShake", 0.12f);
                SetField(playerComp, "shakeDuration", 0.1f);
            }

            if (updatePlayerSurviveTime)
            {
                SetField(playerComp, "surviveTime", surviveTime);
            }

            if (timerTmp != null)
            {
                SetField(playerComp, "timerText", timerTmp);
            }
        }

        return playerObj;
    }

    private Component EnsureOverheadHealthBar(
        GameObject playerObj,
        Sprite squareSprite,
        List<string> missingScripts)
    {
        // 이미 Player 자식에 HP_Bar_BG가 있으면 재생성하지 않고 그대로 갱신
        Transform existingBg = playerObj.transform.Find("HP_Bar_BG");
        if (existingBg != null)
        {
            Undo.DestroyObjectImmediate(existingBg.gameObject);
        }

        GameObject bgObj = new GameObject("HP_Bar_BG");
        Undo.RegisterCreatedObjectUndo(bgObj, "Create HP_Bar_BG");
        bgObj.transform.SetParent(playerObj.transform, false);
        bgObj.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        bgObj.transform.localScale = new Vector3(1.8f, 0.24f, 1f);
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = squareSprite;
        bgSr.color = new Color(0.12f, 0.12f, 0.15f, 0.9f);
        bgSr.sortingOrder = 10;

        GameObject fillObj = new GameObject("HP_Bar_Fill");
        Undo.RegisterCreatedObjectUndo(fillObj, "Create HP_Bar_Fill");
        fillObj.transform.SetParent(bgObj.transform, false);
        fillObj.transform.localPosition = Vector3.zero;
        fillObj.transform.localScale = new Vector3(0.95f, 0.68f, 1f);
        SpriteRenderer fillSr = fillObj.AddComponent<SpriteRenderer>();
        fillSr.sprite = squareSprite;
        fillSr.color = new Color(0.95f, 0.25f, 0.25f, 1f);
        fillSr.sortingOrder = 11;

        // Player -> HP_Bar_BG -> HP_Bar_Fill 구조이므로 FollowMode.None으로 로컬 좌측 고정
        Component barComp = AddScriptSafely(fillObj, "BlockHealthBar", missingScripts);
        if (barComp != null)
        {
            SetField(barComp, "maxHp", 100f);
            SetField(barComp, "currentHp", 100f);
            SetField(barComp, "smoothSpeed", 2f);
            SetEnumField(barComp, "followMode", "None");
            SetField(barComp, "stopGameOnZero", true);
            SetField(barComp, "restartWithR", true);
        }

        return barComp;
    }

    private void EnsureMainCamera(GameObject playerObj, List<string> missingScripts)
    {
        Camera cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();

        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            Undo.RegisterCreatedObjectUndo(camObj, "Create Main Camera");
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        cam.gameObject.tag = "MainCamera";
        cam.orthographic = true;
        cam.orthographicSize = 5.5f;
        cam.targetDisplay = 0;
        cam.backgroundColor = new Color(0.11f, 0.14f, 0.20f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(playerObj.transform.position.x + 2.5f, playerObj.transform.position.y + 1.2f, -10f);

        Type followType = FindType("CameraFollow");
        Component followComp = (followType != null && cam.GetComponent(followType) != null)
            ? cam.GetComponent(followType)
            : AddScriptSafely(cam.gameObject, "CameraFollow", missingScripts);

        if (followComp != null)
        {
            SetField(followComp, "target", playerObj.transform);
            SetField(followComp, "offset", new Vector3(2.5f, 1.2f, -10f));
            SetField(followComp, "smoothTime", 0.12f);
            SetField(followComp, "followX", true);
            SetField(followComp, "followY", true);
            SetField(followComp, "useBounds", false);
        }
    }

    private Canvas EnsureCanvas()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null) return canvas;

        GameObject canvasObj = new GameObject("Canvas");
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");
        canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        GameObject esObj = new GameObject("EventSystem");
        Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
        esObj.AddComponent<EventSystem>();

        Type inputSystemModule = FindType("UnityEngine.InputSystem.UI.InputSystemUIInputModule");
        if (inputSystemModule != null)
        {
            Undo.AddComponent(esObj, inputSystemModule);
        }
        else
        {
            esObj.AddComponent<StandaloneInputModule>();
        }
    }

    private TMP_Text EnsureTimerText(Transform canvasTransform)
    {
        Transform existing = canvasTransform.Find("TimerText");
        GameObject textObj;
        TextMeshProUGUI tmp;

        if (existing != null && existing.TryGetComponent<TextMeshProUGUI>(out tmp))
        {
            textObj = existing.gameObject;
        }
        else
        {
            textObj = new GameObject("TimerText");
            Undo.RegisterCreatedObjectUndo(textObj, "Create TimerText");
            textObj.transform.SetParent(canvasTransform, false);
            tmp = textObj.AddComponent<TextMeshProUGUI>();
        }

        RectTransform rt = textObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -45f);
        rt.sizeDelta = new Vector2(400f, 80f);

        tmp.text = surviveTime.ToString("F1");
        tmp.fontSize = 52f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void EnsureHealthText(Transform canvasTransform, GameObject healthSourceObj, List<string> missingScripts)
    {
        Transform existing = canvasTransform.Find("HPText");
        GameObject textObj;
        TextMeshProUGUI tmp;

        if (existing != null && existing.TryGetComponent<TextMeshProUGUI>(out tmp))
        {
            textObj = existing.gameObject;
        }
        else
        {
            textObj = new GameObject("HPText");
            Undo.RegisterCreatedObjectUndo(textObj, "Create HPText");
            textObj.transform.SetParent(canvasTransform, false);
            tmp = textObj.AddComponent<TextMeshProUGUI>();
        }

        RectTransform rt = textObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(45f, -45f);
        rt.sizeDelta = new Vector2(360f, 70f);

        tmp.text = "HP: 100 / 100";
        tmp.fontSize = 38f;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = new Color(1f, 0.45f, 0.45f);
        tmp.raycastTarget = false;

        Type hpTextType = FindType("HealthText");
        Component hpTextComp = (hpTextType != null && textObj.GetComponent(hpTextType) != null)
            ? textObj.GetComponent(hpTextType)
            : AddScriptSafely(textObj, "HealthText", missingScripts);

        if (hpTextComp != null)
        {
            SetField(hpTextComp, "hpText", tmp);
            if (healthSourceObj != null)
            {
                SetField(hpTextComp, "healthSource", healthSourceObj);
            }
            SetEnumField(hpTextComp, "displayMode", "CurrentAndMax");
            SetField(hpTextComp, "prefix", "HP: ");
            SetField(hpTextComp, "suffix", "");
            SetField(hpTextComp, "showAsInteger", true);
            SetField(hpTextComp, "zeroText", "DEAD");
        }
    }

    private static void EnsureTagExists(string tagName)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName)
            {
                return;
            }
        }

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }

    private static Sprite EnsureSquareSprite()
    {
        EnsureFolder(GeneratedFolder);

        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
        if (existing != null) return existing;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();

        File.WriteAllBytes(SquareSpritePath, tex.EncodeToPNG());
        DestroyImmediate(tex);

        AssetDatabase.ImportAsset(SquareSpritePath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(SquareSpritePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size; // 정확히 1x1 유닛 정사각형
            importer.filterMode = FilterMode.Point;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
    }

    private static PhysicsMaterial2D EnsureNoFrictionMaterial()
    {
        EnsureFolder(GeneratedFolder);

        PhysicsMaterial2D existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionMatPath);
        if (existing != null) return existing;

        PhysicsMaterial2D mat = new PhysicsMaterial2D("PlayerNoFriction")
        {
            friction = 0f,
            bounciness = 0f
        };

        AssetDatabase.CreateAsset(mat, NoFrictionMatPath);
        AssetDatabase.SaveAssets();
        return mat;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string folderName = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }
        AssetDatabase.CreateFolder(parent, folderName);
    }

    private static Component AddScriptSafely(GameObject target, string typeName, List<string> missingScripts)
    {
        Type type = FindType(typeName);
        if (type == null || !typeof(MonoBehaviour).IsAssignableFrom(type))
        {
            if (!missingScripts.Contains(typeName))
            {
                missingScripts.Add(typeName);
            }
            return null;
        }

        Component existing = target.GetComponent(type);
        if (existing != null) return existing;

        return Undo.AddComponent(target, type);
    }

    private static Type FindType(string typeName)
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            Type found = assemblies[i].GetType(typeName);
            if (found != null) return found;
        }
        return null;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        if (target == null) return;
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
        if (field == null) return;
        field.SetValue(target, value);
        if (target is UnityEngine.Object unityObj)
        {
            EditorUtility.SetDirty(unityObj);
        }
    }

    private static void SetEnumField(object target, string fieldName, string enumMemberName)
    {
        if (target == null) return;
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
        if (field == null || !field.FieldType.IsEnum) return;

        try
        {
            object parsed = Enum.Parse(field.FieldType, enumMemberName);
            field.SetValue(target, parsed);
            if (target is UnityEngine.Object unityObj)
            {
                EditorUtility.SetDirty(unityObj);
            }
        }
        catch (ArgumentException)
        {
            Debug.LogWarning($"[Stage30Builder] 열거형 값 '{enumMemberName}'을(를) {field.FieldType.Name}에서 찾지 못했습니다.");
        }
    }
}
#endif
