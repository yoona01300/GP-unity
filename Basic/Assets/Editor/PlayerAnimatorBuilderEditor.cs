#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Unity 에디터에서 6개 애니메이션 클립(Idle, walk, Attack, Hit, Death, Guard)을 지정하거나
/// Position 커브가 없는 기본 더미 클립을 자동 생성하고, PlayerAnimationController와 완벽히 호환되는
/// Animator Controller 및 기본 도형 16개로 구성된 테스트용 플레이어까지 한 번에 만들어 주는 에디터 툴입니다.
/// * 반드시 Assets/Editor/ 폴더 안에 넣어 사용하세요.
/// </summary>
public class PlayerAnimatorBuilderEditor : EditorWindow
{
    private const string DefaultFolder = "Assets/Animations/Player";
    private const string DefaultControllerName = "PlayerAnimator";

    private string outputFolder = DefaultFolder;
    private string controllerName = DefaultControllerName;
    private string clipTargetPath = "Visual";
    private float transitionDuration = 0.05f;

    private AnimationClip idleClip;
    private AnimationClip walkClip;
    private AnimationClip attackClip;
    private AnimationClip hitClip;
    private AnimationClip deathClip;
    private AnimationClip guardClip;

    private bool stripPositionCurvesOnCopy = true;
    private bool createDummyIfEmpty = true;
    private AnimatorController lastBuiltController;
    private Vector2 scrollPos;

    [MenuItem("Tools/Player Animator Builder")]
    public static void OpenWindow()
    {
        var window = GetWindow<PlayerAnimatorBuilderEditor>("Player Animator Builder");
        window.minSize = new Vector2(460f, 640f);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("플레이어 애니메이터 자동 생성기", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "1) 직접 만든 클립을 슬롯에 넣거나, 비워둔 채 자동 생성할 수 있습니다.\n" +
            "2) 공격(G키) 시 오른팔/칼 관절(WeaponPivot)이 크게 호를 그리며 휘둘립니다.\n" +
            "3) 조작키: A/D(이동), G(공격), F+H(가드), H(피격)",
            MessageType.Info);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("저장 경로 및 전환 설정", EditorStyles.boldLabel);
        outputFolder = EditorGUILayout.TextField("저장 폴더", outputFolder);
        controllerName = EditorGUILayout.TextField("컨트롤러 이름", controllerName);
        transitionDuration = EditorGUILayout.Slider("상태 전환 시간(초)", transitionDuration, 0f, 0.5f);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("자동 생성 클립 대상 경로 (Target Path)", EditorStyles.boldLabel);
        clipTargetPath = EditorGUILayout.TextField("자식 오브젝트 경로", clipTargetPath);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Visual 자식 기준 (권장)"))
        {
            clipTargetPath = "Visual";
        }
        if (GUILayout.Button("루트 단일 오브젝트 (빈칸)"))
        {
            clipTargetPath = "";
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("애니메이션 클립 지정 (직접 지정 또는 자동 생성)", EditorStyles.boldLabel);

        idleClip = DrawClipField("Idle 클립 (대기, Loop)", idleClip);
        walkClip = DrawClipField("walk 클립 (이동, Loop)", walkClip);
        attackClip = DrawClipField("Attack 클립 (공격 - 칼 휘두르기)", attackClip);
        hitClip = DrawClipField("Hit 클립 (피격)", hitClip);
        deathClip = DrawClipField("Death 클립 (사망)", deathClip);
        guardClip = DrawClipField("Guard 클립 (가드)", guardClip);

        EditorGUILayout.Space(6);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("빈 슬롯만 기본 클립 자동 생성", GUILayout.Height(28)))
        {
            GenerateDummyClips(overwriteAll: false);
        }
        if (GUILayout.Button("6개 기본 클립 모두 새로 생성", GUILayout.Height(28)))
        {
            if (EditorUtility.DisplayDialog(
                "기본 클립 생성",
                "6개 기본 클립(Idle, walk, Attack, Hit, Death, Guard)을 새로 생성(동일 이름 덮어쓰기)할까요?",
                "생성", "취소"))
            {
                GenerateDummyClips(overwriteAll: true);
            }
        }
        EditorGUILayout.EndHorizontal();

        List<string> clipsWithPosition = FindClipsWithPositionCurves();
        if (clipsWithPosition.Count > 0)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.HelpBox(
                "다음 클립에 Position(RootT) 커브가 포함되어 있습니다:\n- " +
                string.Join("\n- ", clipsWithPosition) +
                "\n이동은 코드로 제어하는 것이 좋으므로 아래 옵션으로 복사본에서 Position 커브를 제거하는 것을 권장합니다.",
                MessageType.Warning);
        }

