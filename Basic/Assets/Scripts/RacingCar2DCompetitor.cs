using UnityEngine;
using UnityEngine.InputSystem;

public class RacingCar2DCompetitor : MonoBehaviour
{
    [Header("조작 및 데이터 설정")]
    public bool isPlayer = false;
    public CarStatData carData;
    public SplineTrack2D splineTrack;
    public float laneOffset = 0f;       // 트랙 중심선 기준 좌/우 레인 간격

    [Header("실시간 차량 스탯")]
    public float currentSpeed;
    public float maxSpeed;
    public float turnSpeed;
    public float fuelGauge;
    public float driftAbility;

    [Header("결승선 및 랩 판정 (내적/외적 활용)")]
    public Transform finishLine;
    public int targetLaps = 3;
    public int currentLap = 0;
    public bool isFinished = false;
    public float finishTime = 0f;

    [Header("디버그 (내적/외적 실시간 수치)")]
    public float debugDotAlign;         // 진행 방향 정렬도 (내적)
    public float debugCrossSteer;       // 조향 방향 (외적)

    private float previousFinishDot = 0f;
    private float elapsedTime = 0f;
    private InputAction moveAction;

    void Start()
    {
        float startOffset = 0f;
        Color carColor = Color.white;
        Vector3 carScale = new Vector3(0.45f, 0.9f, 1f);

        if (carData != null)
        {
            gameObject.name = (isPlayer ? "[Player] " : "[AI] ") + carData.carName;
            maxSpeed = carData.maxSpeed;
            turnSpeed = carData.turnSpeed;
            fuelGauge = carData.maxFuel;
            driftAbility = carData.driftAbility;
            startOffset = carData.startOffset;
            carColor = carData.carColor;
            carScale = carData.carScale;
        }
        else
        {
            maxSpeed = 7f;
            turnSpeed = 160f;
            fuelGauge = 120f;
            driftAbility = 1.0f;
        }

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = carColor;
        transform.localScale = carScale;

        // 출발선 앞/뒤 오프셋 적용
        transform.position += transform.up * startOffset;
        currentSpeed = 0f;

        // 결승선 초기 내적 부호 기록
        if (finishLine != null)
        {
            Vector3 toCar = (transform.position - finishLine.position).normalized;
            previousFinishDot = Vector3.Dot(finishLine.up, toCar);
        }

        // New Input System 코드 기반 액션 바인딩
        if (isPlayer)
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/s")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/a")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/d")
                .With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");
            moveAction.Enable();
        }
    }

    void Update()
    {
        if (splineTrack == null || splineTrack.sampledPoints.Count < 3) return;

        if (isFinished)
        {
            currentSpeed = Mathf.Lerp(currentSpeed, 0f, Time.deltaTime * 2f);
            transform.position += transform.up * currentSpeed * Time.deltaTime;
            return;
        }

        elapsedTime += Time.deltaTime;

        if (fuelGauge <= 0f)
        {
            fuelGauge = 0f;
            currentSpeed = Mathf.Lerp(currentSpeed, 0f, Time.deltaTime * 2f);
            transform.position += transform.up * currentSpeed * Time.deltaTime;
            return;
        }

        // 1. 스플라인 상에서 가장 가까운 지점 및 접선 방향 탐색
        int closestIdx = splineTrack.GetClosestPointIndex(transform.position);
        Vector3 tangentDir = splineTrack.GetTangentAtIndex(closestIdx);

        // [벡터 내적 (Dot Product)] 차량 정면(transform.up)과 스플라인 진행 방향(tangentDir)의 일치도
        debugDotAlign = Vector3.Dot(transform.up, tangentDir);

        float throttleInput = 0f;
        float steerInput = 0f;

        if (isPlayer && moveAction != null)
        {
            // [New Input System] 사용자 직접 조종
            Vector2 input = moveAction.ReadValue<Vector2>();
            throttleInput = input.y;
            steerInput = -input.x;
        }
        else
        {
            // [AI 시뮬레이션] 스플라인 전방 목표 지점 + 레인 오프셋 계산
            int lookAheadIdx = (closestIdx + 12) % splineTrack.sampledPoints.Count;
            Vector3 aheadCenter = splineTrack.sampledPoints[lookAheadIdx];
            Vector3 aheadTangent = splineTrack.GetTangentAtIndex(lookAheadIdx);
            Vector3 aheadRight = new Vector3(aheadTangent.y, -aheadTangent.x, 0f);

            Vector3 targetPoint = aheadCenter + aheadRight * laneOffset;
            Vector3 toTarget = (targetPoint - transform.position).normalized;

            // [벡터 외적 (Cross Product)] Z축 부호로 목표 지점이 차량의 왼쪽(+)인지 오른쪽(-)인지 계산
            Vector3 cross = Vector3.Cross(transform.up, toTarget);
            debugCrossSteer = cross.z;

            steerInput = Mathf.Clamp(cross.z * 4.0f, -1f, 1f);
            throttleInput = 1f;
        }

        // 2. 드리프트 및 트랙 이탈(오프로드) 감속 계산
        float distFromCenter = Vector3.Distance(transform.position, splineTrack.sampledPoints[closestIdx]);
        bool isOffRoad = distFromCenter > (splineTrack.roadWidth * 0.55f);

        float driftFactor = Mathf.Clamp01(1f - debugDotAlign);
        float cornerPenalty = Mathf.Lerp(1f, Mathf.Clamp(1f - (0.4f / driftAbility), 0.45f, 0.95f), driftFactor * 2f);
        float offRoadPenalty = isOffRoad ? 0.65f : 1.0f;

        float targetSpeed = throttleInput * maxSpeed * cornerPenalty * offRoadPenalty;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, Time.deltaTime * 5f);

        // 3. 회전 및 이동
        if (Mathf.Abs(currentSpeed) > 0.05f)
        {
            float reverseSign = currentSpeed >= 0 ? 1f : -1f;
            transform.Rotate(0f, 0f, steerInput * turnSpeed * reverseSign * Time.deltaTime);
        }
        transform.position += transform.up * currentSpeed * Time.deltaTime;

        // 4. 연료 소모
        float fuelConsumption = (Mathf.Abs(currentSpeed) / maxSpeed) * 1.8f * Time.deltaTime;
        fuelGauge -= fuelConsumption;

        // 5. [벡터 내적 (Dot Product)] 결승선 통과 판정
        if (finishLine != null)
        {
            Vector3 toCar = transform.position - finishLine.position;
            float currentFinishDot = Vector3.Dot(finishLine.up, toCar);
            float distToFinish = toCar.magnitude;

            if (distToFinish < (splineTrack.roadWidth * 0.8f) && previousFinishDot < 0f && currentFinishDot >= 0f)
            {
                currentLap++;
                Debug.Log($"{gameObject.name} - {currentLap} / {targetLaps} 랩 통과! ({elapsedTime:F2}초)");

                if (currentLap >= targetLaps)
                {
                    isFinished = true;
                    finishTime = elapsedTime;
                    Debug.Log($"★ {gameObject.name} 최종 완주! 기록: {finishTime:F2}초 ★");
                }
            }
            previousFinishDot = currentFinishDot;
        }
    }
}
