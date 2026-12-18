using UnityEngine;

/// <summary>
/// 자동차 창문 부품 클래스.
/// 주행 시 차체보다 빠르고 미세한 고주파 덜컹거림(진동)을 표현합니다.
/// </summary>
public class Window : MonoBehaviour
{
    [Header("창문 진동 설정")]
    [Tooltip("미세 위치 진동 폭")]
    [SerializeField] private float rattlePositionAmount = 0.015f;

    [Tooltip("미세 회전 진동 각도(도)")]
    [SerializeField] private float rattleAngle = 1.2f;

    [Tooltip("진동 속도(고주파)")]
    [SerializeField] private float rattleFrequency = 32f;

    [Tooltip("정지 시 복귀 보간 속도")]
    [SerializeField] private float smoothSpeed = 16f;

    private Vector3 initialLocalPosition;
    private Vector3 initialLocalEuler;
    private Vector3 currentPosOffset;
    private float currentZOffset;
    private float rattleTimer;
    private float seedX;
    private float seedY;
    private float seedZ;
    private bool isInitialized;

    private void Awake()
    {
        InitializeIfNeeded();
    }

    private void InitializeIfNeeded()
    {
        if (isInitialized)
        {
            return;
        }

        initialLocalPosition = transform.localPosition;
        initialLocalEuler = transform.localEulerAngles;
        seedX = Random.Range(0f, 100f);
        seedY = Random.Range(100f, 200f);
        seedZ = Random.Range(200f, 300f);
        isInitialized = true;
    }

    /// <summary>
    /// 기본 강도로 창문 진동을 실행합니다.
    /// </summary>
    public void Rattle()
    {
        Rattle(1f);
    }

    /// <summary>
    /// 속도 비율(0~1)에 따라 창문의 미세한 덜컹거림을 적용합니다.
    /// </summary>
    public void Rattle(float speedRatio)
    {
        InitializeIfNeeded();

        float dt = Time.deltaTime;
        float intensity = Mathf.Clamp01(speedRatio);

        Vector3 targetPosOffset = Vector3.zero;
        float targetZ = 0f;

        if (intensity > 0.001f)
        {
            rattleTimer += dt * rattleFrequency * Mathf.Lerp(0.8f, 1.3f, intensity);
            float nx = (Mathf.PerlinNoise(seedX, rattleTimer) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(seedY, rattleTimer) - 0.5f) * 2f;
            float nz = (Mathf.PerlinNoise(seedZ, rattleTimer * 0.85f) - 0.5f) * 2f;

            targetPosOffset = new Vector3(nx, ny, 0f) * (rattlePositionAmount * intensity);
            targetZ = nz * rattleAngle * intensity;
        }

        float blend = 1f - Mathf.Exp(-Mathf.Max(0.1f, smoothSpeed) * dt);
        currentPosOffset = Vector3.Lerp(currentPosOffset, targetPosOffset, blend);
        currentZOffset = Mathf.Lerp(currentZOffset, targetZ, blend);

        transform.localPosition = initialLocalPosition + currentPosOffset;
        transform.localRotation = Quaternion.Euler(
            initialLocalEuler.x,
            initialLocalEuler.y,
            initialLocalEuler.z + currentZOffset
        );
    }
}
