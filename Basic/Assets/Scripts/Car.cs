using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 유니티 2D 자동차 메인 컨트롤러.
/// - New Input System 액션(Move, Jump)을 실행 시 코드로 자동 생성·등록합니다.
/// - Ground, objedt 두 태그와 물리 충돌 중일 때 점프할 수 있습니다.
/// - 연료통/드럼통(CollectibleItem)과 트리거 충돌 시 아이템을 획득합니다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Car : MonoBehaviour
{
    [Header("이동 설정")]
    [Tooltip("최대 이동 속도")]
    [SerializeField] private float maxSpeed = 8f;

    [Tooltip("가속도")]
    [SerializeField] private float acceleration = 14f;

    [Tooltip("감속도 (입력을 떼거나 반대 방향으로 전환할 때)")]
    [SerializeField] private float deceleration = 18f;

    [Tooltip("체크하면 Rigidbody2D 속도로 좌우 이동합니다. 점프 물리 연동을 위해 기본 활성화되어 있습니다.")]
    [SerializeField] private bool useRigidbody2D = true;

    [Header("점프 설정")]
    [Tooltip("점프 시 위로 주는 초기 속도")]
    [SerializeField] private float jumpForce = 7.5f;

    [Tooltip("바닥 판정 태그 1")]
    [SerializeField] private string groundTag = "Ground";

    [Tooltip("바닥 판정 태그 2 (요청하신 철자 objedt 기본 적용)")]
    [SerializeField] private string objectTag = "objedt";

    [Tooltip("바닥으로 인정할 최소 충돌 법선 Y값 (옆면 벽 충돌 시 점프 방지)")]
    [Range(0f, 1f)]
    [SerializeField] private float minGroundNormalY = 0.3f;

    [Header("연료통 / 드럼통 아이템 설정")]
    [Tooltip("최대 연료량")]
    [SerializeField] private float maxFuel = 100f;

    [Tooltip("현재 연료량")]
    [SerializeField] private float currentFuel = 100f;

    [Tooltip("체크하면 이동 중 연료가 소모되고, 0이 되면 가속하지 않습니다.")]
    [SerializeField] private bool consumeFuelWhileMoving = false;

    [Tooltip("이동 중 초당 연료 소모량")]
    [SerializeField] private float fuelConsumePerSecond = 8f;

    [Tooltip("체크하면 objedt 태그가 붙은 트리거 아이템만 먹을 수 있습니다.")]
    [SerializeField] private bool requireObjectTagForPickup = false;

    [SerializeField] private int fuelCount;
    [SerializeField] private int drumCount;

    [Header("자동차 부품 (비워두면 자식 오브젝트에서 자동 검색)")]
    [SerializeField] private Top topPart;
    [SerializeField] private Bottom bottomPart;
    [SerializeField] private Window windowPart;
    [SerializeField] private BackWheel backWheelPart;
    [SerializeField] private FrontWheel frontWheelPart;

    private InputActionMap carActionMap;
    private InputAction moveAction;
    private InputAction jumpAction;
    private Rigidbody2D rb;
    private readonly HashSet<Collider2D> groundedColliders = new HashSet<Collider2D>();

    private float moveInput;
    private bool jumpRequested;
    private float currentSpeed;
    private float previousSpeed;
    private float currentAcceleration;

    public float MoveInput => moveInput;
    public float CurrentSpeed => GetEffectiveSpeed();
    public float NormalizedSpeed => Mathf.Clamp01(Mathf.Abs(GetEffectiveSpeed()) / Mathf.Max(0.01f, maxSpeed));
    public float AccelerationRatio => Mathf.Clamp(currentAcceleration / Mathf.Max(0.01f, acceleration), -1f, 1f);
    public bool IsMoving => Mathf.Abs(GetEffectiveSpeed()) > 0.05f;
    public float CurrentFuel => currentFuel;
    public float MaxFuel => maxFuel;
    public int FuelCount => fuelCount;
    public int DrumCount => drumCount;

    public bool IsGrounded
    {
        get
        {
            groundedColliders.RemoveWhere(c => c == null);
            return groundedColliders.Count > 0;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        currentFuel = Mathf.Clamp(currentFuel, 0f, Mathf.Max(0.01f, maxFuel));
        RegisterInputActions();
        CacheParts();
    }

    private void OnEnable()
    {
        if (carActionMap == null)
        {
            RegisterInputActions();
        }

        carActionMap.Enable();
        if (moveAction != null)
        {
            moveInput = Mathf.Clamp(moveAction.ReadValue<float>(), -1f, 1f);
        }
    }

    private void OnDisable()
    {
        if (carActionMap != null)
        {
            carActionMap.Disable();
        }

        moveInput = 0f;
        jumpRequested = false;
        currentSpeed = 0f;
        previousSpeed = 0f;
        currentAcceleration = 0f;
    }

    private void OnDestroy()
    {
        UnregisterInputActions();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        if (consumeFuelWhileMoving && Mathf.Abs(GetEffectiveSpeed()) > 0.05f)
        {
            currentFuel = Mathf.Max(0f, currentFuel - fuelConsumePerSecond * dt);
        }

        UpdateTargetSpeed(dt);

        if (!useRigidbody2D || rb == null)
        {
            transform.Translate(Vector3.right * (currentSpeed * dt), Space.World);
        }

        float effectiveSpeed = GetEffectiveSpeed();
        float rawAcceleration = (effectiveSpeed - previousSpeed) / dt;
        previousSpeed = effectiveSpeed;
        currentAcceleration = Mathf.Lerp(currentAcceleration, rawAcceleration, 1f - Mathf.Exp(-10f * dt));

        UpdateParts(effectiveSpeed, NormalizedSpeed, AccelerationRatio);
    }

    private void FixedUpdate()
    {
        if (rb == null)
        {
            return;
        }

        if (useRigidbody2D)
        {
            SetVelocityX(currentSpeed);
        }

        if (jumpRequested)
        {
            jumpRequested = false;
            if (IsGrounded)
            {
                ExecuteJump();
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        UpdateGroundContact(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        UpdateGroundContact(collision);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        groundedColliders.Remove(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null)
        {
            return;
        }

        if (requireObjectTagForPickup && !string.IsNullOrEmpty(objectTag) && !other.CompareTag(objectTag))
        {
            return;
        }

        CollectibleItem item = other.GetComponent<CollectibleItem>();
        if (item == null)
        {
            item = other.GetComponentInParent<CollectibleItem>();
        }

        if (item != null)
        {
            item.Collect(this);
        }
    }

    /// <summary>
    /// New Input System 액션(Move, Jump)을 코드로 생성하고 바인딩을 자동 등록합니다.
    /// </summary>
    private void RegisterInputActions()
    {
        if (carActionMap != null)
        {
            return;
        }

        carActionMap = new InputActionMap("Car");

        // 좌우 이동 액션
        moveAction = carActionMap.AddAction("Move", InputActionType.Value);
        moveAction.expectedControlType = "Axis";

        moveAction.AddCompositeBinding("1DAxis")
            .With("negative", "<Keyboard>/a")
            .With("positive", "<Keyboard>/d");

        moveAction.AddCompositeBinding("1DAxis")
            .With("negative", "<Keyboard>/leftArrow")
            .With("positive", "<Keyboard>/rightArrow");

        moveAction.AddBinding("<Gamepad>/leftStick/x");
        moveAction.AddBinding("<Gamepad>/dpad/x");

        moveAction.performed += OnMovePerformed;
        moveAction.canceled += OnMoveCanceled;

        // 점프 액션 (Space / W / 위 방향키 / 게임패드 남쪽 버튼)
        jumpAction = carActionMap.AddAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Keyboard>/w");
        jumpAction.AddBinding("<Keyboard>/upArrow");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");

        jumpAction.performed += OnJumpPerformed;
    }

    private void UnregisterInputActions()
    {
        if (moveAction != null)
        {
            moveAction.performed -= OnMovePerformed;
            moveAction.canceled -= OnMoveCanceled;
            moveAction = null;
        }

        if (jumpAction != null)
        {
            jumpAction.performed -= OnJumpPerformed;
            jumpAction = null;
        }

        if (carActionMap != null)
        {
            carActionMap.Dispose();
            carActionMap = null;
        }
    }

    private void OnMovePerformed(InputAction.CallbackContext context)
    {
        moveInput = Mathf.Clamp(context.ReadValue<float>(), -1f, 1f);
    }

    private void OnMoveCanceled(InputAction.CallbackContext context)
    {
        moveInput = 0f;
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        jumpRequested = true;
    }

    private void CacheParts()
    {
        if (topPart == null) topPart = GetComponentInChildren<Top>(true);
        if (bottomPart == null) bottomPart = GetComponentInChildren<Bottom>(true);
        if (windowPart == null) windowPart = GetComponentInChildren<Window>(true);
        if (backWheelPart == null) backWheelPart = GetComponentInChildren<BackWheel>(true);
        if (frontWheelPart == null) frontWheelPart = GetComponentInChildren<FrontWheel>(true);
    }

    private void UpdateTargetSpeed(float dt)
    {
        float effectiveInput = (consumeFuelWhileMoving && currentFuel <= 0f) ? 0f : moveInput;
        float targetSpeed = effectiveInput * Mathf.Max(0.01f, maxSpeed);
        bool sameDirection = Mathf.Abs(currentSpeed) < 0.01f ||
                             Mathf.Sign(targetSpeed) == Mathf.Sign(currentSpeed);
        bool isAccelerating = Mathf.Abs(effectiveInput) > 0.01f &&
                              sameDirection &&
                              Mathf.Abs(targetSpeed) >= Mathf.Abs(currentSpeed);
        float rate = isAccelerating ? acceleration : deceleration;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, Mathf.Max(0.01f, rate) * dt);
    }

    private void UpdateGroundContact(Collision2D collision)
    {
        Collider2D col = collision.collider;
        if (col == null || !IsJumpableTag(col))
        {
            return;
        }

        bool hasGroundNormal = false;
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y >= minGroundNormalY)
            {
                hasGroundNormal = true;
                break;
            }
        }

        if (hasGroundNormal)
        {
            groundedColliders.Add(col);
        }
        else
        {
            groundedColliders.Remove(col);
        }
    }

    private bool IsJumpableTag(Collider2D col)
    {
        bool matchesGround = !string.IsNullOrEmpty(groundTag) && col.CompareTag(groundTag);
        bool matchesObject = !string.IsNullOrEmpty(objectTag) && col.CompareTag(objectTag);
        return matchesGround || matchesObject;
    }

    private void ExecuteJump()
    {
        if (rb == null)
        {
            return;
        }

        SetVelocityY(jumpForce);
    }

    private void SetVelocityX(float x)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
#else
        rb.velocity = new Vector2(x, rb.velocity.y);
#endif
    }

    private void SetVelocityY(float y)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, y);
