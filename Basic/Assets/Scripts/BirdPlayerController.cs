using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// [Unity New Input System - Start() 시점 InputAction 초기화 버전]
/// - 컴포넌트 시작(Start) 시점에 InputAction을 명확히 초기화하고 바인딩 후 활성화합니다.
/// - 기본 바인딩:
///   * Move (2D Vector): W/A/S/D, 상하좌우 화살표 키, 게임패드 왼쪽 스틱
///   * Flap (Button): Space 키, 게임패드 남쪽 버튼(A/Cross)
///   * Boost (Button): Left/Right Shift 키, 게임패드 오른쪽 트리거(RT)
/// </summary>
public class BirdPlayerController : MonoBehaviour
{
    public enum ControlScheme
    {
        FreeFlight_WASD_Space, // A/D 좌우 + W/S 상하 + Space 펄럭임 상승
        Horizontal_AD_Only     // A/D 좌우 이동 전용
    }

    [Header("Input Scheme")]
    public ControlScheme controlScheme = ControlScheme.FreeFlight_WASD_Space;

    [Header("Movement Settings")]
    public float horizontalSpeed = 6.5f;
    public float verticalSpeed = 4.5f;
    public float boostMultiplier = 1.6f;
    public float minAltitudeY = -2.4f; // 잔디 바닥 위 최소 고도
    public float maxAltitudeY = 5.2f;  // 하늘 상단 최대 고도

    [Header("Flap Impulse (Space)")]
    public float flapImpulse = 5.5f;
    public float glideGravity = 6.0f;

    [Header("Procedural Animation")]
    public Transform wingPivot;
    public float flapAnimSpeed = 16f;
    public float flapAngle = 45f;

    private InputAction moveAction;
    private InputAction flapAction;
    private InputAction boostAction;

    private float verticalVelocity;
    private float animTimer;
    private float flapBurstTimer;

    private void Start()
    {
        InitializeInputActions();
    }

    /// <summary>
    /// 시작(Start) 시점에 InputAction 인스턴스를 생성, 바인딩, 이벤트 연결 및 활성화합니다.
    /// </summary>
    private void InitializeInputActions()
    {
        // 기존에 생성된 액션이 있다면 정리 후 재초기화
        DisposeInputActions();

        // 1. Move Action (WASD + 방향키 + 게임패드 스틱)
        moveAction = new InputAction(name: "Move", type: InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");

        // 2. Flap Action (Space + 게임패드 남쪽 버튼)
        flapAction = new InputAction(name: "Flap", type: InputActionType.Button);
        flapAction.AddBinding("<Keyboard>/space");
        flapAction.AddBinding("<Gamepad>/buttonSouth");
        flapAction.performed += OnFlapPerformed;

        // 3. Boost Action (Shift + 게임패드 오른쪽 트리거)
        boostAction = new InputAction(name: "Boost", type: InputActionType.Button);
        boostAction.AddBinding("<Keyboard>/leftShift");
        boostAction.AddBinding("<Keyboard>/rightShift");
        boostAction.AddBinding("<Gamepad>/rightTrigger");

        // 모든 InputAction 활성화
        moveAction.Enable();
        flapAction.Enable();
        boostAction.Enable();
    }

    private void OnEnable()
    {
        if (moveAction != null) moveAction.Enable();
        if (flapAction != null) flapAction.Enable();
        if (boostAction != null) boostAction.Enable();
    }

    private void OnDisable()
    {
        if (moveAction != null) moveAction.Disable();
        if (flapAction != null) flapAction.Disable();
        if (boostAction != null) boostAction.Disable();
    }

    private void OnDestroy()
    {
        DisposeInputActions();
    }

    private void DisposeInputActions()
    {
        if (moveAction != null)
        {
            moveAction.Disable();
            moveAction.Dispose();
            moveAction = null;
        }

        if (flapAction != null)
        {
            flapAction.performed -= OnFlapPerformed;
            flapAction.Disable();
            flapAction.Dispose();
            flapAction = null;
        }

        if (boostAction != null)
        {
            boostAction.Disable();
            boostAction.Dispose();
            boostAction = null;
        }
    }

    private void OnFlapPerformed(InputAction.CallbackContext context)
    {
        if (controlScheme != ControlScheme.FreeFlight_WASD_Space) return;

        verticalVelocity = flapImpulse;
        flapBurstTimer = 0.35f;
    }

    private void Update()
    {
        if (moveAction == null) return;

        Vector2 moveInput = moveAction.ReadValue<Vector2>();
        float moveX = moveInput.x;
        float moveY = (controlScheme == ControlScheme.FreeFlight_WASD_Space) ? moveInput.y : 0f;

        bool isBoosting = boostAction != null && boostAction.IsPressed();
        float currentSpeedMult = isBoosting ? boostMultiplier : 1.0f;

        Vector3 pos = transform.position;
        pos.x += moveX * horizontalSpeed * currentSpeedMult * Time.deltaTime;

        if (controlScheme == ControlScheme.FreeFlight_WASD_Space)
        {
            if (Mathf.Abs(moveY) > 0.01f)
            {
                verticalVelocity = Mathf.Lerp(verticalVelocity, moveY * verticalSpeed * currentSpeedMult, Time.deltaTime * 10f);
            }
            else if (verticalVelocity > 0f)
            {
                verticalVelocity = Mathf.MoveTowards(verticalVelocity, 0f, glideGravity * Time.deltaTime);
            }
            pos.y += verticalVelocity * Time.deltaTime;
        }

        pos.y = Mathf.Clamp(pos.y, minAltitudeY, maxAltitudeY);
        transform.position = pos;

        // 좌우 방향 반전
        if (moveX > 0.01f) transform.localScale = new Vector3(1f, 1f, 1f);
        else if (moveX < -0.01f) transform.localScale = new Vector3(-1f, 1f, 1f);

        // 날갯짓 애니메이션
        bool isActiveFlying = Mathf.Abs(moveX) > 0.01f || Mathf.Abs(moveY) > 0.01f || flapBurstTimer > 0f;
        if (flapBurstTimer > 0f) flapBurstTimer -= Time.deltaTime;

        float targetAnimSpeed = isActiveFlying ? flapAnimSpeed * (isBoosting ? 1.4f : 1f) : 3.0f;
        float targetFlapAngle = isActiveFlying ? flapAngle : 10f;

        animTimer += Time.deltaTime * targetAnimSpeed;
        if (wingPivot != null)
        {
            float wingZ = Mathf.Sin(animTimer) * targetFlapAngle;
            wingPivot.localRotation = Quaternion.Euler(0f, 0f, wingZ);
        }

        // 기체 기울기(Pitch)
        float facingSign = transform.localScale.x;
        float tiltAngle = (-moveX * 8f) + (verticalVelocity * 3.5f * facingSign);
        tiltAngle = Mathf.Clamp(tiltAngle, -28f, 28f);
        transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, tiltAngle), Time.deltaTime * 10f);
    }
}
