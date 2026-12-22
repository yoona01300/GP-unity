using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FruitItem2D : MonoBehaviour
{
    private void Awake()
    {
        // 과일이 물리적으로 밀리지 않고 통과하면서 닿았는지만 감지하도록 Trigger 활성화
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 플레이어 오브젝트와 닿았는지 확인 (태그가 Player이거나 PlayerMovement 컴포넌트를 가진 경우)
        if (other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null)
        {
            // 추후 점수 증가 로직을 여기에 추가할 수 있습니다.
            Destroy(gameObject);
        }
    }
}
