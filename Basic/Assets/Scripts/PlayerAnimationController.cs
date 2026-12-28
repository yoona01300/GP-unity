using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
#endif

public enum FacingMode
{
    None,
    FlipSpriteX,
    FlipLocalScaleX,
    RotateY
}

[RequireComponent(typeof(Animator))]
public class PlayerAnimationController : MonoBehaviour
{
    // Animator 상태 이름
    public const string StateIdle = "Idle";
    public const string StateWalk = "walk";
    public const string StateAttack = "Attack";
    public const string StateHit = "Hit";
    public const string StateDeath = "Death";
    public const string StateGuard = "Guard";

    // Animator 파라미터 이름
    public const string ParamIsWalking = "IsWalking";
    public const string ParamAttack = "Attack";
    public const string ParamHit = "Hit";
    public const string ParamGuard = "Guard";
    public const string ParamIsHoldingGuardPose = "IsHoldingGuardPose";
    public const string ParamGuardExit = "GuardExit";
    public const string ParamDeath = "Death";
    public const string ParamIsDead = "IsDead";

    private static readonly int IsWalkingHash = Animator.StringToHash(ParamIsWalking);
    private static readonly int AttackHash = Animator.StringToHash(ParamAttack);
    private static readonly int HitHash = Animator.StringToHash(ParamHit);
    private static readonly int GuardHash = Animator.StringToHash(ParamGuard);
    private static readonly int IsHoldingGuardPoseHash = Animator.StringToHash(ParamIsHoldingGuardPose);
    private static readonly int GuardExitHash = Animator.StringToHash(ParamGuardExit);
    private static readonly int DeathHash = Animator.StringToHash(ParamDeath);
    private static readonly int IsDeadHash = Animator.StringToHash(ParamIsDead);

    [Header("애니메이션 클립 지정")]
    public AnimationClip idleClip;
    public AnimationClip walkClip;
    public AnimationClip attackClip;
    public AnimationClip hitClip;
    public AnimationClip deathClip;
    public AnimationClip guardClip;

    [Header("애니메이터 생성 설정")]
    [Tooltip("상태 전환 블렌딩 시간(초). 2D 도트 애니메이션은 0, 3D 애니메이션은 0.05~0.15 권장")]
    [Range(0f, 0.5f)]
    public float animatorTransitionDuration = 0.05f;

    [Header("체력 설정")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("가드 및 데미지 설정")]
    [Tooltip("가드 중 데미지를 받을 때 적용되는 피해 비율 (0 = 완전 방어, 0.2 = 20% 피해)")]
    [Range(0f, 1f)]
    [SerializeField] private float guardDamageMultiplier = 0f;

    [Tooltip("체크하면 가드 키(F)를 누르는 동안 Guard 클립을 계속 유지합니다. 해제하면 가드 키(F)를 누른 채 데미지를 받을 때만 Guard 클립이 실행됩니다.")]
    [SerializeField] private bool playGuardPoseWhileHolding = false;

    [Header("이동 설정")]
    [SerializeField] private bool enableMovement = true;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool lockMovementDuringAction = true;
    [SerializeField] private FacingMode facingMode = FacingMode.FlipSpriteX;

    [Header("데미지 테스트 설정 (선택 사항)")]
    [Tooltip("체크하면 게임 화면에서 H키를 눌러 데미지(가드/히트/사망)를 바로 테스트할 수 있습니다.")]
    [SerializeField] private bool enableTestDamageKey = false;
    [SerializeField] private float testDamageAmount = 25f;

    // 내장된 뉴 인풋 시스템 ActionMap 및 Action
    private InputActionMap _inputMap;
    private InputAction _moveAction;
    private InputAction _attackAction;
    private InputAction _guardAction;
    private InputAction _testDamageAction;

    private Animator _animator;
    private SpriteRenderer _spriteRenderer;

