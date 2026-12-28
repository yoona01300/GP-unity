#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Unity 에디터에서 3종의 몬스터(고블린 도적, 오크 전사, 암흑 기사)를 각각 정확히 20개의 기본 도형(Primitive)으로
/// 조립하고, 각 몬스터별 5종 애니메이션 클립(Idle, Walk, Attack, Hit, Death)과 Animator Controller까지
/// 한 번에 생성·배치해 주는 에디터 툴입니다.
/// * 반드시 Assets/Editor/ 폴더 안에 넣어 사용하세요.
/// </summary>
public class MonsterBuilderEditor : EditorWindow
{
    private const string DefaultOutputFolder = "Assets/Animations/Monsters";
    private string outputFolder = DefaultOutputFolder;
    private float transitionDuration = 0.05f;
    private bool spawnFacingLeft = true;
    private Vector2 scrollPos;

    [MenuItem("Tools/Monster Builder (3 Monsters - 20 Primitives Each)")]
    public static void OpenWindow()
    {
        var window = GetWindow<MonsterBuilderEditor>("Monster Builder");
        window.minSize = new Vector2(460f, 520f);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("3종 몬스터 자동 생성기 (각 몬스터 = 기본 도형 20개)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "1) 고블린 도적, 오크 전사, 암흑 기사 3종을 각각 정확히 20개의 기본 도형으로 조립합니다.\n" +
            "2) 각 몬스터마다 전용 5종 애니메이션 클립(Idle, Walk, Attack, Hit, Death)과 Animator Controller를 생성합니다.\n" +
            "3) 팔다리 관절(LeftLegPivot, RightLegPivot, WeaponPivot, LeftArmPivot)이 실제로 움직입니다.",
            MessageType.Info);

        EditorGUILayout.Space(8);
        outputFolder = EditorGUILayout.TextField("저장 폴더", outputFolder);
        transitionDuration = EditorGUILayout.Slider("상태 전환 시간(초)", transitionDuration, 0f, 0.5f);
        spawnFacingLeft = EditorGUILayout.ToggleLeft("생성 시 왼쪽(-X, 플레이어 방향)을 바라보도록 배치", spawnFacingLeft);

        EditorGUILayout.Space(12);
        GUI.backgroundColor = new Color(0.95f, 0.55f, 0.45f);
        if (GUILayout.Button("★ 3마리 몬스터 한 번에 모두 생성 및 씬 배치", GUILayout.Height(40)))
        {
            SpawnAllThreeMonsters();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("개별 몬스터 생성", EditorStyles.boldLabel);

        if (GUILayout.Button("1. 고블린 도적 생성 (20 Primitives + 5 Animations)", GUILayout.Height(30)))
        {
            CreateMonster(MonsterArchetype.GoblinRaider, new Vector3(3.5f, 0f, 0f));
        }
        if (GUILayout.Button("2. 오크 전사 생성 (20 Primitives + 5 Animations)", GUILayout.Height(30)))
        {
            CreateMonster(MonsterArchetype.OrcBrute, new Vector3(6.0f, 0f, 0f));
        }
        if (GUILayout.Button("3. 암흑 기사 생성 (20 Primitives + 5 Animations)", GUILayout.Height(30)))
        {
            CreateMonster(MonsterArchetype.DarkKnight, new Vector3(8.5f, 0f, 0f));
        }

        EditorGUILayout.EndScrollView();
    }

    private void SpawnAllThreeMonsters()
    {
        GameObject m1 = CreateMonster(MonsterArchetype.GoblinRaider, new Vector3(3.5f, 0f, 0f));
        GameObject m2 = CreateMonster(MonsterArchetype.OrcBrute, new Vector3(6.0f, 0f, 0f));
        GameObject m3 = CreateMonster(MonsterArchetype.DarkKnight, new Vector3(8.5f, 0f, 0f));

        Selection.objects = new Object[] { m1, m2, m3 };
        Debug.Log("[MonsterBuilder] 3마리 몬스터(각 20개 기본 도형 + 5종 애니메이션) 생성 및 배치 완료!");
    }

