using UnityEngine;

/// <summary>
/// 자동차 뒷바퀴 부품 클래스.
/// 이동 속도에 맞춘 구름 회전과 노면 흔들림, 가속 시 미세하게 눌리는 서스펜션 반응을 표현합니다.
/// </summary>
public class BackWheel : MonoBehaviour
{
    [Header("바퀴 회전 설정")]
    [Tooltip("바퀴 반지름 (회전 속도 계산용)")]
    [SerializeField] private float wheelRadius = 0.35f;

    [Header("노면 흔들림 및 서스펜션 설정")]
    [Tooltip("최대 상하 흔들림 폭")]
    [SerializeField] private float bounceHeight = 0.045f;

    [Tooltip("노면 흔들림 속도")]
    [SerializeField] private float bounceFrequency = 18f;

    [Tooltip("앞바퀴와의 흔들림 위상차(라디안)")]
    [SerializeField] private float phaseOffset = 0f;

    [Tooltip("가속 시 뒷바퀴가 눌리는 정도")]
    [SerializeField] private float squatAmount = 0.025f;

    [Tooltip("위치 보간 속도")]
    [SerializeField] private float smoothSpeed = 14f;

    private Vector3 initialLocalPosition;
    private Vector3 initialLocalEuler;
    private float currentRotationZ;
    private float currentYOffset;
    private float bounceTimer;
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
        currentRotationZ = initialLocalEuler.z;
        isInitialized = true;
    }

    /// <summary>
    /// 이동 속도만으로 바퀴 회전과 기본 흔들림을 적용합니다.
    /// </summary>
    public void SpinAndBounce(float linearSpeed)
    {
        float estimatedRatio = Mathf.Clamp01(Mathf.Abs(linearSpeed) / 8f);
        SpinAndBounce(linearSpeed, estimatedRatio, 0f);
    }

    /// <summary>
    /// 이동 속도, 속도 비율(0~1), 가속도 비율(-1~1)을 반영해 뒷바퀴 회전과 흔들림을 적용합니다.
    /// </summary>
    public void SpinAndBounce(float linearSpeed, float speedRatio, float accelerationRatio)
    {
        InitializeIfNeeded();

        float dt = Time.deltaTime;
        float safeRadius = Mathf.Max(0.05f, wheelRadius);

        // 오른쪽(+) 이동 시 시계 방향 회전이므로 Z 각도 감소
        float deltaAngleDeg = -(linearSpeed * dt / safeRadius) * Mathf.Rad2Deg;
        currentRotationZ = Mathf.Repeat(currentRotationZ + deltaAngleDeg, 360f);

        transform.localRotation = Quaternion.Euler(
            initialLocalEuler.x,
            initialLocalEuler.y,
            currentRotationZ
        );

        float intensity = Mathf.Clamp01(speedRatio);
        float targetY = 0f;

        if (intensity > 0.001f)
        {
            bounceTimer += dt * bounceFrequency * Mathf.Lerp(0.75f, 1.35f, intensity);
            targetY += Mathf.Sin(bounceTimer + phaseOffset) * bounceHeight * intensity;
        }

        // 가속 시 뒷쪽 차체가 내려가는 느낌을 위해 바퀴가 상대적으로 위로 살짝 들림
        targetY += Mathf.Clamp(accelerationRatio, -1f, 1f) * squatAmount;

        float blend = 1f - Mathf.Exp(-Mathf.Max(0.1f, smoothSpeed) * dt);
        currentYOffset = Mathf.Lerp(currentYOffset, targetY, blend);

        transform.localPosition = initialLocalPosition + new Vector3(0f, currentYOffset, 0f);
    }
}
