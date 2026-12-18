using UnityEngine;

/// <summary>
/// 자동차 앞바퀴 부품 클래스.
/// 이동 속도에 맞춘 구름 회전, 뒷바퀴와 위상차를 둔 노면 흔들림, 감속 시 앞코 눌림 반응을 표현합니다.
/// </summary>
public class FrontWheel : MonoBehaviour
{
    [Header("바퀴 회전 설정")]
    [Tooltip("바퀴 반지름 (회전 속도 계산용)")]
    [SerializeField] private float wheelRadius = 0.35f;

    [Header("노면 흔들림 및 서스펜션 설정")]
    [Tooltip("최대 상하 흔들림 폭")]
    [SerializeField] private float bounceHeight = 0.05f;

    [Tooltip("노면 흔들림 속도")]
    [SerializeField] private float bounceFrequency = 20f;

    [Tooltip("뒷바퀴와 다른 흔들림을 만들기 위한 위상차(라디안)")]
    [SerializeField] private float phaseOffset = 1.4f;

    [Tooltip("감속(제동) 시 앞바퀴 서스펜션이 눌리는 정도")]
    [SerializeField] private float diveAmount = 0.03f;

    [Tooltip("위치 보간 속도")]
    [SerializeField] private float smoothSpeed = 15f;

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
    /// 이동 속도, 속도 비율(0~1), 가속도 비율(-1~1)을 반영해 앞바퀴 회전과 흔들림을 적용합니다.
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

        // 감속 시 앞쪽 차체가 숙여지는 느낌을 위해 바퀴가 상대적으로 위로 살짝 올라감
        targetY += -Mathf.Clamp(accelerationRatio, -1f, 1f) * diveAmount;

        float blend = 1f - Mathf.Exp(-Mathf.Max(0.1f, smoothSpeed) * dt);
        currentYOffset = Mathf.Lerp(currentYOffset, targetY, blend);

        transform.localPosition = initialLocalPosition + new Vector3(0f, currentYOffset, 0f);
    }
}
