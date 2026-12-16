using UnityEngine;

public class CamerMove : MonoBehaviour
{
    [Header("추적 대상 설정")]
    [Tooltip("따라갈 플레이어의 Transform (비워두면 'Player' 태그를 자동으로 찾습니다)")]
    public Transform player;

    [Header("2D 카메라 위치 및 속도 설정")]
    [Tooltip("플레이어와의 거리 (2D 카메라는 Z값을 -10으로 유지해야 화면이 보입니다)")]
    public Vector3 offset = new Vector3(0f, 0f, -10f);

    [Tooltip("카메라가 따라가는 부드러움 정도")]
    public float smoothSpeed = 5f;

    void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }
    }

    void LateUpdate()
    {
        if (player == null) return;

        // 2D 평면(X, Y) 위치만 따라가고 Z축 깊이는 offset.z로 고정
        Vector3 desiredPosition = new Vector3(
            player.position.x + offset.x,
            player.position.y + offset.y,
            offset.z
        );

        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}