    private bool _isDead;
    private bool _isGuarding;
    private float _actionLockTimer;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float TestDamageAmount => testDamageAmount;
    public bool IsDead => _isDead;
    public bool IsGuarding => _isGuarding;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        currentHealth = maxHealth;

        InitializeInputActions();
    }

    private void Start()
    {
        if (!HasValidAnimator())
        {
            Debug.LogWarning(
                "[PlayerAnimationController] Animator Controller가 연결되어 있지 않습니다. " +
                "Inspector에서 클립을 지정한 뒤 '애니메이터 컨트롤러 생성 및 자동 연결' 버튼을 눌러주세요.",
                this);
        }
    }

    private void OnEnable()
    {
        InitializeInputActions();

        _attackAction.performed += OnAttackPerformed;
        _testDamageAction.performed += OnTestDamagePerformed;
        _inputMap.Enable();
    }

    private void OnDisable()
    {
        if (_attackAction != null)
            _attackAction.performed -= OnAttackPerformed;

        if (_testDamageAction != null)
            _testDamageAction.performed -= OnTestDamagePerformed;

        _inputMap?.Disable();
    }

    private void OnDestroy()
    {
        _inputMap?.Dispose();
        _inputMap = null;
    }

    /// <summary>
    /// 외부 .inputactions 에셋 없이 코드 내부에 뉴 인풋 시스템 액션을 직접 구성합니다.
    /// A/D: 이동, G: 공격(칼 휘두르기), F: 가드, H: 데미지 테스트
    /// </summary>
    private void InitializeInputActions()
    {
        if (_inputMap != null) return;

        _inputMap = new InputActionMap("Player");

        // A / D 이동 (1D Axis Composite)
        _moveAction = _inputMap.AddAction("Move", InputActionType.Value);
        _moveAction.expectedControlType = "Axis";
        _moveAction.AddCompositeBinding("1DAxis")
            .With("negative", "<Keyboard>/a")
            .With("positive", "<Keyboard>/d");

        // G 공격 (칼 휘두르기)
        _attackAction = _inputMap.AddAction("Attack", InputActionType.Button, "<Keyboard>/g");

        // F 가드 (길게 누르기 유지 감지)
        _guardAction = _inputMap.AddAction("Guard", InputActionType.Button, "<Keyboard>/f");

        // H 데미지 테스트 (enableTestDamageKey가 켜져 있을 때만 동작)
        _testDamageAction = _inputMap.AddAction("TestDamage", InputActionType.Button, "<Keyboard>/h");
    }

    private void Update()
    {
        if (_actionLockTimer > 0f)
        {
            _actionLockTimer -= Time.deltaTime;
        }

        // Inspector 등에서 체력이 직접 0 이하로 변경된 경우도 사망 처리
        if (!_isDead && currentHealth <= 0f)
        {
            Die();
            return;
        }

        if (_isDead) return;

        bool wasGuarding = _isGuarding;
        _isGuarding = _guardAction != null && _guardAction.IsPressed();

        bool hasAnimator = HasValidAnimator();

        // 가드 자세 유지 모드 처리
        if (hasAnimator)
        {
            if (playGuardPoseWhileHolding)
            {
                _animator.SetBool(IsHoldingGuardPoseHash, _isGuarding);

                if (!wasGuarding && _isGuarding)
                {
                    _animator.ResetTrigger(GuardExitHash);
                }
                else if (wasGuarding && !_isGuarding && IsInOrEnteringGuardState())
                {
                    _animator.SetTrigger(GuardExitHash);
                }
            }
            else
            {
                _animator.SetBool(IsHoldingGuardPoseHash, false);
            }
        }

        float moveInput = _moveAction != null ? _moveAction.ReadValue<float>() : 0f;
        bool isActionBlocked = lockMovementDuringAction &&
                               (_actionLockTimer > 0f || (playGuardPoseWhileHolding && _isGuarding));

        bool isWalking = !isActionBlocked && Mathf.Abs(moveInput) > 0.01f;

        if (hasAnimator)
        {
            _animator.SetBool(IsWalkingHash, isWalking);
        }

        if (isWalking)
        {
            UpdateFacing(moveInput);

            if (enableMovement)
            {
                transform.Translate(Vector3.right * (moveInput * moveSpeed * Time.deltaTime), Space.World);
            }
        }
    }

    private void OnAttackPerformed(InputAction.CallbackContext context)
    {
        if (_isDead) return;
        if (!HasValidAnimator()) return;
        if (_actionLockTimer > 0f || (playGuardPoseWhileHolding && _isGuarding)) return;

        _actionLockTimer = GetClipDuration(attackClip, 0.42f);

        _animator.SetBool(IsWalkingHash, false);
        _animator.ResetTrigger(HitHash);
        _animator.ResetTrigger(GuardHash);
        _animator.ResetTrigger(GuardExitHash);
        _animator.SetTrigger(AttackHash);
    }

    private void OnTestDamagePerformed(InputAction.CallbackContext context)
    {
        if (!enableTestDamageKey) return;
        TakeDamage(testDamageAmount);
    }

    /// <summary>
    /// 데미지를 받을 때 호출합니다.
    /// 가드 키(F)를 누르고 있으면 Guard, 아니면 Hit 클립을 실행하며 체력이 0 이하가 되면 Death 클립을 실행합니다.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (_isDead || damage <= 0f) return;

        if (_guardAction != null && _guardAction.enabled)
        {
            _isGuarding = _guardAction.IsPressed();
        }

        float appliedDamage = _isGuarding ? damage * guardDamageMultiplier : damage;
        currentHealth = Mathf.Max(0f, currentHealth - appliedDamage);

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        if (!HasValidAnimator()) return;

        _animator.SetBool(IsWalkingHash, false);

        if (_isGuarding)
        {
            _animator.ResetTrigger(AttackHash);
            _animator.ResetTrigger(HitHash);
            _animator.ResetTrigger(GuardExitHash);
            _animator.SetTrigger(GuardHash);

            if (!playGuardPoseWhileHolding)
            {
                _actionLockTimer = GetClipDuration(guardClip, 0.4f);
            }
        }
        else
        {
            _animator.ResetTrigger(AttackHash);
            _animator.ResetTrigger(GuardHash);
            _animator.ResetTrigger(GuardExitHash);
            _animator.SetTrigger(HitHash);

            _actionLockTimer = GetClipDuration(hitClip, 0.35f);
        }
    }

    public void Die()
    {
        if (_isDead) return;

        _isDead = true;
        currentHealth = 0f;
        _actionLockTimer = 0f;

        if (HasValidAnimator())
        {
            _animator.ResetTrigger(AttackHash);
            _animator.ResetTrigger(HitHash);
            _animator.ResetTrigger(GuardHash);
            _animator.ResetTrigger(GuardExitHash);
            _animator.SetBool(IsWalkingHash, false);
            _animator.SetBool(IsHoldingGuardPoseHash, false);
            _animator.SetBool(IsDeadHash, true);
            _animator.SetTrigger(DeathHash);
        }
    }

    public void ResetCharacter()
    {
        _isDead = false;
        _isGuarding = false;
        _actionLockTimer = 0f;
        currentHealth = maxHealth;

        if (HasValidAnimator())
        {
            _animator.ResetTrigger(AttackHash);
            _animator.ResetTrigger(HitHash);
            _animator.ResetTrigger(GuardHash);
            _animator.ResetTrigger(GuardExitHash);
            _animator.ResetTrigger(DeathHash);
            _animator.SetBool(IsDeadHash, false);
            _animator.SetBool(IsWalkingHash, false);
            _animator.SetBool(IsHoldingGuardPoseHash, false);
            _animator.Play(StateIdle, 0, 0f);
        }
    }

    private void UpdateFacing(float moveInput)
    {
        bool faceRight = moveInput > 0f;

        switch (facingMode)
        {
            case FacingMode.FlipSpriteX:
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.flipX = !faceRight;
                }
                break;

            case FacingMode.FlipLocalScaleX:
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * (faceRight ? 1f : -1f);
                transform.localScale = scale;
                break;

            case FacingMode.RotateY:
                transform.rotation = Quaternion.Euler(0f, faceRight ? 90f : -90f, 0f);
                break;

            case FacingMode.None:
            default:
                break;
        }
    }

    private bool HasValidAnimator()
    {
        return _animator != null && _animator.runtimeAnimatorController != null;
    }

    private bool IsInOrEnteringGuardState()
    {
        return _animator.GetCurrentAnimatorStateInfo(0).IsName(StateGuard) ||
               _animator.GetNextAnimatorStateInfo(0).IsName(StateGuard);
    }

    private static float GetClipDuration(AnimationClip clip, float fallbackDuration)
    {
        return (clip != null && clip.length > 0.01f) ? clip.length : fallbackDuration;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(PlayerAnimationController))]
