using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class StunItem : MonoBehaviour
{
    [SerializeField] private float stunDuration = 2f;
    [Tooltip("체크하면 충돌 후 StunItem 오브젝트가 사라집니다.")]
    [SerializeField] private bool destroyOnTrigger = true;

    private void Reset()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        col.isTrigger = true;
    }

    private void Awake()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (!col.isTrigger)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null && !other.CompareTag("Player"))
        {
            return;
        }

        if (player != null)
        {
            player.Stun(stunDuration);
        }

        if (destroyOnTrigger)
        {
            Destroy(gameObject);
        }
    }
}