#else
        rb.velocity = new Vector2(rb.velocity.x, y);
#endif
    }

    private float GetEffectiveSpeed()
    {
        if (useRigidbody2D && rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity.x;
#else
            return rb.velocity.x;
#endif
        }

        return currentSpeed;
    }

    private void UpdateParts(float linearSpeed, float speedRatio, float accelerationRatio)
    {
        if (topPart != null) topPart.Bounce(speedRatio, accelerationRatio);
        if (bottomPart != null) bottomPart.Shake(speedRatio);
        if (windowPart != null) windowPart.Rattle(speedRatio);
        if (backWheelPart != null) backWheelPart.SpinAndBounce(linearSpeed, speedRatio, accelerationRatio);
        if (frontWheelPart != null) frontWheelPart.SpinAndBounce(linearSpeed, speedRatio, accelerationRatio);
    }

    public void CollectFuel(float fuelAmount)
    {
        fuelCount++;
        currentFuel = Mathf.Clamp(currentFuel + Mathf.Max(0f, fuelAmount), 0f, Mathf.Max(0.01f, maxFuel));
        Debug.Log($"[Car] 연료통 획득! (연료: {currentFuel:F1}/{maxFuel:F1}, 누적 연료통: {fuelCount})");
    }

    public void CollectDrum(float bonusFuel = 0f)
    {
        drumCount++;
        if (bonusFuel > 0f)
        {
            currentFuel = Mathf.Clamp(currentFuel + bonusFuel, 0f, Mathf.Max(0.01f, maxFuel));
        }

        Debug.Log($"[Car] 드럼통 획득! (연료: {currentFuel:F1}/{maxFuel:F1}, 누적 드럼통: {drumCount})");
    }
}
