using UnityEngine;

[CreateAssetMenu(fileName = "NewCarStatData", menuName = "Racing/Car Stat Data")]
public class CarStatData : ScriptableObject
{
    [Header("차량 기본 정보")]
    public string carName = "Balanced Car";
    public Color carColor = Color.green;
    public Vector3 carScale = new Vector3(0.45f, 0.9f, 1f);

    [Header("주행 스탯")]
    public float maxSpeed = 7f;          // 최고 속도
    public float turnSpeed = 160f;       // 회전 속도
    public float maxFuel = 120f;         // 초기 연료 게이지
    public float driftAbility = 1.0f;    // 드리프트 능력 (높을수록 코너 감속이 적고 민첩함)

    [Header("출발선 설정")]
    public float startOffset = 0f;       // 출발선 앞/뒤 위치 오프셋
}