        EditorGUILayout.Space(8);
        createDummyIfEmpty = EditorGUILayout.ToggleLeft("컨트롤러 생성 시 빈 슬롯이 있으면 기본 클립 자동 생성", createDummyIfEmpty);
        stripPositionCurvesOnCopy = EditorGUILayout.ToggleLeft("Position 커브 발견 시 복사본에서 자동 제거 후 연결 (원본 보호)", stripPositionCurvesOnCopy);

        EditorGUILayout.Space(12);
        GUI.backgroundColor = new Color(0.45f, 0.85f, 0.55f);
        if (GUILayout.Button("1. Animator Controller 생성", GUILayout.Height(38)))
        {
            lastBuiltController = BuildAnimatorController();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("테스트용 플레이어 즉시 배치 (선택 사항)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("2A. 3D 테스트 플레이어 생성 (기본 도형 16개 캐릭터)", GUILayout.Height(32)))
        {
            CreateTestPlayer(is2D: false);
        }
        if (GUILayout.Button("2B. 2D 테스트 플레이어 생성 (Sprite)", GUILayout.Height(32)))
        {
            CreateTestPlayer(is2D: true);
        }
        EditorGUILayout.EndHorizontal();

        if (lastBuiltController != null)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.ObjectField("최근 생성된 컨트롤러", lastBuiltController, typeof(AnimatorController), false);
        }

        EditorGUILayout.EndScrollView();
    }

    private AnimationClip DrawClipField(string label, AnimationClip clip)
    {
        return (AnimationClip)EditorGUILayout.ObjectField(label, clip, typeof(AnimationClip), false);
    }

    private void EnsureFolderExists(string folderPath)
    {
        folderPath = folderPath.Replace("\\", "/").TrimEnd('/');
        if (string.IsNullOrEmpty(folderPath)) return;
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private void GenerateDummyClips(bool overwriteAll)
    {
        EnsureFolderExists(outputFolder);
        string path = clipTargetPath.Trim();

        if (overwriteAll || idleClip == null)
            idleClip = CreateOrUpdateClip($"{outputFolder}/Idle.anim", BuildIdleClip, path, isLoop: true);
        if (overwriteAll || walkClip == null)
            walkClip = CreateOrUpdateClip($"{outputFolder}/walk.anim", BuildWalkClip, path, isLoop: true);
        if (overwriteAll || attackClip == null)
            attackClip = CreateOrUpdateClip($"{outputFolder}/Attack.anim", BuildAttackClip, path, isLoop: false);
        if (overwriteAll || hitClip == null)
            hitClip = CreateOrUpdateClip($"{outputFolder}/Hit.anim", BuildHitClip, path, isLoop: false);
        if (overwriteAll || deathClip == null)
            deathClip = CreateOrUpdateClip($"{outputFolder}/Death.anim", BuildDeathClip, path, isLoop: false);
        if (overwriteAll || guardClip == null)
            guardClip = CreateOrUpdateClip($"{outputFolder}/Guard.anim", BuildGuardClip, path, isLoop: false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PlayerAnimatorBuilder] 기본 클립 생성 완료: {outputFolder}");
    }

    private delegate void ClipBuilderDelegate(AnimationClip clip, string targetPath);

    private AnimationClip CreateOrUpdateClip(string assetPath, ClipBuilderDelegate builder, string targetPath, bool isLoop)
    {
        assetPath = assetPath.Replace("\\", "/");
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        bool isNew = clip == null;

        if (isNew)
        {
            clip = new AnimationClip();
        }
        else
        {
            clip.ClearCurves();
        }

        clip.frameRate = 60f;
        builder(clip, targetPath);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = isLoop;
        settings.loopBlend = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew)
        {
            AssetDatabase.CreateAsset(clip, assetPath);
        }
        else
        {
            EditorUtility.SetDirty(clip);
        }

        return clip;
    }

