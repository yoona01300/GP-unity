using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [Header("이동 / 기본")]
    public float moveSpeed = 7f;
    public float surviveTime = 30f;
    public TMP_Text timerText;

    [Header("딱딱한 점프 (손맛)")]
    public float jumpPower = 15f;
    public float jumpCut = 0.5f;
    public float riseGravity = 5f;
    public float fallGravity = 8f;

    [Header("널널한 점프 판정 (코요테 타임 / 선입력)")]
    [Tooltip("발판에서 떨어진 뒤에도 1단 점프가 되는 여유 시간(초)")]
    public float coyoteTime = 0.18f;
    [Tooltip("착지 직전에 미리 누른 스페이스를 기억해 점프해 주는 시간(초)")]
    public float jumpBufferTime = 0.15f;

    [Header("화면 흔들림")]
    public float jumpShake = 0.08f;
    public float doubleJumpShake = 0.14f;
    public float landShake = 0.12f;
    public float shakeDuration = 0.1f;

    private Rigidbody2D rb;
    private Camera cam;
    private Vector3 camOriginPos;

    // 사라지는 블럭(콜라이더 비활성화)까지 안전하게 감지하기 위해 List로 관리
    private readonly List<Collider2D> groundContacts = new List<Collider2D>();

    private float moveInput;
    private bool hasUsedGroundJump;
    private bool canDoubleJump;
    private bool isSpaceHeld;
    private bool isJumpCutDone;
    private bool isCleared;

    private float coyoteTimer;
    private float jumpBufferTimer;
    private float lastJumpTime = -10f;

    private float shakeTimer;
    private float currentShakePower;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        Time.timeScale = 1f;

        cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (cam != null)
        {
            camOriginPos = cam.transform.localPosition;
        }
    }

    private void Update()
    {
        if (isCleared || Keyboard.current == null) return;

        // 1. 타이머 (0초 되면 클리어)
        surviveTime -= Time.deltaTime;
        if (surviveTime <= 0f)
        {
            isCleared = true;
            if (timerText != null) timerText.text = "CLEAR!";
            rb.linearVelocity = Vector2.zero;
            shakeTimer = 0f;
            if (cam != null) cam.transform.localPosition = camOriginPos;
            Time.timeScale = 0f;
            return;
        }
        if (timerText != null) timerText.text = surviveTime.ToString("F1");

        // 2. A, D 좌우 이동
        moveInput = 0f;
        if (Keyboard.current.aKey.isPressed) moveInput -= 1f;
        if (Keyboard.current.dKey.isPressed) moveInput += 1f;

        // 3. 바닥 접촉 정리 및 코요테 타임 갱신
        CleanGroundContacts();
        bool onGroundNow = groundContacts.Count > 0 && Time.time - lastJumpTime > 0.1f;
        bool isSettledOnGround = onGroundNow && rb.linearVelocity.y <= 0.5f;

        if (isSettledOnGround)
        {
            hasUsedGroundJump = false;
            canDoubleJump = false;
            coyoteTimer = coyoteTime;
        }
        else if (onGroundNow && !hasUsedGroundJump)
        {
            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.deltaTime);
        }

        // 4. 점프 선입력(버퍼) & 코요테 타임 & 더블 점프
        bool pressedThisFrame = Keyboard.current.spaceKey.wasPressedThisFrame;
        if (pressedThisFrame)
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
        }

        isSpaceHeld = Keyboard.current.spaceKey.isPressed;

        if (jumpBufferTimer > 0f)
        {
            // 1단 점프: 바닥 위거나 코요테 타임 안쪽이면 허용
            if (coyoteTimer > 0f && !hasUsedGroundJump)
            {
                Jump(jumpShake);
                hasUsedGroundJump = true;
                canDoubleJump = true;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
            }
            // 더블 점프: 새 입력일 때만 발동 (착지 직전 선입력이 더블 점프로 소비되지 않게)
            else if (pressedThisFrame && canDoubleJump)
            {
                Jump(doubleJumpShake);
                canDoubleJump = false;
                jumpBufferTimer = 0f;
            }
        }
    }

    private void FixedUpdate()
    {
        if (isCleared) return;

        Vector2 vel = rb.linearVelocity;
        vel.x = moveInput * moveSpeed;

        // 스페이스에서 손 떼면 상승 속도를 바로 잘라서 딱딱하게 높이 조절
        if (!isSpaceHeld && !isJumpCutDone && vel.y > 0f && Time.time - lastJumpTime > 0.06f)
        {
            vel.y *= jumpCut;
            isJumpCutDone = true;
        }

        // 올라갈 때와 내려올 때 중력을 분리해 툭 떨어지게 함
        rb.gravityScale = vel.y < 0f ? fallGravity : riseGravity;
        rb.linearVelocity = vel;
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            Vector2 offset = Random.insideUnitCircle * currentShakePower;
            cam.transform.localPosition = camOriginPos + new Vector3(offset.x, offset.y, 0f);
        }
        else
        {
            cam.transform.localPosition = camOriginPos;
        }
    }

    private void Jump(float shakePower)
    {
        rb.gravityScale = riseGravity;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpPower);
        isJumpCutDone = false;
        lastJumpTime = Time.time;
        Shake(shakePower);
    }

    private void Shake(float power)
    {
        currentShakePower = shakeTimer <= 0f ? power : Mathf.Max(currentShakePower, power);
        shakeTimer = shakeDuration;
    }

    private void CleanGroundContacts()
    {
        for (int i = groundContacts.Count - 1; i >= 0; i--)
        {
            Collider2D col = groundContacts[i];
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
            {
                groundContacts.RemoveAt(i);
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        bool wasGrounded = groundContacts.Count > 0;
        UpdateGroundContact(col);

        if (!wasGrounded && groundContacts.Count > 0 && Mathf.Abs(col.relativeVelocity.y) > 4f)
        {
            Shake(landShake);
        }
    }

    private void OnCollisionStay2D(Collision2D col)
    {
        UpdateGroundContact(col);
    }

    private void OnCollisionExit2D(Collision2D col)
    {
        if (col.collider.CompareTag("Ground"))
        {
            groundContacts.Remove(col.collider);
        }
    }

    private void UpdateGroundContact(Collision2D col)
    {
        if (!col.collider.CompareTag("Ground")) return;

        bool touchingTop = false;
        for (int i = 0; i < col.contactCount; i++)
        {
            if (col.GetContact(i).normal.y > 0.5f)
            {
                touchingTop = true;
                break;
            }
        }

        if (touchingTop)
        {
            if (!groundContacts.Contains(col.collider))
            {
                groundContacts.Add(col.collider);
            }
        }
        else
        {
            groundContacts.Remove(col.collider);
        }
    }
}
