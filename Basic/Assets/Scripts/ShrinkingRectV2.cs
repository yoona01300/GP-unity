using UnityEngine;

public class ShrinkingRectV2 : MonoBehaviour
{
    public enum AnchorMode
    {
        Center, // 가운데 기준 (양쪽에서 줄어듦)
        Left,   // 왼쪽 끝 고정
        Right   // 오른쪽 끝 고정
    }

    [Header("기준점 / 길이")]
    [Tooltip("어느 쪽을 고정한 채 줄이고 늘릴지 선택")]
    public AnchorMode anchor = AnchorMode.Center;

    [Tooltip("원래 가로 길이 대비 최소 비율 (0.2 = 20%까지 축소)")]
    [Range(0.05f, 1f)]
    public float minWidthRatio = 0.2f;

    [Header("시간 설정 (초)")]
    public float shrinkTime = 1.0f;    // 줄어드는 시간
    public float holdShortTime = 0.4f; // 짧아진 상태로 대기
    public float expandTime = 1.0f;    // 다시 늘어나는 시간
    public float holdLongTime = 0.4f;  // 길어진 상태로 대기

    [Header("움직임 느낌")]
    [Tooltip("체크: 부드럽게 / 해제: 일정 속도로 딱딱하게")]
    public bool smoothMove = true;

    private Vector3 baseLocalPos;
    private Vector3 baseScale;
    private Vector3 localRight;
    private float unitWidth = 1f;
    private float timer;

    private void Awake()
    {
        baseLocalPos = transform.localPosition;
        baseScale = transform.localScale;
        localRight = transform.localRotation * Vector3.right;

        // 기본 사각형이 아닌 스프라이트도 실제 가로 길이에 맞게 보정
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            unitWidth = sr.sprite.bounds.size.x;
        }
        else
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                unitWidth = col.size.x;
            }
        }
    }

    private void FixedUpdate()
    {
        float sTime = Mathf.Max(0.01f, shrinkTime);
        float hsTime = Mathf.Max(0f, holdShortTime);
        float eTime = Mathf.Max(0.01f, expandTime);
        float hlTime = Mathf.Max(0f, holdLongTime);

        float totalCycle = sTime + hsTime + eTime + hlTime;
        timer = (timer + Time.fixedDeltaTime) % totalCycle;

        float ratio;
        if (timer < sTime)
        {
            ratio = Interpolate(1f, minWidthRatio, timer / sTime);
        }
        else if (timer < sTime + hsTime)
        {
            ratio = minWidthRatio;
        }
        else if (timer < sTime + hsTime + eTime)
        {
            ratio = Interpolate(minWidthRatio, 1f, (timer - sTime - hsTime) / eTime);
        }
        else
        {
            ratio = 1f;
        }

        // 가로 스케일 적용 (Box Collider 2D도 함께 조절됨)
        float newScaleX = baseScale.x * ratio;
        transform.localScale = new Vector3(newScaleX, baseScale.y, baseScale.z);

        // 선택한 고정 방향에 맞춰 위치 보정
        float halfShift = (Mathf.Abs(baseScale.x) - Mathf.Abs(newScaleX)) * 0.5f * unitWidth;
        float posOffset = anchor switch
        {
            AnchorMode.Left => -halfShift,
            AnchorMode.Right => halfShift,
            _ => 0f
        };

        transform.localPosition = baseLocalPos + localRight * posOffset;
    }

    private float Interpolate(float from, float to, float t)
    {
        return smoothMove ? Mathf.SmoothStep(from, to, t) : Mathf.Lerp(from, to, t);
    }
}