public class PlayerAnimationControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PlayerAnimationController playerController = (PlayerAnimationController)target;
        Animator animator = playerController.GetComponent<Animator>();

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("애니메이터 자동 생성 도구", EditorStyles.boldLabel);

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            EditorGUILayout.HelpBox(
                $"현재 연결된 애니메이터: {animator.runtimeAnimatorController.name}",
                MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox(
                "연결된 Animator Controller가 없습니다. 클립을 지정한 뒤 아래 버튼을 눌러 생성하세요.",
                MessageType.Warning);
        }

        CheckMissingClips(playerController);

        EditorGUI.BeginDisabledGroup(Application.isPlaying);
        if (GUILayout.Button("애니메이터 컨트롤러 생성 및 자동 연결", GUILayout.Height(34)))
        {
            BuildAnimatorController(playerController);
        }
        EditorGUI.EndDisabledGroup();

        if (Application.isPlaying)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Play 모드 테스트", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "조작키: A/D(이동), G(공격 - 칼 휘두르기), F+H(가드), H(피격)",
                MessageType.None);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button($"테스트 데미지 ({playerController.TestDamageAmount})"))
            {
                playerController.TakeDamage(playerController.TestDamageAmount);
            }
            if (GUILayout.Button("캐릭터 초기화 (부활)"))
            {
                playerController.ResetCharacter();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void CheckMissingClips(PlayerAnimationController playerController)
    {
        System.Collections.Generic.List<string> missing = new System.Collections.Generic.List<string>();
        if (playerController.idleClip == null) missing.Add("Idle");
        if (playerController.walkClip == null) missing.Add("walk");
        if (playerController.attackClip == null) missing.Add("Attack");
        if (playerController.hitClip == null) missing.Add("Hit");
        if (playerController.deathClip == null) missing.Add("Death");
        if (playerController.guardClip == null) missing.Add("Guard");

        if (missing.Count > 0)
        {
            EditorGUILayout.HelpBox(
                "아직 지정되지 않은 클립: " + string.Join(", ", missing) +
                "\n(미지정 상태에서도 생성 가능하지만, 재생을 위해 모든 클립을 연결하는 것을 권장합니다.)",
                MessageType.Warning);
        }
    }

    public static AnimatorController BuildAnimatorControllerAsset(
        string savePath,
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip attackClip,
        AnimationClip hitClip,
        AnimationClip deathClip,
        AnimationClip guardClip,
        float transitionDuration)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(savePath) != null)
        {
            AssetDatabase.DeleteAsset(savePath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(savePath);

        controller.AddParameter(PlayerAnimationController.ParamIsWalking, AnimatorControllerParameterType.Bool);
        controller.AddParameter(PlayerAnimationController.ParamAttack, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(PlayerAnimationController.ParamHit, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(PlayerAnimationController.ParamGuard, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(PlayerAnimationController.ParamIsHoldingGuardPose, AnimatorControllerParameterType.Bool);
        controller.AddParameter(PlayerAnimationController.ParamGuardExit, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(PlayerAnimationController.ParamDeath, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(PlayerAnimationController.ParamIsDead, AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        sm.anyStatePosition = new Vector3(260, 20, 0);
        sm.entryPosition = new Vector3(40, 120, 0);

        AnimatorState idleState = sm.AddState(PlayerAnimationController.StateIdle, new Vector3(260, 120, 0));
        idleState.motion = idleClip;

        AnimatorState walkState = sm.AddState(PlayerAnimationController.StateWalk, new Vector3(260, 220, 0));
        walkState.motion = walkClip;

        AnimatorState attackState = sm.AddState(PlayerAnimationController.StateAttack, new Vector3(540, 40, 0));
        attackState.motion = attackClip;

        AnimatorState hitState = sm.AddState(PlayerAnimationController.StateHit, new Vector3(540, 120, 0));
        hitState.motion = hitClip;

        AnimatorState guardState = sm.AddState(PlayerAnimationController.StateGuard, new Vector3(540, 200, 0));
        guardState.motion = guardClip;

        AnimatorState deathState = sm.AddState(PlayerAnimationController.StateDeath, new Vector3(540, 290, 0));
        deathState.motion = deathClip;

        sm.defaultState = idleState;

        float td = transitionDuration;

        var idleToWalk = idleState.AddTransition(walkState);
        ConfigureTransition(idleToWalk, hasExitTime: false, exitTime: 0f, duration: td);
        idleToWalk.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamIsWalking);

        var walkToIdle = walkState.AddTransition(idleState);
        ConfigureTransition(walkToIdle, hasExitTime: false, exitTime: 0f, duration: td);
        walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsWalking);

        var idleToGuard = idleState.AddTransition(guardState);
        ConfigureTransition(idleToGuard, hasExitTime: false, exitTime: 0f, duration: td);
        idleToGuard.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamIsHoldingGuardPose);

        var walkToGuard = walkState.AddTransition(guardState);
        ConfigureTransition(walkToGuard, hasExitTime: false, exitTime: 0f, duration: td);
        walkToGuard.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamIsHoldingGuardPose);

        var anyToAttack = sm.AddAnyStateTransition(attackState);
        ConfigureTransition(anyToAttack, hasExitTime: false, exitTime: 0f, duration: td);
        anyToAttack.canTransitionToSelf = false;
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamAttack);
        anyToAttack.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsDead);

        var anyToHit = sm.AddAnyStateTransition(hitState);
        ConfigureTransition(anyToHit, hasExitTime: false, exitTime: 0f, duration: td);
        anyToHit.canTransitionToSelf = true;
        anyToHit.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamHit);
        anyToHit.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsDead);

        var anyToGuard = sm.AddAnyStateTransition(guardState);
        ConfigureTransition(anyToGuard, hasExitTime: false, exitTime: 0f, duration: td);
        anyToGuard.canTransitionToSelf = true;
        anyToGuard.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamGuard);
        anyToGuard.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsDead);

        var anyToDeath = sm.AddAnyStateTransition(deathState);
        ConfigureTransition(anyToDeath, hasExitTime: false, exitTime: 0f, duration: td);
        anyToDeath.canTransitionToSelf = false;
        anyToDeath.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamDeath);

        AddExitReturnTransitions(attackState, idleState, walkState, td);
        AddExitReturnTransitions(hitState, idleState, walkState, td);

        var guardToWalk = guardState.AddTransition(walkState);
        ConfigureTransition(guardToWalk, hasExitTime: true, exitTime: 1f, duration: td);
        guardToWalk.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsHoldingGuardPose);
        guardToWalk.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamIsWalking);

        var guardToIdle = guardState.AddTransition(idleState);
        ConfigureTransition(guardToIdle, hasExitTime: true, exitTime: 1f, duration: td);
        guardToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsHoldingGuardPose);
        guardToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsWalking);

        var guardExitToWalk = guardState.AddTransition(walkState);
        ConfigureTransition(guardExitToWalk, hasExitTime: false, exitTime: 0f, duration: td);
        guardExitToWalk.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamGuardExit);
        guardExitToWalk.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamIsWalking);

        var guardExitToIdle = guardState.AddTransition(idleState);
        ConfigureTransition(guardExitToIdle, hasExitTime: false, exitTime: 0f, duration: td);
        guardExitToIdle.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamGuardExit);
        guardExitToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsWalking);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return controller;
    }

    private static void BuildAnimatorController(PlayerAnimationController playerController)
    {
        string savePath = EditorUtility.SaveFilePanelInProject(
            "Player Animator Controller 저장",
            "PlayerAnimator",
            "controller",
            "생성할 Animator Controller의 저장 위치와 파일 이름을 선택하세요.");

        if (string.IsNullOrEmpty(savePath)) return;

        AnimatorController controller = BuildAnimatorControllerAsset(
            savePath,
            playerController.idleClip,
            playerController.walkClip,
            playerController.attackClip,
            playerController.hitClip,
            playerController.deathClip,
            playerController.guardClip,
            playerController.animatorTransitionDuration);

        Animator animator = playerController.GetComponent<Animator>();
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(playerController.gameObject);
        }

        Undo.RecordObject(animator, "Assign Generated Player Animator Controller");
        animator.runtimeAnimatorController = controller;
        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(playerController);

        LogLoopRecommendations(playerController);

        Selection.activeObject = controller;
        EditorGUIUtility.PingObject(controller);
        Debug.Log($"[PlayerAnimationController] Animator Controller 생성 및 연결 완료: {savePath}", controller);
    }

    private static void ConfigureTransition(
        AnimatorStateTransition transition,
        bool hasExitTime,
        float exitTime,
        float duration)
    {
        transition.hasExitTime = hasExitTime;
        transition.exitTime = exitTime;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        transition.offset = 0f;
    }

    private static void AddExitReturnTransitions(
        AnimatorState fromState,
        AnimatorState idleState,
        AnimatorState walkState,
        float duration)
    {
        var toWalk = fromState.AddTransition(walkState);
        ConfigureTransition(toWalk, hasExitTime: true, exitTime: 1f, duration: duration);
        toWalk.AddCondition(AnimatorConditionMode.If, 0, PlayerAnimationController.ParamIsWalking);

        var toIdle = fromState.AddTransition(idleState);
        ConfigureTransition(toIdle, hasExitTime: true, exitTime: 1f, duration: duration);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, PlayerAnimationController.ParamIsWalking);
    }

    private static void LogLoopRecommendations(PlayerAnimationController playerController)
    {
        if (playerController.idleClip != null && !playerController.idleClip.isLooping)
        {
            Debug.LogWarning("[PlayerAnimationController] 'Idle' 클립의 Loop Time이 꺼져 있습니다. 계속 반복 재생하려면 클립 설정에서 Loop Time을 켜주세요.");
        }
        if (playerController.walkClip != null && !playerController.walkClip.isLooping)
        {
            Debug.LogWarning("[PlayerAnimationController] 'walk' 클립의 Loop Time이 꺼져 있습니다. 계속 반복 재생하려면 클립 설정에서 Loop Time을 켜주세요.");
        }
        if (playerController.deathClip != null && playerController.deathClip.isLooping)
        {
            Debug.LogWarning("[PlayerAnimationController] 'Death' 클립의 Loop Time이 켜져 있습니다. 사망 후 마지막 포즈를 유지하려면 Loop Time을 끄는 것을 권장합니다.");
        }
    }
}
#endif
