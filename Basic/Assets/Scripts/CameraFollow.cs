using UnityEngine;

// Player.cs의 화면 흔들림(LateUpdate)보다 늦게 실행되도록 순서 지정
[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour
{
    [Header("따라갈 대상")]
    [Tooltip("Player 오브젝트를 끌어다 놓으세요 (비워두면 'Player' 이름/태그로 자동 탐색)")]
    public Transform target;

    [Header("카메라 위치 / 부드러움")]
    [Tooltip("플레이어 기준 위치 오프셋 (2D에서는 Z값을 -10으로 유지)")]
    public Vector3 offset = new Vector3(0f, 1f, -10f);

    [Tooltip("0이면 즉시 따라가고, 숫자가 클수록 부드럽게 늦게 따라감")]
    [Range(0f, 1f)]
    public float smoothTime = 0.12f;

    [Header("따라갈 축")]
    public bool followX = true;
    public bool followY = true;

    [Header("카메라 이동 범위 제한 (선택)")]
    public bool useBounds = false;
    public Vector2 minBounds = new Vector2(-10f, -5f);
    public Vector2 maxBounds = new Vector2(10f, 10f);

    private Vector3 velocity = Vector3.zero;
    private Vector3 currentPos;
    private Vector3 baseLocalPos;
    private Vector3 lastAppliedLocalPos;

    private void Awake()
    {
        baseLocalPos = transform.localPosition;
        currentPos = transform.position;
        lastAppliedLocalPos = transform.localPosition;
    }

    private void Start()
    {
        if (target == null)
        {
            TryFindTarget();
        }
    }

    private void TryFindTarget()
    {
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj == null)
        {
            playerObj = GameObject.FindWithTag("Player");
        }

        if (playerObj != null)
        {
            target = playerObj.transform;
        }
        else
        {
            Debug.LogWarning("CameraFollow: 따라갈 대상을 찾지 못했습니다. 인스펙터의 Target 칸에 플레이어를 직접 끌어다 놓으세요.", this);
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // Player.cs의 화면 흔들림 코드가 위치를 덮어썼을 때 흔들림 수치만 분리 추출
        Vector3 rawLocal = transform.localPosition;
        Vector3 shakeOffset = Vector3.zero;
        if ((rawLocal - lastAppliedLocalPos).sqrMagnitude > 0.000001f)
        {
            shakeOffset = rawLocal - baseLocalPos;
            shakeOffset.z = 0f;
        }

        if (Time.deltaTime > 0f)
        {
            float targetX = followX ? target.position.x + offset.x : currentPos.x;
            float targetY = followY ? target.position.y + offset.y : currentPos.y;
            float targetZ = offset.z;

            if (useBounds)
            {
                targetX = Mathf.Clamp(targetX, minBounds.x, maxBounds.x);
                targetY = Mathf.Clamp(targetY, minBounds.y, maxBounds.y);
            }

            Vector3 targetPos = new Vector3(targetX, targetY, targetZ);

            if (smoothTime <= 0f)
            {
                currentPos = targetPos;
                velocity = Vector3.zero;
            }
            else
            {
                currentPos = Vector3.SmoothDamp(currentPos, targetPos, ref velocity, smoothTime);
            }

            currentPos.z = offset.z;

            if (useBounds)
            {
                currentPos.x = Mathf.Clamp(currentPos.x, minBounds.x, maxBounds.x);
                currentPos.y = Mathf.Clamp(currentPos.y, minBounds.y, maxBounds.y);
            }
        }

        Vector3 worldShake = transform.parent != null
            ? transform.parent.TransformVector(shakeOffset)
            : shakeOffset;

        transform.position = currentPos + worldShake;
        lastAppliedLocalPos = transform.localPosition;
    }
}
