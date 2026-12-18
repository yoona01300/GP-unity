using UnityEngine;

/// <summary>
/// 자동차 상단부(지붕/캐빈) 부품 클래스.
/// 주행 시 상하 바운스와 가감속 관성에 의한 미세한 쏠림·기울기를 표현합니다.
/// </summary>
public class Top : MonoBehaviour
{
    [Header("상하 바운스 설정")]
    [Tooltip("최대 상하 흔들림 폭")]
    [SerializeField] private float bounceHeight = 0.06f;

    [Tooltip("상하 흔들림 속도")]
    [SerializeField] private float bounceFrequency = 10f;

    [Header("가감속 관성 설정")]
    [Tooltip("가속/감속 시 앞뒤로 쏠리는 거리")]
    [SerializeField] private float inertiaSwayDistance = 0.04f;

    [Tooltip("가속/감속 시 상단부가 기울어지는 각도(도)")]
    [SerializeField] private float inertiaTiltAngle = 2.5f;

    [Tooltip("움직임 보간 속도")]
    [SerializeField] private float smoothSpeed = 10f;

    private Vector3 initialLocalPosition;
    private Vector3 initialLocalEuler;
    private Vector3 currentPosOffset;
    private float currentZOffset;
    private float bounceTimer;
    private float noiseSeed;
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
        noiseSeed = Random.Range(0f, 100f);
        isInitialized = true;
    }

    /// <summary>
    /// 기본 강도로 상단부 바운스를 실행합니다.
    /// </summary>
    public void Bounce()
    {
        Bounce(1f, 0f);
    }

    /// <summary>
    /// 속도 비율(0~1)과 가속도 비율(-1~1)을 바탕으로 상단부 흔들림을 적용합니다.
    /// </summary>
    public void Bounce(float speedRatio, float accelerationRatio)
    {
        InitializeIfNeeded();

        float dt = Time.deltaTime;
        float intensity = Mathf.Clamp01(speedRatio);
        float accel = Mathf.Clamp(accelerationRatio, -1f, 1f);

        float targetY = 0f;
        if (intensity > 0.001f)
        {
            bounceTimer += dt * bounceFrequency * Mathf.Lerp(0.7f, 1.35f, intensity);
            float wave = Mathf.Sin(bounceTimer);
            float noise = (Mathf.PerlinNoise(noiseSeed, bounceTimer * 0.5f) - 0.5f) * 2f;
            targetY = Mathf.Lerp(wave, noise, 0.25f) * bounceHeight * intensity;
        }

        // 가속 방향의 반대로 살짝 쏠리며 기울어지는 관성 연출
        Vector3 targetPosOffset = new Vector3(-accel * inertiaSwayDistance, targetY, 0f);
        float targetZ = accel * inertiaTiltAngle;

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
