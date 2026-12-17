using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("이동 설정 (New Input System)")]
    [SerializeField] private float moveSpeed = 5f;
    [Tooltip("PlayerControls.inputactions 에셋을 연결하면 해당 설정을 사용합니다. 비워두면 코드에서 WASD 액션을 자동 생성합니다.")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("스턴 설정")]
    [SerializeField] private Color stunnedColor = new Color(1f, 0.45f, 0.45f, 1f);
    [Tooltip("체크하면 StunItem 충돌 시 영구 정지합니다. 해제하면 지정된 시간(초) 동안 멈춥니다.")]
    [SerializeField] private bool permanentStun = false;

    [Header("디버그 화면 표시")]
    [SerializeField] private bool showHUD = true;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Color originalColor = Color.white;

    private InputAction moveAction;
    private InputAction runtimeMoveAction;

    private Vector2 moveInput;
    private int coinCount;
    private bool isStunned;
    private float stunRemainingTime;
    private Coroutine stunCoroutine;

    public int CoinCount => coinCount;
    public bool IsStunned => isStunned;

    private void Reset()
    {
        Rigidbody2D resetRb = GetComponent<Rigidbody2D>();
        resetRb.gravityScale = 0f;
        resetRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        BoxCollider2D resetCol = GetComponent<BoxCollider2D>();
        resetCol.isTrigger = false;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        SetupInputAction();
    }

    private void SetupInputAction()
    {
        if (inputActions != null)
        {
            InputActionMap playerMap = inputActions.FindActionMap("Player", throwIfNotFound: false);
            if (playerMap != null)
            {
                moveAction = playerMap.FindAction("Move", throwIfNotFound: false);
            }
        }

        // 별도 .inputactions 에셋 없이도 즉시 동작하도록 WASD 액션 자동 생성
        if (moveAction == null)
        {
            runtimeMoveAction = new InputAction(
                name: "Move",
                type: InputActionType.Value,
                expectedControlType: "Vector2"
            );
            runtimeMoveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            moveAction = runtimeMoveAction;
        }
    }

    private void OnEnable()
    {
        moveAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        if (rb != null)
        {
            SetVelocity(Vector2.zero);
        }
    }

    private void OnDestroy()
    {
        runtimeMoveAction?.Dispose();
    }

    private void Update()
    {
        if (isStunned)
        {
            moveInput = Vector2.zero;
            if (!permanentStun && stunRemainingTime > 0f)
            {
                stunRemainingTime = Mathf.Max(0f, stunRemainingTime - Time.deltaTime);
            }
            return;
        }

        Vector2 rawInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        moveInput = Vector2.ClampMagnitude(rawInput, 1f);
    }

    private void FixedUpdate()
    {
        if (isStunned)
        {
            SetVelocity(Vector2.zero);
            return;
        }

        SetVelocity(moveInput * moveSpeed);
    }

    public void AddCoin(int amount)
    {
        coinCount += amount;
        Debug.Log($"[Coin] 코인 획득! 현재 코인: {coinCount}");
    }

    public void Stun(float duration)
    {
        if (stunCoroutine != null)
        {
            StopCoroutine(stunCoroutine);
            stunCoroutine = null;
        }

        isStunned = true;
        moveInput = Vector2.zero;
        SetVelocity(Vector2.zero);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = stunnedColor;
        }

        if (permanentStun)
        {
            stunRemainingTime = 0f;
            Debug.Log("[StunItem] 플레이어가 정지했습니다. (영구 정지 모드)");
            return;
        }

        float safeDuration = Mathf.Max(0.1f, duration);
        stunRemainingTime = safeDuration;
        Debug.Log($"[StunItem] 스턴! {safeDuration:F1}초 동안 멈춥니다.");
        stunCoroutine = StartCoroutine(RecoverFromStun(safeDuration));
    }

    private IEnumerator RecoverFromStun(float duration)
    {
        yield return new WaitForSeconds(duration);

        isStunned = false;
        stunRemainingTime = 0f;
        stunCoroutine = null;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }

        Debug.Log("[StunItem] 스턴 해제! 다시 이동할 수 있습니다.");
    }

    private void SetVelocity(Vector2 velocity)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }

    private void OnGUI()
    {
        if (!showHUD) return;

        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleLeft
        };
        style.normal.textColor = Color.white;

        string status = isStunned
            ? (permanentStun ? "STOPPED (Permanent)" : $"STUNNED ({stunRemainingTime:F1}s)")
            : "MOVING (WASD)";

        GUI.Box(new Rect(16, 16, 260, 62), $"Coins: {coinCount}\nStatus: {status}", style);
    }
}