    private static void SetScaleCurve(AnimationClip clip, string targetPath, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(targetPath, typeof(Transform), "m_LocalScale.x"), x);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(targetPath, typeof(Transform), "m_LocalScale.y"), y);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(targetPath, typeof(Transform), "m_LocalScale.z"), z);
    }

    private static void SetEulerCurve(AnimationClip clip, string targetPath, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(targetPath, typeof(Transform), "localEulerAnglesRaw.x"), x);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(targetPath, typeof(Transform), "localEulerAnglesRaw.y"), y);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(targetPath, typeof(Transform), "localEulerAnglesRaw.z"), z);
    }

    private static void SetEulerZCurve(AnimationClip clip, string targetPath, AnimationCurve z)
    {
        AnimationCurve zero = AnimationCurve.Constant(0f, z.keys[z.length - 1].time, 0f);
        SetEulerCurve(clip, targetPath, zero, zero, z);
    }

    private static string CombineChildPath(string parentPath, string childName)
    {
        return string.IsNullOrEmpty(parentPath) ? childName : $"{parentPath}/{childName}";
    }

    private static void BuildIdleClip(AnimationClip clip, string targetPath)
    {
        SetScaleCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.5f, 0.98f), new Keyframe(1.0f, 1.00f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.5f, 1.05f), new Keyframe(1.0f, 1.00f)),
            AnimationCurve.Constant(0f, 1.0f, 1.0f));
        SetEulerZCurve(clip, targetPath, AnimationCurve.Constant(0f, 1.0f, 0f));

        // 대기 중 칼도 가볍게 숨쉬듯 위아래로 미세 움직임
        string weaponPivotPath = CombineChildPath(targetPath, "WeaponPivot");
        SetEulerZCurve(clip, weaponPivotPath,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 6f), new Keyframe(1.0f, 0f)));
    }

    private static void BuildWalkClip(AnimationClip clip, string targetPath)
    {
        SetScaleCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.12f, 0.96f), new Keyframe(0.24f, 1.04f), new Keyframe(0.36f, 0.96f), new Keyframe(0.48f, 1.00f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.12f, 1.08f), new Keyframe(0.24f, 0.94f), new Keyframe(0.36f, 1.08f), new Keyframe(0.48f, 1.00f)),
            AnimationCurve.Constant(0f, 0.48f, 1.0f));
        SetEulerZCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, -6f), new Keyframe(0.24f, 0f), new Keyframe(0.36f, 6f), new Keyframe(0.48f, 0f)));

        // 걸을 때 오른팔/칼도 앞뒤로 흔들림
        string weaponPivotPath = CombineChildPath(targetPath, "WeaponPivot");
        SetEulerZCurve(clip, weaponPivotPath,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, 14f), new Keyframe(0.24f, 0f), new Keyframe(0.36f, -14f), new Keyframe(0.48f, 0f)));
    }

    private static void BuildAttackClip(AnimationClip clip, string targetPath)
    {
        // 몸통은 타격 순간 앞으로 살짝 숙여짐
        SetScaleCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.10f, 0.95f), new Keyframe(0.20f, 1.12f), new Keyframe(0.42f, 1.00f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.10f, 1.06f), new Keyframe(0.20f, 0.92f), new Keyframe(0.42f, 1.00f)),
            AnimationCurve.Constant(0f, 0.42f, 1.0f));
        SetEulerZCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.10f, 12f), new Keyframe(0.20f, -18f), new Keyframe(0.42f, 0f)));

        // WeaponPivot(오른어깨 관절) 회전:
        // 0.00s(기본) -> 0.10s(머리 뒤로 크게 치켜듦 +75도) -> 0.20s(전방 아래로 강하게 내려베기 -115도) -> 0.42s(기본 자세 복귀)
        string weaponPivotPath = CombineChildPath(targetPath, "WeaponPivot");
        AnimationCurve swingZ = new AnimationCurve(
            new Keyframe(0.00f, 0f),
            new Keyframe(0.10f, 75f),
            new Keyframe(0.20f, -115f),
            new Keyframe(0.28f, -105f),
            new Keyframe(0.42f, 0f)
        );
        // 입체감을 위해 X축과 Y축도 살짝 비틀어 사선 베기 연출
        AnimationCurve swingX = new AnimationCurve(
            new Keyframe(0.00f, 0f),
            new Keyframe(0.10f, -15f),
            new Keyframe(0.20f, 25f),
            new Keyframe(0.42f, 0f)
        );
        AnimationCurve swingY = new AnimationCurve(
            new Keyframe(0.00f, 0f),
            new Keyframe(0.10f, -20f),
            new Keyframe(0.20f, 35f),
            new Keyframe(0.42f, 0f)
        );
        SetEulerCurve(clip, weaponPivotPath, swingX, swingY, swingZ);
    }

    private static void BuildHitClip(AnimationClip clip, string targetPath)
    {
        SetScaleCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.08f, 0.84f), new Keyframe(0.28f, 1.00f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.08f, 1.15f), new Keyframe(0.28f, 1.00f)),
            AnimationCurve.Constant(0f, 0.28f, 1.0f));
        SetEulerZCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, 22f), new Keyframe(0.28f, 0f)));
    }

    private static void BuildGuardClip(AnimationClip clip, string targetPath)
    {
        SetScaleCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 1.10f), new Keyframe(0.12f, 1.14f), new Keyframe(0.25f, 1.10f)),
            new AnimationCurve(new Keyframe(0f, 0.82f), new Keyframe(0.12f, 0.78f), new Keyframe(0.25f, 0.82f)),
            AnimationCurve.Constant(0f, 0.25f, 1.0f));
        SetEulerZCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 8f), new Keyframe(0.12f, 12f), new Keyframe(0.25f, 8f)));

        // 가드 시 칼을 뒤로 빼고 방패에 집중
        string weaponPivotPath = CombineChildPath(targetPath, "WeaponPivot");
        SetEulerZCurve(clip, weaponPivotPath,
            new AnimationCurve(new Keyframe(0f, 30f), new Keyframe(0.25f, 30f)));
    }

    private static void BuildDeathClip(AnimationClip clip, string targetPath)
    {
        SetScaleCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.60f, 0.98f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.60f, 0.88f)),
            AnimationCurve.Constant(0f, 0.60f, 1.0f));
        SetEulerZCurve(clip, targetPath,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.20f, 35f), new Keyframe(0.60f, 90f)));
    }

    private static bool IsPositionBinding(EditorCurveBinding binding)
    {
        if (binding.type == typeof(Transform) &&
            (binding.propertyName.StartsWith("m_LocalPosition") || binding.propertyName.StartsWith("m_Position")))
        {
            return true;
        }
        if (binding.type == typeof(Animator) && binding.propertyName.StartsWith("RootT."))
        {
            return true;
        }
        return false;
    }

    private static bool HasPositionCurves(AnimationClip clip)
    {
        if (clip == null) return false;
        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
        foreach (var b in bindings)
        {
            if (IsPositionBinding(b)) return true;
        }
        return false;
    }

    private List<string> FindClipsWithPositionCurves()
    {
        var result = new List<string>();
        var pairs = new (string label, AnimationClip clip)[]
        {
            ("Idle", idleClip),
            ("walk", walkClip),
            ("Attack", attackClip),
            ("Hit", hitClip),
            ("Death", deathClip),
            ("Guard", guardClip)
        };

        foreach (var p in pairs)
        {
            if (p.clip != null && HasPositionCurves(p.clip))
            {
                result.Add($"{p.label} ({p.clip.name})");
            }
        }
        return result;
    }

    private AnimationClip GetSafeClip(AnimationClip original, string slotName)
    {
        if (original == null) return null;
        if (!stripPositionCurvesOnCopy || !HasPositionCurves(original)) return original;

        string cleanedFolder = $"{outputFolder}/CleanedClips";
        EnsureFolderExists(cleanedFolder);
        string copyPath = $"{cleanedFolder}/{original.name}_NoPos.anim";

        AnimationClip copy = Instantiate(original);
        copy.name = $"{original.name}_NoPos";

        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(copy);
        int removedCount = 0;
        foreach (var b in bindings)
        {
            if (IsPositionBinding(b))
            {
                AnimationUtility.SetEditorCurve(copy, b, null);
                removedCount++;
            }
        }

        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(copyPath);
        if (existing != null)
        {
            AssetDatabase.DeleteAsset(copyPath);
        }

        AssetDatabase.CreateAsset(copy, copyPath);
        Debug.Log($"[PlayerAnimatorBuilder] '{slotName}' 클립({original.name})의 Position/RootT 커브 {removedCount}개를 제거한 복사본을 생성했습니다: {copyPath}");
        return copy;
    }

    private AnimatorController BuildAnimatorController()
    {
        EnsureFolderExists(outputFolder);

        if (createDummyIfEmpty)
        {
            GenerateDummyClips(overwriteAll: false);
        }

        string safeName = string.IsNullOrWhiteSpace(controllerName) ? DefaultControllerName : controllerName.Trim();
        string controllerPath = $"{outputFolder}/{safeName}.controller".Replace("\\", "/");

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "기존 컨트롤러 덮어쓰기",
                $"'{controllerPath}' 파일이 이미 존재합니다. 덮어쓰시겠습니까?",
                "덮어쓰기", "취소");
            if (!overwrite) return null;
        }

        AnimationClip safeIdle = GetSafeClip(idleClip, "Idle");
        AnimationClip safeWalk = GetSafeClip(walkClip, "walk");
        AnimationClip safeAttack = GetSafeClip(attackClip, "Attack");
        AnimationClip safeHit = GetSafeClip(hitClip, "Hit");
        AnimationClip safeDeath = GetSafeClip(deathClip, "Death");
        AnimationClip safeGuard = GetSafeClip(guardClip, "Guard");

        AnimatorController controller = PlayerAnimationControllerEditor.BuildAnimatorControllerAsset(
            controllerPath,
            safeIdle,
            safeWalk,
            safeAttack,
            safeHit,
            safeDeath,
            safeGuard,
            transitionDuration);

        EditorUtility.FocusProjectWindow();
        Selection.activeObject = controller;

        Debug.Log($"[PlayerAnimatorBuilder] Animator Controller 생성 완료: {controllerPath}");
        return controller;
    }

    private void CreateTestPlayer(bool is2D)
    {
        if (lastBuiltController == null)
        {
            if (string.IsNullOrWhiteSpace(clipTargetPath))
            {
                clipTargetPath = "Visual";
            }
            lastBuiltController = BuildAnimatorController();
            if (lastBuiltController == null) return;
        }

        GameObject player = new GameObject("Player");
        player.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(player, "Create Test Player");

        Animator animator = player.AddComponent<Animator>();
        animator.runtimeAnimatorController = lastBuiltController;
        animator.applyRootMotion = false;

        if (is2D)
        {
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = CreateOrLoadDefaultSprite();
            sr.color = new Color(0.35f, 0.72f, 1.0f, 1.0f);
        }
        else
        {
            BuildPrimitiveCharacterVisual(player.transform);
        }

        PlayerAnimationController controllerComp = player.AddComponent<PlayerAnimationController>();
        controllerComp.idleClip = idleClip;
        controllerComp.walkClip = walkClip;
        controllerComp.attackClip = attackClip;
        controllerComp.hitClip = hitClip;
        controllerComp.deathClip = deathClip;
        controllerComp.guardClip = guardClip;
        controllerComp.animatorTransitionDuration = transitionDuration;

        SerializedObject serializedPlayer = new SerializedObject(controllerComp);
        serializedPlayer.FindProperty("enableTestDamageKey").boolValue = true;
        serializedPlayer.FindProperty("facingMode").enumValueIndex = is2D
            ? (int)FacingMode.FlipSpriteX
            : (int)FacingMode.FlipLocalScaleX;
        serializedPlayer.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = player;
        Debug.Log($"[PlayerAnimatorBuilder] {(is2D ? "2D" : "3D (기본 도형 16개 + 무기 관절)")} 테스트 플레이어 생성 완료! Play 모드에서 A/D(이동), G(칼 휘두르기 공격), F+H(가드), H(피격)를 눌러 확인하세요.");
    }

    /// <summary>
    /// 기본 도형(Primitive) 16개를 조합하고, 오른팔과 칼을 'WeaponPivot' 어깨 관절 하위에 배치해
    /// 공격(G키) 시 자연스럽게 칼을 휘두를 수 있도록 구성합니다.
    /// </summary>
    private void BuildPrimitiveCharacterVisual(Transform playerRoot)
    {
        EnsureFolderExists($"{outputFolder}/Materials");

        Material armorBlue = GetOrCreateMaterial("Player_ArmorBlue", new Color(0.22f, 0.48f, 0.85f));
        Material armorDark = GetOrCreateMaterial("Player_ArmorDark", new Color(0.18f, 0.20f, 0.25f));
        Material skinColor = GetOrCreateMaterial("Player_Skin", new Color(0.95f, 0.78f, 0.64f));
        Material visorGold = GetOrCreateMaterial("Player_VisorGold", new Color(0.95f, 0.75f, 0.20f));
        Material bladeSilver = GetOrCreateMaterial("Player_BladeSilver", new Color(0.82f, 0.86f, 0.92f));
        Material shieldWood = GetOrCreateMaterial("Player_ShieldRed", new Color(0.75f, 0.22f, 0.22f));

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(playerRoot, false);
        visual.transform.localPosition = Vector3.zero;

        // 1. 몸통 상체 (Cube)
        CreatePrimitivePart(visual.transform, "Torso_Chest", PrimitiveType.Cube,
            new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.45f, 0.55f, 0.55f), armorBlue);

        // 2. 허리 벨트 (Cube)
        CreatePrimitivePart(visual.transform, "Torso_Belt", PrimitiveType.Cube,
            new Vector3(0f, 0.82f, 0f), Vector3.zero, new Vector3(0.48f, 0.14f, 0.58f), armorDark);

        // 3. 머리 (Sphere)
        CreatePrimitivePart(visual.transform, "Head", PrimitiveType.Sphere,
            new Vector3(0f, 1.68f, 0f), Vector3.zero, new Vector3(0.46f, 0.46f, 0.46f), skinColor);

        // 4. 투구 윗부분 (Sphere)
        CreatePrimitivePart(visual.transform, "Helmet_Top", PrimitiveType.Sphere,
            new Vector3(-0.02f, 1.74f, 0f), Vector3.zero, new Vector3(0.50f, 0.44f, 0.50f), armorBlue);

        // 5. 바이저/고글 (+X 정면 표시, Cube)
        CreatePrimitivePart(visual.transform, "Helmet_Visor", PrimitiveType.Cube,
            new Vector3(0.20f, 1.68f, 0f), Vector3.zero, new Vector3(0.14f, 0.11f, 0.34f), visorGold);

        // 6. 투구 깃털 장식 (Capsule)
        CreatePrimitivePart(visual.transform, "Helmet_Crest", PrimitiveType.Capsule,
            new Vector3(-0.14f, 1.96f, 0f), new Vector3(0f, 0f, 25f), new Vector3(0.10f, 0.18f, 0.10f), shieldWood);

        // 7. 왼쪽 어깨 갑옷 (Sphere - 방패 든 팔 쪽)
        CreatePrimitivePart(visual.transform, "Shoulder_Left", PrimitiveType.Sphere,
            new Vector3(0f, 1.36f, 0.36f), Vector3.zero, new Vector3(0.26f, 0.24f, 0.26f), armorBlue);

        // 8. 왼팔 (Capsule)
        CreatePrimitivePart(visual.transform, "Arm_Left", PrimitiveType.Capsule,
            new Vector3(0.12f, 1.12f, 0.38f), new Vector3(0f, 0f, -25f), new Vector3(0.16f, 0.24f, 0.16f), skinColor);

        // 9. 오른다리 (Capsule)
        CreatePrimitivePart(visual.transform, "Leg_Right", PrimitiveType.Capsule,
            new Vector3(0f, 0.42f, -0.15f), Vector3.zero, new Vector3(0.19f, 0.40f, 0.19f), armorDark);

        // 10. 왼다리 (Capsule)
        CreatePrimitivePart(visual.transform, "Leg_Left", PrimitiveType.Capsule,
            new Vector3(0f, 0.42f, 0.15f), Vector3.zero, new Vector3(0.19f, 0.40f, 0.19f), armorDark);

        // 11. 방패 몸체 (Cylinder)
        CreatePrimitivePart(visual.transform, "Shield_Body", PrimitiveType.Cylinder,
            new Vector3(0.28f, 1.08f, 0.44f), new Vector3(0f, 0f, 90f), new Vector3(0.56f, 0.04f, 0.56f), shieldWood);

        // 12. 방패 중앙 장식 (Sphere)
        CreatePrimitivePart(visual.transform, "Shield_Boss", PrimitiveType.Sphere,
            new Vector3(0.32f, 1.08f, 0.44f), Vector3.zero, new Vector3(0.12f, 0.22f, 0.22f), visorGold);

        // ★ 오른쪽 어깨 관절 피벗 (WeaponPivot) : 이 축을 중심으로 오른팔과 검이 함께 회전하며 휘둘림
        GameObject weaponPivot = new GameObject("WeaponPivot");
        weaponPivot.transform.SetParent(visual.transform, false);
        weaponPivot.transform.localPosition = new Vector3(0f, 1.36f, -0.36f);
        weaponPivot.transform.localRotation = Quaternion.identity;

        // 13. 오른쪽 어깨 갑옷 (Sphere - WeaponPivot 기준 로컬 좌표 0,0,0)
        CreatePrimitivePart(weaponPivot.transform, "Shoulder_Right", PrimitiveType.Sphere,
            Vector3.zero, Vector3.zero, new Vector3(0.26f, 0.24f, 0.26f), armorBlue);

        // 14. 오른팔 (Capsule - 어깨 피벗에서 앞으로 뻗음)
        CreatePrimitivePart(weaponPivot.transform, "Arm_Right", PrimitiveType.Capsule,
            new Vector3(0.14f, -0.18f, 0f), new Vector3(0f, 0f, 38f), new Vector3(0.16f, 0.24f, 0.16f), skinColor);

        // 15. 검 손잡이/코등이 (Cube)
        CreatePrimitivePart(weaponPivot.transform, "Weapon_Hilt", PrimitiveType.Cube,
            new Vector3(0.32f, -0.26f, 0f), new Vector3(0f, 0f, -35f), new Vector3(0.08f, 0.24f, 0.20f), visorGold);

        // 16. 검날 (Cube - 손잡이 끝에서 길게 뻗어 크게 휘둘림)
        CreatePrimitivePart(weaponPivot.transform, "Weapon_Blade", PrimitiveType.Cube,
            new Vector3(0.58f, 0.08f, 0f), new Vector3(0f, 0f, -35f), new Vector3(0.07f, 0.85f, 0.12f), bladeSilver);
    }

    private static GameObject CreatePrimitivePart(
        Transform parent,
        string partName,
        PrimitiveType type,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localEulerAngles = localEuler;
        part.transform.localScale = localScale;

        Collider col = part.GetComponent<Collider>();
        if (col != null)
        {
            DestroyImmediate(col);
        }

        Renderer rend = part.GetComponent<Renderer>();
        if (rend != null && mat != null)
        {
            rend.sharedMaterial = mat;
        }

        return part;
    }

    private Material GetOrCreateMaterial(string matName, Color color)
    {
        string matPath = $"{outputFolder}/Materials/{matName}.mat".Replace("\\", "/");
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", color);
        }

        AssetDatabase.CreateAsset(mat, matPath);
        return mat;
    }

    private Sprite CreateOrLoadDefaultSprite()
    {
        EnsureFolderExists(outputFolder);
        string pngPath = $"{outputFolder}/DefaultPlayerSquare.png".Replace("\\", "/");
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        if (existing != null) return existing;

        Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[64 * 64];
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                bool isEye = (y >= 38 && y <= 46) && (x >= 38 && x <= 48);
                pixels[y * 64 + x] = isEye ? Color.black : Color.white;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        File.WriteAllBytes(pngPath, tex.EncodeToPNG());
        DestroyImmediate(tex);

        AssetDatabase.ImportAsset(pngPath);
        TextureImporter importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64f;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
    }
}
#endif
