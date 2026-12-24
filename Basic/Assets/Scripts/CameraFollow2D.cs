using UnityEngine;

/// <summary>
/// 플레이어 새의 비행 위치를 부드럽게 따라가는 2D 카메라 스크립트
/// </summary>
public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public float smoothSpeedX = 8f;
    public float smoothSpeedY = 4f;
    public float minCamY = 0.5f;
    public float maxCamY = 2.2f;

    private void LateUpdate()
    {
        if (target == null) return;
        float targetX = Mathf.Lerp(transform.position.x, target.position.x, smoothSpeedX * Time.deltaTime);
        float clampedTargetY = Mathf.Clamp(target.position.y, minCamY, maxCamY);
        float targetY = Mathf.Lerp(transform.position.y, clampedTargetY, smoothSpeedY * Time.deltaTime);

        transform.position = new Vector3(targetX, targetY, transform.position.z);
    }
}
