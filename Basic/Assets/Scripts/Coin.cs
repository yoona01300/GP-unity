using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class Coin : MonoBehaviour
{
    [SerializeField] private int coinValue = 1;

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
            player.AddCoin(coinValue);
        }

        Destroy(gameObject);
    }
}
