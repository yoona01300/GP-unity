using UnityEngine;

// Player·CameraFollow 이동 이후에 위치를 맞추도록 실행 순서 지정
[DefaultExecutionOrder(150)]
public class KeepFixed : MonoBehaviour
{
    [Header("고정 기준 (비워두면 Player 자동 찾기)")]
    public Transform target;

    [Tooltip("체크: Main Camera 기준 고정 / 해제: Player(또는 Target) 머리 위 고정")]
    public bool fixToCamera = false;

    private Vector3 offset;
    private float fixedZ;
    private Camera cam;
    private RectTransform uiRect;
    private Canvas parentCanvas;
    private bool isScreenOverlayUI;

    private void Start()
    {
        cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        uiRect = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();

        bool isOverlay = uiRect != null && parentCanvas != null && parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
        if (isOverlay && fixToCamera)
        {
            // Overlay Canvas 안의 UI는 이미 카메라 화면에 고정되어 있음
            enabled = false;
            return;
        }

        if (fixToCamera)
        {
            if (cam != null) target = cam.transform;
        }
        else if (target == null)
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj == null) playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) target = playerObj.transform;
        }

        if (target == null)
        {
            Debug.LogWarning("KeepFixed: 대상을 찾지 못했습니다. Target 칸에 Player나 Main Camera를 직접 넣어주세요.", this);
            enabled = false;
            return;
        }

        isScreenOverlayUI = !fixToCamera && isOverlay;

        if (isScreenOverlayUI && cam != null)
        {
            // Canvas 안 UI(체력바 등)의 현재 화면 위치를 플레이어 기준 거리로 변환해 저장
            float depth = Mathf.Abs(target.position.z - cam.transform.position.z);
            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(uiRect.position.x, uiRect.position.y, depth));
            offset = new Vector3(worldPos.x - target.position.x, worldPos.y - target.position.y, 0f);
        }
        else
        {
            // 일반 블럭의 현재 배치 위치를 그대로 기억
            fixedZ = transform.position.z;
            offset = new Vector3(
                transform.position.x - target.position.x,
                transform.position.y - target.position.y,
                0f
            );
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        if (isScreenOverlayUI && cam != null)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(target.position + offset);
            uiRect.position = new Vector3(screenPos.x, screenPos.y, uiRect.position.z);
        }
        else
        {
            transform.position = new Vector3(
                target.position.x + offset.x,
                target.position.y + offset.y,
                fixedZ
            );
        }
    }
}
