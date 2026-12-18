using UnityEngine;

/// <summary>
/// 2D 연료통(Fuel) 및 드럼통(Drum) 트리거 획득 아이템 스크립트.
/// 오브젝트에 BoxCollider2D 또는 CircleCollider2D를 붙이고 Is Trigger를 체크해서 사용합니다.
/// </summary>
public class CollectibleItem : MonoBehaviour
{
    public enum ItemType
    {
        Fuel,
        Drum
    }

    [Header("아이템 설정")]
    [SerializeField] private ItemType itemType = ItemType.Fuel;

    [Tooltip("Fuel 타입일 때 회복할 연료량")]
    [SerializeField] private float fuelAmount = 30f;

    [Tooltip("Drum 타입일 때 추가로 회복할 연료량 (0이면 개수만 증가)")]
    [SerializeField] private float drumBonusFuel = 0f;

    [Tooltip("체크하면 획득 시 오브젝트를 삭제합니다. 해제하면 비활성화합니다.")]
    [SerializeField] private bool destroyOnCollect = true;

    private bool isCollected;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    public void Collect(Car car)
    {
        if (isCollected || car == null)
        {
            return;
        }

        isCollected = true;

        switch (itemType)
        {
            case ItemType.Fuel:
                car.CollectFuel(fuelAmount);
                break;

            case ItemType.Drum:
                car.CollectDrum(drumBonusFuel);
                break;
        }

        if (destroyOnCollect)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
