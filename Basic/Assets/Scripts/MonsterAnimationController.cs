using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
#endif

public enum MonsterArchetype
{
    GoblinRaider,   // 날렵한 고블린 도적 (쌍단검/곤봉)
    OrcBrute,       // 거대한 오크 전사 (대형 철퇴)
    DarkKnight      // 암흑 기사 (대검 & 뿔 투구)
}

[RequireComponent(typeof(Animator))]
public class MonsterAnimationController : MonoBehaviour
{
    // Animator 상태 이름
    public const string StateIdle = "Idle";
    public const string StateWalk = "Walk";
    public const string StateAttack = "Attack";
    public const string StateHit = "Hit";
    public const string StateDeath = "Death";

    // Animator 파라미터 이름
    public const string ParamIsWalking = "IsWalking";
    public const string ParamAttack = "Attack";
    public const string ParamHit = "Hit";
    public const string ParamDeath = "Death";
    public const string ParamIsDead = "IsDead";

    private static readonly int IsWalkingHash = Animator.StringToHash(ParamIsWalking);
    private static readonly int AttackHash = Animator.StringToHash(ParamAttack);
    private static readonly int HitHash = Animator.StringToHash(ParamHit);
    private static readonly int DeathHash = Animator.StringToHash(ParamDeath);
    private static readonly int IsDeadHash = Animator.StringToHash(ParamIsDead);

    [Header("몬스터 타입")]
    public MonsterArchetype archetype = MonsterArchetype.GoblinRaider;

    [Header("애니메이션 클립 지정 (5종)")]
    public AnimationClip idleClip;
    public AnimationClip walkClip;
    public AnimationClip attackClip;
    public AnimationClip hitClip;
    public AnimationClip deathClip;

    [Header("애니메이터 설정")]
    [Range(0f, 0.5f)]
    public float animatorTransitionDuration = 0.05f;

    [Header("체력 설정")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("간단 AI 추적 / 공격 설정")]
    [SerializeField] private bool enableSimpleAI = true;
    [SerializeField] private Transform targetPlayer;
    [SerializeField] private float detectRange = 8.0f;
    [SerializeField] private float attackRange = 1.6f;
    [SerializeField] private float moveSpeed = 2.6f;
    [SerializeField] private float attackCooldown = 1.6f;

    private Animator _animator;
    private bool _isDead;
    private float _actionLockTimer;
    private float _attackCooldownTimer;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead => _isDead;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        currentHealth = maxHealth;
    }

    private void Start()
    {
        if (targetPlayer == null)
        {
            PlayerAnimationController player = FindFirstObjectByType<PlayerAnimationController>();
            if (player != null)
            {
                targetPlayer = player.transform;
            }
        }
    }

    private void Update()
    {
        if (_actionLockTimer > 0f)
        {
            _actionLockTimer -= Time.deltaTime;
        }
        if (_attackCooldownTimer > 0f)
        {
            _attackCooldownTimer -= Time.deltaTime;
        }

        if (!_isDead && currentHealth <= 0f)
        {
            Die();
            return;
        }

        if (_isDead || !HasValidAnimator()) return;

        if (!enableSimpleAI || targetPlayer == null)
        {
            _animator.SetBool(IsWalkingHash, false);
            return;
        }

        if (_actionLockTimer > 0f)
        {
            _animator.SetBool(IsWalkingHash, false);
            return;
        }

        float dx = targetPlayer.position.x - transform.position.x;
        float distance = Mathf.Abs(dx);

        if (distance <= detectRange)
        {
            // 플레이어 방향 바라보기 (+X 기준 좌우 반전)
            if (Mathf.Abs(dx) > 0.05f)
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * (dx > 0f ? 1f : -1f);
                transform.localScale = scale;
            }

            if (distance > attackRange)
            {
                // 걷기 추적
                _animator.SetBool(IsWalkingHash, true);
                float dir = dx > 0f ? 1f : -1f;
                transform.Translate(Vector3.right * (dir * moveSpeed * Time.deltaTime), Space.World);
            }
            else
            {
                // 사거리 내 공격
                _animator.SetBool(IsWalkingHash, false);
                if (_attackCooldownTimer <= 0f)
                {
                    TriggerAttack();
                }
            }
        }
        else
        {
            _animator.SetBool(IsWalkingHash, false);
        }
    }

    public void TriggerAttack()
    {
        if (_isDead || !HasValidAnimator()) return;

        _attackCooldownTimer = attackCooldown;
        _actionLockTimer = GetClipDuration(attackClip, 0.5f);

        _animator.SetBool(IsWalkingHash, false);
        _animator.ResetTrigger(HitHash);
        _animator.SetTrigger(AttackHash);
    }

    public void TakeDamage(float damage)
    {
        if (_isDead || damage <= 0f) return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        if (!HasValidAnimator()) return;

        _actionLockTimer = GetClipDuration(hitClip, 0.32f);
        _animator.SetBool(IsWalkingHash, false);
        _animator.ResetTrigger(AttackHash);
        _animator.SetTrigger(HitHash);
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
            _animator.SetBool(IsWalkingHash, false);
            _animator.SetBool(IsDeadHash, true);
            _animator.SetTrigger(DeathHash);
        }
    }

    public void ResetMonster()
    {
        _isDead = false;
        _actionLockTimer = 0f;
        _attackCooldownTimer = 0f;
        currentHealth = maxHealth;

        if (HasValidAnimator())
        {
            _animator.ResetTrigger(AttackHash);
            _animator.ResetTrigger(HitHash);
            _animator.ResetTrigger(DeathHash);
            _animator.SetBool(IsDeadHash, false);
            _animator.SetBool(IsWalkingHash, false);
            _animator.Play(StateIdle, 0, 0f);
        }
    }

    private bool HasValidAnimator()
    {
        return _animator != null && _animator.runtimeAnimatorController != null;
    }

    private static float GetClipDuration(AnimationClip clip, float fallbackDuration)
    {
        return (clip != null && clip.length > 0.01f) ? clip.length : fallbackDuration;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(MonsterAnimationController))]
