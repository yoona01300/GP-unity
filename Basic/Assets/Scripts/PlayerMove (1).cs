using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    [Header("2D 탑다운 이동 설정")]
    [Tooltip("플레이어 이동 속도")]
    public float moveSpeed = 5f;

    [Tooltip("체크하면 이동 방향을 향해 2D 회전(Z축)합니다 (캐릭터 스프라이트 고정 시 체크 해제)")]
    public bool rotateTowardsDirection = false;

    [Tooltip("회전 속도")]
    public float rotateSpeed = 10f;

    [Header("Input System 설정")]
    [Tooltip("방향키 입력 액션 (비워두면 방향키가 자동으로 등록됩니다)")]
    public InputAction moveAction;

    private Rigidbody2D rb2D;
    private Vector2 moveInput;

    void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();

        // 인스펙터에서 바인딩을 따로 설정하지 않았을 경우 방향키(화살표) 자동 등록
        if (moveAction == null || moveAction.bindings.Count == 0)
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
        }
    }

    void OnEnable()
    {
        moveAction?.Enable();
    }

    void OnDisable()
    {
        moveAction?.Disable();
    }

    void Update()
    {
        // New Input System에서 방향키 입력값(X, Y) 읽기
        moveInput = moveAction.ReadValue<Vector2>();

        // Rigidbody2D가 없는 경우 Update에서 2D 평면(X, Y) 직접 이동
        if (rb2D == null)
        {
            MoveTransform(Time.deltaTime);
        }
    }

    void FixedUpdate()
    {
        // Rigidbody2D가 있는 경우 물리 주기에 맞춰 2D 이동
        if (rb2D != null)
        {
            MoveRigidbody2D(Time.fixedDeltaTime);
        }
    }

    private void MoveTransform(float deltaTime)
    {
        Vector2 moveDir = moveInput.normalized;

        if (moveDir != Vector2.zero)
        {
            transform.position += new Vector3(moveDir.x, moveDir.y, 0f) * moveSpeed * deltaTime;
            RotatePlayer2D(moveDir, deltaTime);
        }
    }

    private void MoveRigidbody2D(float fixedDeltaTime)
    {
        Vector2 moveDir = moveInput.normalized;

        if (moveDir != Vector2.zero)
        {
            rb2D.MovePosition(rb2D.position + moveDir * moveSpeed * fixedDeltaTime);
            RotatePlayer2D(moveDir, fixedDeltaTime);
        }
    }

    private void RotatePlayer2D(Vector2 moveDir, float deltaTime)
    {
        if (!rotateTowardsDirection) return;

        // 2D 평면(X, Y)에서 진행 방향 각도 계산 (위쪽 방향 기준)
        float targetAngle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg - 90f;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotateSpeed * deltaTime);
    }
}
