using UnityEngine;

/// <summary>
/// 자동차 하단부(차체 하부) 부품 클래스.
/// Shake 메서드를 통해 로컬 rotation Z 값을 회전시켜 주행 중 흔들림을 표현합니다.
/// </summary>
public class Bottom : MonoBehaviour
{
    [Header("Z축 회전 흔들림 설정")]
    [Tooltip("최대 Z축 회전 흔들림 각도(도)")]
    [SerializeField] private float shakeAngle = 3.5f;

    [Tooltip("흔들림 속도(주파수)")]
    [SerializeField] private float shakeFrequency = 14f;

    [Tooltip("사인파에 섞을 불규칙 노이즈 비율 (0 = 규칙적, 1 = 완전 노이즈)")]
    [Range(0f, 1f)]
    [SerializeField] private float noiseBlend = 0.35f;

    [Tooltip("정지 시 원래 각도로 복귀하는 반응 속도")]
    [SerializeField] private float smoothSpeed = 12f;

    [Tooltip("정지 상태 공회전 흔들림 비율 (0 = 정지 시 흔들림 없음)")]
    [Range(0f, 0.3f)]
    [SerializeField] private float idleIntensity = 0f;

    private Vector3 initialLocalEuler;
    private float currentZOffset;
    private float shakeTimer;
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

        initialLocalEuler = transform.localEulerAngles;
        noiseSeed = Random.Range(0f, 100f);
        isInitialized = true;
    }

    /// <summary>
    /// 최대 강도 기준으로 하단부 Z축 회전 흔들림을 적용합니다.
    /// </summary>
    public void Shake()
    {
        Shake(1f);
    }

    /// <summary>
    /// 속도 비율(0~1)에 따라 rotation Z 값을 회전시켜 흔들리는 느낌을 표현합니다.
    /// </summary>
    public void Shake(float speedRatio)
    {
        InitializeIfNeeded();

        float dt = Time.deltaTime;
        float intensity = Mathf.Max(Mathf.Clamp01(speedRatio), idleIntensity);
        float targetZOffset = 0f;

        if (intensity > 0.001f)
        {
            shakeTimer += dt * shakeFrequency * Mathf.Lerp(0.6f, 1.4f, intensity);
            float sineWave = Mathf.Sin(shakeTimer);
            float noiseWave = (Mathf.PerlinNoise(noiseSeed, shakeTimer * 0.7f) - 0.5f) * 2f;
            targetZOffset = Mathf.Lerp(sineWave, noiseWave, noiseBlend) * shakeAngle * intensity;
        }

        float blend = 1f - Mathf.Exp(-Mathf.Max(0.1f, smoothSpeed) * dt);
        currentZOffset = Mathf.Lerp(currentZOffset, targetZOffset, blend);

        transform.localRotation = Quaternion.Euler(
            initialLocalEuler.x,
            initialLocalEuler.y,
            initialLocalEuler.z + currentZOffset
        );
    }
}
