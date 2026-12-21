using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Player(0), CameraFollow(100), KeepFixed(150) 이후에 위치를 맞춰 왼쪽 끝이 밀리지 않게 함
[DefaultExecutionOrder(200)]
public class BlockHealthBar : MonoBehaviour
{
    public enum FollowMode
    {
        Player, // 플레이어 머리 위에 고정
        Camera, // Main Camera 화면 위치에 고정
        None    // 현재 자리에 고정 (Player/Camera 자식 오브젝트이거나 UI/고정 발판일 때)
    }

    [Header("체력 설정")]
    public float maxHp = 100f;
    public float currentHp = 100f;

    [Tooltip("체력바가 줄어드는 속도 (초당 비율, 0이면 즉시 줄어듦)")]
    public float smoothSpeed = 3f;

    [Header("고정 기준 (월드 블럭 체력바용)")]
    public FollowMode followMode = FollowMode.Player;

    [Tooltip("비워두면 Follow Mode에 맞춰 Player 또는 Main Camera를 자동 탐색")]
    public Transform target;

    [Header("추가 연동 (선택 사항)")]
    [Tooltip("Canvas UI 체력바 이미지(HP_Fill)도 같이 줄이고 싶으면 연결하세요")]
    public Image uiFillImage;

    [Tooltip("체력 텍스트(TMP)도 같이 바꾸고 싶으면 연결하세요")]
    public TMP_Text hpText;

    [Header("동작 옵션")]
    [Tooltip("체크하면 체력이 0일 때 게임 정지")]
    public bool stopGameOnZero = true;

    [Tooltip("체크하면 체력이 0일 때 R키로 재시작")]
    public bool restartWithR = true;

    [Tooltip("체크하면 콘솔 창에 데미지 로그를 출력 (테스트 후 해제 가능)")]
    public bool showDebugLog = true;

    private float displayRatio = 1f;
    private bool isDead;

    private SpriteRenderer spriteRenderer;
    private Image selfImage;
    private bool shouldShrinkSelf;
    private bool useLocalSpace;
    private bool initialized;

    private Vector3 baseLocalPos;
    private Vector3 baseLocalScale;
    private Vector3 localRight;
    private Vector3 baseWorldPos;
    private Vector3 worldRight;
    private Vector3 offsetFromTarget;
    private float fixedZ;
    private float unitWidth = 1f;

    private Color originalPlayerColor = Color.white;
    private SpriteRenderer flashTargetRenderer;
    private float flashTimer;

    public bool IsDead => isDead;

    private void Awake()
    {
        maxHp = Mathf.Max(1f, maxHp);
        if (currentHp <= 0f || currentHp > maxHp)
        {
            currentHp = maxHp;
        }
        displayRatio = Mathf.Clamp01(currentHp / maxHp);
        isDead = false;

        spriteRenderer = GetComponent<SpriteRenderer>();
        selfImage = GetComponent<Image>();

        // UI Image에 직접 붙였으면 uiFillImage로 자동 연결
        if (selfImage != null && uiFillImage == null)
        {
            uiFillImage = selfImage;
        }

        // Player 본체나 UI 오브젝트에 붙었을 때는 본체 크기를 줄이지 않음
        bool isPlayerBody = GetComponent("Player") != null || GetComponent("PlayerController") != null;
        shouldShrinkSelf = spriteRenderer != null && selfImage == null && !isPlayerBody;

        if (shouldShrinkSelf && spriteRenderer.sprite != null)
        {
            unitWidth = spriteRenderer.drawMode == SpriteDrawMode.Simple
                ? spriteRenderer.sprite.bounds.size.x
                : spriteRenderer.size.x;
        }
        else if (shouldShrinkSelf && TryGetComponent<BoxCollider2D>(out BoxCollider2D col))
        {
            unitWidth = col.size.x;
        }

        if (unitWidth <= 0.0001f)
        {
            unitWidth = 1f;
        }
    }

    private void Start()
    {
        baseLocalPos = transform.localPosition;
        baseLocalScale = transform.localScale;
        localRight = transform.localRotation * Vector3.right;

        baseWorldPos = transform.position;
        worldRight = transform.rotation * Vector3.right;
        fixedZ = transform.position.z;

        ResolveTarget();

        if (target == transform)
        {
            followMode = FollowMode.None;
        }

        useLocalSpace = transform.parent != null &&
                        (followMode == FollowMode.None || transform.parent == target);

        if (!useLocalSpace && target != null)
        {
            offsetFromTarget = new Vector3(
                transform.position.x - target.position.x,
                transform.position.y - target.position.y,
                0f
            );
        }

        // 피격 깜빡임 대상 찾기
        GameObject playerObj = FindPlayerObject();
        if (playerObj != null)
        {
            flashTargetRenderer = playerObj.GetComponent<SpriteRenderer>();
            if (flashTargetRenderer != null)
            {
                originalPlayerColor = flashTargetRenderer.color;
            }
        }

        initialized = true;
        ApplyVisuals(displayRatio);
    }

