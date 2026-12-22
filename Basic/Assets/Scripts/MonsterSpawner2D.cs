using System.Collections;
using UnityEngine;

public class MonsterSpawner2D : MonoBehaviour
{
    [Header("몬스터 프리팹 설정 (4종류)")]
    public GameObject[] monsterPrefabs = new GameObject[4];

    [Header("스폰 주기 및 범위")]
    [SerializeField] private float spawnInterval = 5f;
    [SerializeField] private Vector2 spawnAreaMin = new Vector2(-10f, -10f);
    [SerializeField] private Vector2 spawnAreaMax = new Vector2(10f, 10f);

    [Header("빈자리 탐색 설정")]
    [SerializeField] private float checkRadius = 0.8f;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private int maxSpawnAttempts = 20;

    private void Start()
    {
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(spawnInterval);

        while (true)
        {
            yield return wait;
            TrySpawnMonster();
        }
    }

    private void TrySpawnMonster()
    {
        if (monsterPrefabs == null || monsterPrefabs.Length == 0) return;

        if (TryFindEmptyPosition(out Vector2 spawnPosition))
        {
            int randomIndex = Random.Range(0, monsterPrefabs.Length);
            GameObject selectedPrefab = monsterPrefabs[randomIndex];

            if (selectedPrefab != null)
            {
                Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);
            }
        }
    }

    private bool TryFindEmptyPosition(out Vector2 validPosition)
    {
        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            float randomX = Random.Range(spawnAreaMin.x, spawnAreaMax.x);
            float randomY = Random.Range(spawnAreaMin.y, spawnAreaMax.y);
            Vector2 candidatePos = new Vector2(randomX, randomY);

            Collider2D hit = Physics2D.OverlapCircle(candidatePos, checkRadius, obstacleLayer);
            if (hit == null)
            {
                validPosition = candidatePos;
                return true;
            }
        }

        validPosition = Vector2.zero;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector2 center = (spawnAreaMin + spawnAreaMax) * 0.5f;
        Vector2 size = spawnAreaMax - spawnAreaMin;
        Gizmos.DrawWireCube(center, size);
    }
}