    private GameObject CreateMonster(MonsterArchetype archetype, Vector3 worldPos)
    {
        string typeName = archetype.ToString();
        string monsterFolder = $"{outputFolder}/{typeName}".Replace("\\", "/");
        EnsureFolderExists(monsterFolder);

        // 1. 몬스터 전용 5종 애니메이션 클립 생성
        AnimationClip idleClip = CreateOrUpdateClip($"{monsterFolder}/{typeName}_Idle.anim",
            c => BuildMonsterIdleClip(c, archetype), isLoop: true);
        AnimationClip walkClip = CreateOrUpdateClip($"{monsterFolder}/{typeName}_Walk.anim",
            c => BuildMonsterWalkClip(c, archetype), isLoop: true);
        AnimationClip attackClip = CreateOrUpdateClip($"{monsterFolder}/{typeName}_Attack.anim",
            c => BuildMonsterAttackClip(c, archetype), isLoop: false);
        AnimationClip hitClip = CreateOrUpdateClip($"{monsterFolder}/{typeName}_Hit.anim",
            c => BuildMonsterHitClip(c, archetype), isLoop: false);
        AnimationClip deathClip = CreateOrUpdateClip($"{monsterFolder}/{typeName}_Death.anim",
            c => BuildMonsterDeathClip(c, archetype), isLoop: false);

        // 2. Animator Controller 생성
        string controllerPath = $"{monsterFolder}/{typeName}Animator.controller";
        AnimatorController controller = MonsterAnimationControllerEditor.BuildMonsterAnimatorControllerAsset(
            controllerPath,
            idleClip,
            walkClip,
            attackClip,
            hitClip,
            deathClip,
            transitionDuration);

        // 3. 씬 오브젝트 조립 (정확히 20개의 기본 도형)
        GameObject root = new GameObject($"Monster_{typeName}");
        root.transform.position = worldPos;
        if (spawnFacingLeft)
        {
            root.transform.localScale = new Vector3(-1f, 1f, 1f);
        }
        Undo.RegisterCreatedObjectUndo(root, $"Create {typeName}");

        Animator animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        int primitiveCount = Build20PrimitiveVisual(root.transform, archetype);

        MonsterAnimationController ctrl = root.AddComponent<MonsterAnimationController>();
        ctrl.archetype = archetype;
        ctrl.idleClip = idleClip;
        ctrl.walkClip = walkClip;
        ctrl.attackClip = attackClip;
        ctrl.hitClip = hitClip;
        ctrl.deathClip = deathClip;
        ctrl.animatorTransitionDuration = transitionDuration;

        // 타입별 스탯 미세 조정
        SerializedObject so = new SerializedObject(ctrl);
        switch (archetype)
        {
            case MonsterArchetype.GoblinRaider:
                so.FindProperty("maxHealth").floatValue = 60f;
                so.FindProperty("currentHealth").floatValue = 60f;
                so.FindProperty("moveSpeed").floatValue = 3.4f;
                so.FindProperty("attackRange").floatValue = 1.4f;
                break;
            case MonsterArchetype.OrcBrute:
                so.FindProperty("maxHealth").floatValue = 150f;
                so.FindProperty("currentHealth").floatValue = 150f;
                so.FindProperty("moveSpeed").floatValue = 2.0f;
                so.FindProperty("attackRange").floatValue = 1.9f;
                break;
            case MonsterArchetype.DarkKnight:
                so.FindProperty("maxHealth").floatValue = 120f;
                so.FindProperty("currentHealth").floatValue = 120f;
                so.FindProperty("moveSpeed").floatValue = 2.5f;
                so.FindProperty("attackRange").floatValue = 1.8f;
                break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log($"[MonsterBuilder] {typeName} 생성 완료 (사용된 기본 도형 개수: {primitiveCount}개)");
        return root;
    }

    // =========================================================================
    // 20개 기본 도형(Primitive) 조립 로직 (타입별 외형 차별화)
    // =========================================================================
    private int Build20PrimitiveVisual(Transform root, MonsterArchetype archetype)
    {
        EnsureFolderExists($"{outputFolder}/Materials");

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root, false);
        visual.transform.localPosition = Vector3.zero;

        int count = 0;

        if (archetype == MonsterArchetype.GoblinRaider)
        {
            Material skinGreen = GetOrCreateMaterial("Goblin_Skin", new Color(0.32f, 0.68f, 0.25f));
            Material vestBrown = GetOrCreateMaterial("Goblin_Vest", new Color(0.45f, 0.28f, 0.14f));
            Material eyeYellow = GetOrCreateMaterial("Goblin_Eye", new Color(1.0f, 0.85f, 0.1f));
            Material bladeIron = GetOrCreateMaterial("Goblin_Blade", new Color(0.75f, 0.78f, 0.82f));
            Material clothRed = GetOrCreateMaterial("Goblin_Bandana", new Color(0.78f, 0.18f, 0.18f));

            // 1. 몸통 (Cube)
            AddPart(visual.transform, "Part01_Torso", PrimitiveType.Cube, new Vector3(0f, 0.88f, 0f), new Vector3(0f, 0f, -10f), new Vector3(0.38f, 0.44f, 0.42f), vestBrown, ref count);
            // 2. 허리띠 (Cube)
            AddPart(visual.transform, "Part02_Belt", PrimitiveType.Cube, new Vector3(0f, 0.64f, 0f), Vector3.zero, new Vector3(0.40f, 0.10f, 0.44f), clothRed, ref count);
            // 3. 머리 (Sphere)
            AddPart(visual.transform, "Part03_Head", PrimitiveType.Sphere, new Vector3(0.08f, 1.28f, 0f), Vector3.zero, new Vector3(0.44f, 0.40f, 0.42f), skinGreen, ref count);
            // 4. 뾰족 코 (Cone 대용 Cylinder/Capsule)
            AddPart(visual.transform, "Part04_Nose", PrimitiveType.Capsule, new Vector3(0.30f, 1.26f, 0f), new Vector3(0f, 0f, -75f), new Vector3(0.09f, 0.12f, 0.09f), skinGreen, ref count);
            // 5. 왼쪽 귀 (Cube)
            AddPart(visual.transform, "Part05_EarL", PrimitiveType.Cube, new Vector3(0.02f, 1.32f, 0.28f), new Vector3(25f, -20f, 0f), new Vector3(0.08f, 0.12f, 0.26f), skinGreen, ref count);
            // 6. 오른쪽 귀 (Cube)
            AddPart(visual.transform, "Part06_EarR", PrimitiveType.Cube, new Vector3(0.02f, 1.32f, -0.28f), new Vector3(-25f, 20f, 0f), new Vector3(0.08f, 0.12f, 0.26f), skinGreen, ref count);
            // 7. 왼쪽 눈 (Sphere)
            AddPart(visual.transform, "Part07_EyeL", PrimitiveType.Sphere, new Vector3(0.24f, 1.33f, 0.11f), Vector3.zero, new Vector3(0.09f, 0.09f, 0.09f), eyeYellow, ref count);
            // 8. 오른쪽 눈 (Sphere)
            AddPart(visual.transform, "Part08_EyeR", PrimitiveType.Sphere, new Vector3(0.24f, 1.33f, -0.11f), Vector3.zero, new Vector3(0.09f, 0.09f, 0.09f), eyeYellow, ref count);
            // 9. 두건 (Cylinder)
            AddPart(visual.transform, "Part09_Bandana", PrimitiveType.Cylinder, new Vector3(0.06f, 1.39f, 0f), new Vector3(0f, 0f, -12f), new Vector3(0.45f, 0.05f, 0.45f), clothRed, ref count);
            // 10. 등 배낭 (Sphere)
            AddPart(visual.transform, "Part10_Backpack", PrimitiveType.Sphere, new Vector3(-0.26f, 0.94f, 0f), Vector3.zero, new Vector3(0.28f, 0.34f, 0.34f), vestBrown, ref count);

            // 관절 피벗들
            Transform leftLegPivot = CreatePivot(visual.transform, "LeftLegPivot", new Vector3(0f, 0.60f, 0.13f));
            Transform rightLegPivot = CreatePivot(visual.transform, "RightLegPivot", new Vector3(0f, 0.60f, -0.13f));
            Transform leftArmPivot = CreatePivot(visual.transform, "LeftArmPivot", new Vector3(0.04f, 1.04f, 0.28f));
            Transform weaponPivot = CreatePivot(visual.transform, "WeaponPivot", new Vector3(0.04f, 1.04f, -0.28f));

            // 11. 왼다리 (Capsule)
            AddPart(leftLegPivot, "Part11_LegL", PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f), Vector3.zero, new Vector3(0.14f, 0.24f, 0.14f), skinGreen, ref count);
            // 12. 왼발 (Cube)
            AddPart(leftLegPivot, "Part12_FootL", PrimitiveType.Cube, new Vector3(0.06f, -0.52f, 0f), Vector3.zero, new Vector3(0.24f, 0.10f, 0.16f), vestBrown, ref count);
            // 13. 오른다리 (Capsule)
            AddPart(rightLegPivot, "Part13_LegR", PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f), Vector3.zero, new Vector3(0.14f, 0.24f, 0.14f), skinGreen, ref count);
            // 14. 오른발 (Cube)
            AddPart(rightLegPivot, "Part14_FootR", PrimitiveType.Cube, new Vector3(0.06f, -0.52f, 0f), Vector3.zero, new Vector3(0.24f, 0.10f, 0.16f), vestBrown, ref count);