    private void Update()
    {
        float targetRatio = Mathf.Clamp01(currentHp / maxHp);
        if (smoothSpeed <= 0f)
        {
            displayRatio = targetRatio;
        }
        else
        {
            displayRatio = Mathf.MoveTowards(displayRatio, targetRatio, smoothSpeed * Time.unscaledDeltaTime);
        }

        if (flashTimer > 0f && flashTargetRenderer != null)
        {
            flashTimer -= Time.unscaledDeltaTime;
            if (flashTimer <= 0f)
            {
                flashTargetRenderer.color = originalPlayerColor;
            }
        }

        if (isDead && restartWithR && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void LateUpdate()
    {
        if (!initialized) return;
        ApplyVisuals(displayRatio);
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f) return;

        float prevHp = currentHp;
        currentHp = Mathf.Max(0f, currentHp - amount);

        if (showDebugLog)
        {
            Debug.Log($"[BlockHealthBar] 체력 감소: {prevHp:F0} -> {currentHp:F0} / {maxHp:F0}", this);
        }

        if (flashTargetRenderer != null)
        {
            flashTargetRenderer.color = new Color(1f, 0.35f, 0.35f, originalPlayerColor.a);
            flashTimer = 0.12f;
        }

        if (currentHp <= 0f)
        {
            HandleDeath();
        }
    }

    public void Heal(float amount)
    {
        if (amount <= 0f) return;

        currentHp = Mathf.Min(maxHp, currentHp + amount);
        if (currentHp > 0f)
        {
            isDead = false;
        }
    }

    public void ResetBar()
    {
        currentHp = maxHp;
        displayRatio = 1f;
        isDead = false;
        if (initialized)
        {
            ApplyVisuals(1f);
        }
    }

    private void ResolveTarget()
    {
        if (followMode == FollowMode.None || target != null) return;

        if (followMode == FollowMode.Camera)
        {
            Camera cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            if (cam != null) target = cam.transform;
        }
        else
        {
            GameObject playerObj = FindPlayerObject();
            if (playerObj != null) target = playerObj.transform;
        }
    }

    private GameObject FindPlayerObject()
    {
        if (followMode == FollowMode.Player && target != null) return target.gameObject;

        GameObject found = GameObject.Find("Player");
        if (found != null) return found;

        try
        {
            found = GameObject.FindWithTag("Player");
            if (found != null) return found;
        }
        catch { }

        return null;
    }

    private void HandleDeath()
    {
        isDead = true;

        if (showDebugLog)
        {
            Debug.Log("[BlockHealthBar] 체력이 0이 되었습니다!", this);
        }

        if (!stopGameOnZero) return;

        GameObject playerObj = FindPlayerObject();
        if (playerObj != null)
        {
            foreach (MonoBehaviour script in playerObj.GetComponents<MonoBehaviour>())
            {
                if (script == null || script == this) continue;
                string typeName = script.GetType().Name;
                if (typeName == "Player" || typeName == "PlayerController")
                {
                    script.enabled = false;
                }
            }

            if (playerObj.TryGetComponent<Rigidbody2D>(out Rigidbody2D rb))
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        Time.timeScale = 0f;
    }

    private void ApplyVisuals(float ratio)
    {
        float clamped = Mathf.Clamp01(ratio);

        // 1. 월드 블럭 체력바 (왼쪽 끝 고정, 오른쪽부터 축소)
        if (shouldShrinkSelf)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = clamped > 0.001f;
            }

            float newScaleX = baseLocalScale.x * clamped;
            transform.localScale = new Vector3(newScaleX, baseLocalScale.y, baseLocalScale.z);

            float halfShiftLocal = (Mathf.Abs(baseLocalScale.x) - Mathf.Abs(newScaleX)) * 0.5f * unitWidth;

            if (useLocalSpace)
            {
                transform.localPosition = baseLocalPos - localRight * halfShiftLocal;
            }
            else
            {
                float parentScaleX = transform.parent != null ? Mathf.Abs(transform.parent.lossyScale.x) : 1f;
                float halfShiftWorld = halfShiftLocal * parentScaleX;

                Vector3 anchorCenter = (followMode != FollowMode.None && target != null)
                    ? new Vector3(target.position.x + offsetFromTarget.x, target.position.y + offsetFromTarget.y, fixedZ)
                    : baseWorldPos;

                transform.position = anchorCenter - worldRight * halfShiftWorld;
            }
        }

        // 2. Canvas UI 체력바 이미지 연동 (선택)
        if (uiFillImage != null)
        {
            uiFillImage.enabled = clamped > 0.001f;
            RectTransform rt = uiFillImage.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(clamped, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // 3. 체력 텍스트 연동 (선택)
        if (hpText != null)
        {
            hpText.text = currentHp <= 0f
                ? "DEAD"
                : $"HP: {Mathf.CeilToInt(currentHp)} / {Mathf.CeilToInt(maxHp)}";
        }
    }
}