public class MonsterAnimationControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        MonsterAnimationController monster = (MonsterAnimationController)target;

        if (Application.isPlaying)
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Play 모드 몬스터 모션 테스트", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("공격 (Attack)"))
            {
                monster.TriggerAttack();
            }
            if (GUILayout.Button("피격 (Hit 30)"))
            {
                monster.TakeDamage(30f);
            }
            if (GUILayout.Button("사망 (Death)"))
            {
                monster.Die();
            }
            if (GUILayout.Button("부활 (Reset)"))
            {
                monster.ResetMonster();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    public static AnimatorController BuildMonsterAnimatorControllerAsset(
        string savePath,
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip attackClip,
        AnimationClip hitClip,
        AnimationClip deathClip,
        float transitionDuration)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(savePath) != null)
        {
            AssetDatabase.DeleteAsset(savePath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(savePath);

        controller.AddParameter(MonsterAnimationController.ParamIsWalking, AnimatorControllerParameterType.Bool);
        controller.AddParameter(MonsterAnimationController.ParamAttack, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(MonsterAnimationController.ParamHit, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(MonsterAnimationController.ParamDeath, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(MonsterAnimationController.ParamIsDead, AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        sm.anyStatePosition = new Vector3(260, 20, 0);
        sm.entryPosition = new Vector3(40, 120, 0);

        AnimatorState idleState = sm.AddState(MonsterAnimationController.StateIdle, new Vector3(260, 120, 0));
        idleState.motion = idleClip;

        AnimatorState walkState = sm.AddState(MonsterAnimationController.StateWalk, new Vector3(260, 220, 0));
        walkState.motion = walkClip;

        AnimatorState attackState = sm.AddState(MonsterAnimationController.StateAttack, new Vector3(540, 60, 0));
        attackState.motion = attackClip;

        AnimatorState hitState = sm.AddState(MonsterAnimationController.StateHit, new Vector3(540, 150, 0));
        hitState.motion = hitClip;

        AnimatorState deathState = sm.AddState(MonsterAnimationController.StateDeath, new Vector3(540, 240, 0));
        deathState.motion = deathClip;

        sm.defaultState = idleState;

        float td = transitionDuration;

        // Idle <-> Walk
        var idleToWalk = idleState.AddTransition(walkState);
        ConfigureTransition(idleToWalk, hasExitTime: false, exitTime: 0f, duration: td);
        idleToWalk.AddCondition(AnimatorConditionMode.If, 0, MonsterAnimationController.ParamIsWalking);

        var walkToIdle = walkState.AddTransition(idleState);
        ConfigureTransition(walkToIdle, hasExitTime: false, exitTime: 0f, duration: td);
        walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, MonsterAnimationController.ParamIsWalking);

        // AnyState -> Attack / Hit / Death
        var anyToAttack = sm.AddAnyStateTransition(attackState);
        ConfigureTransition(anyToAttack, hasExitTime: false, exitTime: 0f, duration: td);
        anyToAttack.canTransitionToSelf = false;
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0, MonsterAnimationController.ParamAttack);
        anyToAttack.AddCondition(AnimatorConditionMode.IfNot, 0, MonsterAnimationController.ParamIsDead);

        var anyToHit = sm.AddAnyStateTransition(hitState);
        ConfigureTransition(anyToHit, hasExitTime: false, exitTime: 0f, duration: td);
        anyToHit.canTransitionToSelf = true;
        anyToHit.AddCondition(AnimatorConditionMode.If, 0, MonsterAnimationController.ParamHit);
        anyToHit.AddCondition(AnimatorConditionMode.IfNot, 0, MonsterAnimationController.ParamIsDead);

        var anyToDeath = sm.AddAnyStateTransition(deathState);
        ConfigureTransition(anyToDeath, hasExitTime: false, exitTime: 0f, duration: td);
        anyToDeath.canTransitionToSelf = false;
        anyToDeath.AddCondition(AnimatorConditionMode.If, 0, MonsterAnimationController.ParamDeath);

        // Attack -> Idle / Walk
        AddExitReturnTransitions(attackState, idleState, walkState, td);

        // Hit -> Idle / Walk
        AddExitReturnTransitions(hitState, idleState, walkState, td);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return controller;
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
        toWalk.AddCondition(AnimatorConditionMode.If, 0, MonsterAnimationController.ParamIsWalking);

        var toIdle = fromState.AddTransition(idleState);
        ConfigureTransition(toIdle, hasExitTime: true, exitTime: 1f, duration: duration);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, MonsterAnimationController.ParamIsWalking);
    }
}
#endif
