using UnityEngine;

/// <summary>
/// [무한 반복(Infinite Looping) & 자체 하늘 흐름 패럴랙스 스크립트]
/// 카메라 이동에 따른 거리감(Parallax)과 하늘/구름의 자체 흐름(autoScrollSpeedX)을 동시에 계산하며,
/// 좌우 어느 방향으로 끝없이 이동해도 자식 섹션들이 끊김 없이 무한 순환합니다.
/// </summary>
public class InfiniteParallaxLayer2D : MonoBehaviour
{
    [Tooltip("0에 가까울수록 원경(느림), 1은 주경(바닥), 1보다 크면 전경(빠름)")]
    public float parallaxFactor = 0.5f;
    [Tooltip("무한 반복되는 1개 섹션의 가로 길이")]
    public float unitWidth = 24f;
    [Tooltip("하늘 공간이나 구름이 가만히 있어도 자체적으로 흐르는 속도")]
    public float autoScrollSpeedX = 0f;

    private Transform camTransform;
    private Vector3 lastCamPos;

    private void Start()
    {
        if (Camera.main != null)
        {
            camTransform = Camera.main.transform;
            lastCamPos = camTransform.position;
        }
    }

    private void LateUpdate()
    {
        if (camTransform == null) return;

        Vector3 deltaCam = camTransform.position - lastCamPos;
        lastCamPos = camTransform.position;

        float parallaxMoveX = deltaCam.x * (1f - parallaxFactor);
        float autoMoveX = autoScrollSpeedX * Time.deltaTime;
        transform.position += new Vector3(parallaxMoveX + autoMoveX, 0f, 0f);

        if (unitWidth > 0.01f && transform.childCount > 0)
        {
            float threshold = unitWidth * 1.5f;
            float totalSpan = unitWidth * transform.childCount;

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                float distFromCam = camTransform.position.x - child.position.x;

                if (distFromCam > threshold)
                {
                    child.position += new Vector3(totalSpan, 0f, 0f);
                }
                else if (distFromCam < -threshold)
                {
                    child.position -= new Vector3(totalSpan, 0f, 0f);
                }
            }
        }
    }
}