            // 15. 왼팔 (Capsule)
            AddPart(leftArmPivot, "Part15_ArmL", PrimitiveType.Capsule, new Vector3(0.08f, -0.18f, 0f), new Vector3(0f, 0f, 25f), new Vector3(0.12f, 0.20f, 0.12f), skinGreen, ref count);
            // 16. 왼손 단검 (Cube)
            AddPart(leftArmPivot, "Part16_OffDagger", PrimitiveType.Cube, new Vector3(0.26f, -0.24f, 0f), new Vector3(0f, 0f, -55f), new Vector3(0.06f, 0.36f, 0.08f), bladeIron, ref count);

            // 17. 오른어깨 (Sphere)
            AddPart(weaponPivot, "Part17_ShoulderR", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.18f, 0.18f, 0.18f), vestBrown, ref count);
            // 18. 오른팔 (Capsule)
            AddPart(weaponPivot, "Part18_ArmR", PrimitiveType.Capsule, new Vector3(0.10f, -0.18f, 0f), new Vector3(0f, 0f, 30f), new Vector3(0.12f, 0.20f, 0.12f), skinGreen, ref count);
            // 19. 주무기 단검 손잡이 (Cylinder)
            AddPart(weaponPivot, "Part19_DaggerHilt", PrimitiveType.Cylinder, new Vector3(0.22f, -0.26f, 0f), new Vector3(0f, 0f, -45f), new Vector3(0.07f, 0.10f, 0.07f), vestBrown, ref count);
            // 20. 주무기 톱니 단검날 (Cube)
            AddPart(weaponPivot, "Part20_DaggerBlade", PrimitiveType.Cube, new Vector3(0.42f, -0.06f, 0f), new Vector3(0f, 0f, -45f), new Vector3(0.06f, 0.52f, 0.11f), bladeIron, ref count);
        }
        else if (archetype == MonsterArchetype.OrcBrute)
        {
            Material orcSkin = GetOrCreateMaterial("Orc_Skin", new Color(0.24f, 0.44f, 0.22f));
            Material armorIron = GetOrCreateMaterial("Orc_Iron", new Color(0.25f, 0.26f, 0.28f));
            Material tuskIvory = GetOrCreateMaterial("Orc_Tusk", new Color(0.95f, 0.92f, 0.80f));
            Material eyeRed = GetOrCreateMaterial("Orc_Eye", new Color(0.95f, 0.15f, 0.15f));
            Material woodHandle = GetOrCreateMaterial("Orc_Wood", new Color(0.42f, 0.24f, 0.12f));

            // 1. 거대한 상체 (Cube)
            AddPart(visual.transform, "Part01_Torso", PrimitiveType.Cube, new Vector3(0f, 1.32f, 0f), new Vector3(0f, 0f, -6f), new Vector3(0.68f, 0.76f, 0.84f), orcSkin, ref count);
            // 2. 가슴 철판 (Cube)
            AddPart(visual.transform, "Part02_ChestPlate", PrimitiveType.Cube, new Vector3(0.28f, 1.36f, 0f), new Vector3(0f, 0f, -6f), new Vector3(0.18f, 0.54f, 0.68f), armorIron, ref count);
            // 3. 허리 갑옷 (Cylinder)
            AddPart(visual.transform, "Part03_Waist", PrimitiveType.Cylinder, new Vector3(0f, 0.90f, 0f), Vector3.zero, new Vector3(0.72f, 0.14f, 0.82f), armorIron, ref count);
            // 4. 머리 (Cube - 각진 오크 머리)
            AddPart(visual.transform, "Part04_Head", PrimitiveType.Cube, new Vector3(0.08f, 1.88f, 0f), Vector3.zero, new Vector3(0.46f, 0.44f, 0.46f), orcSkin, ref count);
            // 5. 아래턱 (Cube)
            AddPart(visual.transform, "Part05_Jaw", PrimitiveType.Cube, new Vector3(0.16f, 1.72f, 0f), Vector3.zero, new Vector3(0.42f, 0.16f, 0.48f), orcSkin, ref count);
            // 6. 왼쪽 엄니 (Capsule)
            AddPart(visual.transform, "Part06_TuskL", PrimitiveType.Capsule, new Vector3(0.35f, 1.80f, 0.15f), new Vector3(0f, 0f, -15f), new Vector3(0.06f, 0.11f, 0.06f), tuskIvory, ref count);
            // 7. 오른쪽 엄니 (Capsule)
            AddPart(visual.transform, "Part07_TuskR", PrimitiveType.Capsule, new Vector3(0.35f, 1.80f, -0.15f), new Vector3(0f, 0f, -15f), new Vector3(0.06f, 0.11f, 0.06f), tuskIvory, ref count);
            // 8. 왼쪽 눈 (Sphere)
            AddPart(visual.transform, "Part08_EyeL", PrimitiveType.Sphere, new Vector3(0.30f, 1.93f, 0.12f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.08f), eyeRed, ref count);
            // 9. 오른쪽 눈 (Sphere)
            AddPart(visual.transform, "Part09_EyeR", PrimitiveType.Sphere, new Vector3(0.30f, 1.93f, -0.12f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.08f), eyeRed, ref count);
            // 10. 왼쪽 어깨 견갑 (Sphere)
            AddPart(visual.transform, "Part10_PauldronL", PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0.52f), Vector3.zero, new Vector3(0.42f, 0.36f, 0.42f), armorIron, ref count);

            // 관절 피벗들
            Transform leftLegPivot = CreatePivot(visual.transform, "LeftLegPivot", new Vector3(0f, 0.80f, 0.22f));
            Transform rightLegPivot = CreatePivot(visual.transform, "RightLegPivot", new Vector3(0f, 0.80f, -0.22f));
            Transform leftArmPivot = CreatePivot(visual.transform, "LeftArmPivot", new Vector3(0.05f, 1.54f, 0.52f));
            Transform weaponPivot = CreatePivot(visual.transform, "WeaponPivot", new Vector3(0.05f, 1.54f, -0.52f));

            // 11. 왼다리 (Capsule)
            AddPart(leftLegPivot, "Part11_LegL", PrimitiveType.Capsule, new Vector3(0f, -0.34f, 0f), Vector3.zero, new Vector3(0.26f, 0.36f, 0.26f), orcSkin, ref count);
            // 12. 왼발 장화 (Cube)
            AddPart(leftLegPivot, "Part12_BootL", PrimitiveType.Cube, new Vector3(0.06f, -0.72f, 0f), Vector3.zero, new Vector3(0.34f, 0.14f, 0.28f), armorIron, ref count);
            // 13. 오른다리 (Capsule)
            AddPart(rightLegPivot, "Part13_LegR", PrimitiveType.Capsule, new Vector3(0f, -0.34f, 0f), Vector3.zero, new Vector3(0.26f, 0.36f, 0.26f), orcSkin, ref count);
            // 14. 오른발 장화 (Cube)
            AddPart(rightLegPivot, "Part14_BootR", PrimitiveType.Cube, new Vector3(0.06f, -0.72f, 0f), Vector3.zero, new Vector3(0.34f, 0.14f, 0.28f), armorIron, ref count);

            // 15. 왼팔 (Capsule)
            AddPart(leftArmPivot, "Part15_ArmL", PrimitiveType.Capsule, new Vector3(0.10f, -0.30f, 0f), new Vector3(0f, 0f, 20f), new Vector3(0.24f, 0.34f, 0.24f), orcSkin, ref count);
            // 16. 왼손 건틀릿 (Cube)
            AddPart(leftArmPivot, "Part16_GauntletL", PrimitiveType.Cube, new Vector3(0.20f, -0.56f, 0f), Vector3.zero, new Vector3(0.26f, 0.22f, 0.26f), armorIron, ref count);

            // 17. 오른쪽 어깨 견갑 (Sphere)
            AddPart(weaponPivot, "Part17_PauldronR", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.42f, 0.36f, 0.42f), armorIron, ref count);
            // 18. 오른팔 (Capsule)
            AddPart(weaponPivot, "Part18_ArmR", PrimitiveType.Capsule, new Vector3(0.14f, -0.30f, 0f), new Vector3(0f, 0f, 28f), new Vector3(0.24f, 0.34f, 0.24f), orcSkin, ref count);
            // 19. 대형 철퇴 자루 (Cylinder)
            AddPart(weaponPivot, "Part19_ClubShaft", PrimitiveType.Cylinder, new Vector3(0.48f, -0.18f, 0f), new Vector3(0f, 0f, -45f), new Vector3(0.10f, 0.55f, 0.10f), woodHandle, ref count);
            // 20. 대형 철퇴 머리 (Cylinder)
            AddPart(weaponPivot, "Part20_ClubHead", PrimitiveType.Cylinder, new Vector3(0.82f, 0.16f, 0f), new Vector3(0f, 0f, -45f), new Vector3(0.36f, 0.26f, 0.36f), armorIron, ref count);
        }
        else // DarkKnight
        {
            Material plateBlack = GetOrCreateMaterial("DK_PlateBlack", new Color(0.14f, 0.14f, 0.18f));
            Material trimCrimson = GetOrCreateMaterial("DK_Crimson", new Color(0.72f, 0.12f, 0.16f));
            Material hornSilver = GetOrCreateMaterial("DK_Horn", new Color(0.78f, 0.80f, 0.85f));
            Material greatswordGlow = GetOrCreateMaterial("DK_Blade", new Color(0.62f, 0.20f, 0.85f));

            // 1. 흉갑 (Cube)
            AddPart(visual.transform, "Part01_Chest", PrimitiveType.Cube, new Vector3(0f, 1.22f, 0f), Vector3.zero, new Vector3(0.50f, 0.62f, 0.62f), plateBlack, ref count);
            // 2. 망토 (Cube)
            AddPart(visual.transform, "Part02_Cape", PrimitiveType.Cube, new Vector3(-0.30f, 0.92f, 0f), new Vector3(0f, 0f, -12f), new Vector3(0.08f, 1.05f, 0.66f), trimCrimson, ref count);
            // 3. 허리 갑주 (Cube)
            AddPart(visual.transform, "Part03_Waist", PrimitiveType.Cube, new Vector3(0f, 0.86f, 0f), Vector3.zero, new Vector3(0.52f, 0.14f, 0.64f), trimCrimson, ref count);
            // 4. 투구 본체 (Cylinder)
            AddPart(visual.transform, "Part04_Helmet", PrimitiveType.Cylinder, new Vector3(0f, 1.76f, 0f), Vector3.zero, new Vector3(0.46f, 0.22f, 0.46f), plateBlack, ref count);
            // 5. 투구 정수리 (Sphere)
            AddPart(visual.transform, "Part05_HelmetDome", PrimitiveType.Sphere, new Vector3(0f, 1.94f, 0f), Vector3.zero, new Vector3(0.46f, 0.24f, 0.46f), plateBlack, ref count);
            // 6. 붉은 안광 바이저 (Cube)
            AddPart(visual.transform, "Part06_VisorSlit", PrimitiveType.Cube, new Vector3(0.21f, 1.78f, 0f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.34f), trimCrimson, ref count);
            // 7. 왼쪽 뿔 (Capsule)
            AddPart(visual.transform, "Part07_HornL", PrimitiveType.Capsule, new Vector3(0.04f, 2.02f, 0.26f), new Vector3(32f, 0f, -15f), new Vector3(0.09f, 0.22f, 0.09f), hornSilver, ref count);
            // 8. 오른쪽 뿔 (Capsule)
            AddPart(visual.transform, "Part08_HornR", PrimitiveType.Capsule, new Vector3(0.04f, 2.02f, -0.26f), new Vector3(-32f, 0f, -15f), new Vector3(0.09f, 0.22f, 0.09f), hornSilver, ref count);
            // 9. 왼쪽 스파이크 어깨 (Cube)
            AddPart(visual.transform, "Part09_PauldronL", PrimitiveType.Cube, new Vector3(0f, 1.46f, 0.42f), new Vector3(20f, 0f, 0f), new Vector3(0.36f, 0.28f, 0.34f), plateBlack, ref count);

            // 관절 피벗들
            Transform leftLegPivot = CreatePivot(visual.transform, "LeftLegPivot", new Vector3(0f, 0.78f, 0.17f));
            Transform rightLegPivot = CreatePivot(visual.transform, "RightLegPivot", new Vector3(0f, 0.78f, -0.17f));
            Transform leftArmPivot = CreatePivot(visual.transform, "LeftArmPivot", new Vector3(0f, 1.42f, 0.42f));
            Transform weaponPivot = CreatePivot(visual.transform, "WeaponPivot", new Vector3(0f, 1.42f, -0.42f));

            // 10. 왼허벅지 (Capsule)
            AddPart(leftLegPivot, "Part10_LegL", PrimitiveType.Capsule, new Vector3(0f, -0.34f, 0f), Vector3.zero, new Vector3(0.20f, 0.36f, 0.20f), plateBlack, ref count);
            // 11. 왼발 갑옷 (Cube)
            AddPart(leftLegPivot, "Part11_GreaveL", PrimitiveType.Cube, new Vector3(0.05f, -0.72f, 0f), Vector3.zero, new Vector3(0.28f, 0.12f, 0.22f), hornSilver, ref count);
            // 12. 오른허벅지 (Capsule)
            AddPart(rightLegPivot, "Part12_LegR", PrimitiveType.Capsule, new Vector3(0f, -0.34f, 0f), Vector3.zero, new Vector3(0.20f, 0.36f, 0.20f), plateBlack, ref count);
            // 13. 오른발 갑옷 (Cube)
            AddPart(rightLegPivot, "Part13_GreaveR", PrimitiveType.Cube, new Vector3(0.05f, -0.72f, 0f), Vector3.zero, new Vector3(0.28f, 0.12f, 0.22f), hornSilver, ref count);

            // 14. 왼팔 (Capsule)
            AddPart(leftArmPivot, "Part14_ArmL", PrimitiveType.Capsule, new Vector3(0.10f, -0.24f, 0f), new Vector3(0f, 0f, 22f), new Vector3(0.17f, 0.26f, 0.17f), plateBlack, ref count);
            // 15. 다각형 타워 실드 (Cube)
            AddPart(leftArmPivot, "Part15_TowerShield", PrimitiveType.Cube, new Vector3(0.26f, -0.28f, 0.08f), Vector3.zero, new Vector3(0.08f, 0.78f, 0.48f), plateBlack, ref count);
            // 16. 방패 문양 (Cube)
            AddPart(leftArmPivot, "Part16_ShieldTrim", PrimitiveType.Cube, new Vector3(0.31f, -0.28f, 0.08f), Vector3.zero, new Vector3(0.04f, 0.56f, 0.24f), trimCrimson, ref count);

            // 17. 오른쪽 어깨 갑옷 (Cube)
            AddPart(weaponPivot, "Part17_PauldronR", PrimitiveType.Cube, Vector3.zero, new Vector3(-20f, 0f, 0f), new Vector3(0.36f, 0.28f, 0.34f), plateBlack, ref count);
            // 18. 오른팔 (Capsule)
            AddPart(weaponPivot, "Part18_ArmR", PrimitiveType.Capsule, new Vector3(0.14f, -0.22f, 0f), new Vector3(0f, 0f, 34f), new Vector3(0.17f, 0.26f, 0.17f), plateBlack, ref count);
            // 19. 마검 코등이/자루 (Cube)
            AddPart(weaponPivot, "Part19_GreatswordHilt", PrimitiveType.Cube, new Vector3(0.34f, -0.28f, 0f), new Vector3(0f, 0f, -38f), new Vector3(0.10f, 0.30f, 0.26f), hornSilver, ref count);
            // 20. 마검 검신 (Cube)
            AddPart(weaponPivot, "Part20_GreatswordBlade", PrimitiveType.Cube, new Vector3(0.68f, 0.14f, 0f), new Vector3(0f, 0f, -38f), new Vector3(0.08f, 1.05f, 0.16f), greatswordGlow, ref count);
        }

        return count;
    }

    private static Transform CreatePivot(Transform parent, string name, Vector3 localPos)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = localPos;
        pivot.transform.localRotation = Quaternion.identity;
        return pivot.transform;
    }

    private static void AddPart(
        Transform parent,
        string partName,
        PrimitiveType type,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Material mat,
        ref int counter)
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

        counter++;
    }

    // =========================================================================
    // 몬스터 5종 애니메이션 클립 생성 (Idle, Walk, Attack, Hit, Death)
    // =========================================================================
    private AnimationClip CreateOrUpdateClip(string assetPath, System.Action<AnimationClip> builder, bool isLoop)
    {
        assetPath = assetPath.Replace("\\", "/");
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        bool isNew = clip == null;

        if (isNew) clip = new AnimationClip();
        else clip.ClearCurves();

        clip.frameRate = 60f;
        builder(clip);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = isLoop;
        settings.loopBlend = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew) AssetDatabase.CreateAsset(clip, assetPath);
        else EditorUtility.SetDirty(clip);

        return clip;
    }

    private static void SetScaleCurve(AnimationClip clip, string path, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalScale.x"), x);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalScale.y"), y);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalScale.z"), z);
    }

    private static void SetEulerCurve(AnimationClip clip, string path, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.x"), x);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.y"), y);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.z"), z);
    }

    private static void SetEulerZCurve(AnimationClip clip, string path, AnimationCurve z)
    {
        AnimationCurve zero = AnimationCurve.Constant(0f, z.keys[z.length - 1].time, 0f);
        SetEulerCurve(clip, path, zero, zero, z);
    }

    private static void BuildMonsterIdleClip(AnimationClip clip, MonsterArchetype archetype)
    {
        float breathAmp = archetype == MonsterArchetype.OrcBrute ? 0.06f : 0.04f;
        SetScaleCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.5f, 1.00f - breathAmp * 0.5f), new Keyframe(1.0f, 1.00f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.5f, 1.00f + breathAmp), new Keyframe(1.0f, 1.00f)),
            AnimationCurve.Constant(0f, 1.0f, 1.0f));
        SetEulerZCurve(clip, "Visual", AnimationCurve.Constant(0f, 1.0f, 0f));

        SetEulerZCurve(clip, "Visual/WeaponPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 8f), new Keyframe(1.0f, 0f)));
        SetEulerZCurve(clip, "Visual/LeftArmPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, -6f), new Keyframe(1.0f, 0f)));
    }

    private static void BuildMonsterWalkClip(AnimationClip clip, MonsterArchetype archetype)
    {
        float cycle = archetype == MonsterArchetype.GoblinRaider ? 0.40f : 0.60f;
        float half = cycle * 0.5f;
        float q1 = cycle * 0.25f;
        float q3 = cycle * 0.75f;
        float legAngle = archetype == MonsterArchetype.GoblinRaider ? 36f : 26f;

        // 상체 바운스
        SetScaleCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(q1, 0.97f), new Keyframe(half, 1.00f), new Keyframe(q3, 0.97f), new Keyframe(cycle, 1.00f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(q1, 1.05f), new Keyframe(half, 1.00f), new Keyframe(q3, 1.05f), new Keyframe(cycle, 1.00f)),
            AnimationCurve.Constant(0f, cycle, 1.0f));
        SetEulerZCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(q1, -5f), new Keyframe(half, 0f), new Keyframe(q3, 5f), new Keyframe(cycle, 0f)));

        // 양다리 교차 스윙
        SetEulerZCurve(clip, "Visual/LeftLegPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(q1, legAngle), new Keyframe(half, 0f), new Keyframe(q3, -legAngle), new Keyframe(cycle, 0f)));
        SetEulerZCurve(clip, "Visual/RightLegPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(q1, -legAngle), new Keyframe(half, 0f), new Keyframe(q3, legAngle), new Keyframe(cycle, 0f)));

        // 양팔 교차 스윙
        SetEulerZCurve(clip, "Visual/WeaponPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(q1, 20f), new Keyframe(half, 0f), new Keyframe(q3, -20f), new Keyframe(cycle, 0f)));
        SetEulerZCurve(clip, "Visual/LeftArmPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(q1, -20f), new Keyframe(half, 0f), new Keyframe(q3, 20f), new Keyframe(cycle, 0f)));
    }

    private static void BuildMonsterAttackClip(AnimationClip clip, MonsterArchetype archetype)
    {
        float windup = archetype == MonsterArchetype.OrcBrute ? 0.22f : 0.12f;
        float strike = archetype == MonsterArchetype.OrcBrute ? 0.36f : 0.22f;
        float end = archetype == MonsterArchetype.OrcBrute ? 0.65f : 0.45f;

        // 몸통 기합
        SetScaleCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(windup, 0.94f), new Keyframe(strike, 1.12f), new Keyframe(end, 1.00f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(windup, 1.06f), new Keyframe(strike, 0.92f), new Keyframe(end, 1.00f)),
            AnimationCurve.Constant(0f, end, 1.0f));
        SetEulerZCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(windup, 14f), new Keyframe(strike, -20f), new Keyframe(end, 0f)));

        // 무기 크게 휘두르기
        SetEulerCurve(clip, "Visual/WeaponPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(windup, -15f), new Keyframe(strike, 25f), new Keyframe(end, 0f)),
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(windup, -20f), new Keyframe(strike, 35f), new Keyframe(end, 0f)),
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(windup, 85f), new Keyframe(strike, -110f), new Keyframe(end, 0f)));

        // 고블린은 왼손 보조 단검도 함께 휘두름
        float offSwing = archetype == MonsterArchetype.GoblinRaider ? -85f : -25f;
        SetEulerZCurve(clip, "Visual/LeftArmPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(windup, 40f), new Keyframe(strike, offSwing), new Keyframe(end, 0f)));
    }

    private static void BuildMonsterHitClip(AnimationClip clip, MonsterArchetype archetype)
    {
        SetScaleCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.08f, 0.82f), new Keyframe(0.30f, 1.00f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.08f, 1.16f), new Keyframe(0.30f, 1.00f)),
            AnimationCurve.Constant(0f, 0.30f, 1.0f));
        SetEulerZCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, 26f), new Keyframe(0.30f, 0f)));
        SetEulerZCurve(clip, "Visual/WeaponPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, 35f), new Keyframe(0.30f, 0f)));
    }

    private static void BuildMonsterDeathClip(AnimationClip clip, MonsterArchetype archetype)
    {
        // 뒤로 발라당 쓰러짐 (+90도)
        SetScaleCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.65f, 0.96f)),
            new AnimationCurve(new Keyframe(0f, 1.00f), new Keyframe(0.65f, 0.88f)),
            AnimationCurve.Constant(0f, 0.65f, 1.0f));
        SetEulerZCurve(clip, "Visual",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.22f, 35f), new Keyframe(0.65f, 90f)));
        SetEulerZCurve(clip, "Visual/WeaponPivot",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.65f, -45f)));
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
}
#endif
