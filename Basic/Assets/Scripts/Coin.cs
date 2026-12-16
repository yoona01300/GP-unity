using UnityEngine;

public class Coin : MonoBehaviour
{
    [Header("회전 설정 (Rotation)")]
    [Tooltip("초당 회전 각도 (도/초)")]
    public float rotateSpeed = 90f;

    [Tooltip("회전 축 (기본값: Y축 기준 제자리 회전)")]
    public Vector3 rotationAxis = Vector3.up;

    [Header("부유 움직임 설정 (Floating)")]
    [Tooltip("위아래로 움직이는 최대 거리 (폭)")]
    public float moveAmplitude = 0.2f;

    [Tooltip("위아래로 움직이는 속도")]
    public float moveFrequency = 2f;

    private Vector3 startLocalPosition;

    void Start()
    {
        // 시작 시점의 로컬 위치를 기준점으로 저장
        startLocalPosition = transform.localPosition;
    }

    void Update()
    {
        // 1. 지정된 축과 속도로 계속 회전
        transform.Rotate(rotationAxis, rotateSpeed * Time.deltaTime, Space.World);

        // 2. Sin 곡선을 이용해 위아래로 부드럽게 조금씩 움직임
        float offsetY = Mathf.Sin(Time.time * moveFrequency) * moveAmplitude;
        transform.localPosition = new Vector3(
            startLocalPosition.x,
            startLocalPosition.y + offsetY,
            startLocalPosition.z
        );
    }
}
