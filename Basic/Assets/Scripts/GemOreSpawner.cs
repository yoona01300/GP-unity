using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiningGame.V3.Runtime
{
    public class GemOreSpawner : MonoBehaviour
    {
        [Header("Gem Cluster Config")]
        public Vector2 areaSize = new Vector2(12.6f, 6.4f);
        public int targetGemCount = 30;
        public int blocksPerGem = 30;
        public float respawnDelay = 0.35f;

        private const int Columns = 6;
        private const int Rows = 5;

        private readonly List<GemOreNode> _activeGems = new List<GemOreNode>();
        private float _respawnTimer;

        private void Start()
        {
            for (int i = 0; i < targetGemCount; i++)
                SpawnGemCluster();
        }

        private void Update()
        {
            if (_activeGems.Count >= targetGemCount) return;

            _respawnTimer += Time.deltaTime;
            if (_respawnTimer >= respawnDelay)
            {
                _respawnTimer = 0f;
                SpawnGemCluster();
            }
        }

        public void NotifyGemDestroyed(GemOreNode gem)
        {
            _activeGems.Remove(gem);
        }

        // 보석끼리 겹치지 않도록 비어 있는 칸을 고릅니다.
        private int PickFreeCell()
        {
            List<int> free = new List<int>();
            for (int i = 0; i < Columns * Rows; i++)
                if (!_activeGems.Exists(g => g.Cell == i)) free.Add(i);
            return free.Count > 0 ? free[Random.Range(0, free.Count)] : Random.Range(0, Columns * Rows);
        }

        private void SpawnGemCluster()
        {
            float roll = Random.value;
            string gemName; int hp; int gold; Color color;
            if (roll < 0.34f) { gemName = "Sapphire"; hp = 2; gold = 15; color = new Color(0.16f, 0.50f, 1.0f); }
            else if (roll < 0.56f) { gemName = "Emerald"; hp = 3; gold = 22; color = new Color(0.10f, 0.92f, 0.45f); }
            else if (roll < 0.76f) { gemName = "Ruby"; hp = 4; gold = 35; color = new Color(1.0f, 0.14f, 0.28f); }
            else if (roll < 0.88f) { gemName = "Amethyst"; hp = 5; gold = 50; color = new Color(0.70f, 0.28f, 1.0f); }
            else if (roll < 0.95f) { gemName = "Topaz"; hp = 5; gold = 60; color = new Color(1.0f, 0.72f, 0.08f); }
            else { gemName = "Diamond"; hp = 6; gold = 75; color = new Color(0.72f, 0.98f, 1.0f); }

            int cell = PickFreeCell();
            float cw = areaSize.x / Columns, ch = areaSize.y / Rows;
            float x = -areaSize.x * 0.5f + cw * (cell % Columns + 0.5f) + Random.Range(-0.3f, 0.3f);
            float y = -areaSize.y * 0.5f + ch * (cell / Columns + 0.5f) + Random.Range(-0.12f, 0.12f);

            GameObject cluster = new GameObject("GemCluster_" + gemName);
            cluster.transform.SetParent(transform, false);
            cluster.transform.localPosition = new Vector3(x, y, 0f);
            cluster.AddComponent<SortingGroup>();
            Transform t = cluster.transform;

            Color haloColor = color; haloColor.a = 0.34f;
            SpriteRenderer halo = CaveArt.Add(t, "Halo", CaveArt.Glow(), haloColor, 0, Vector3.zero, new Vector2(1.9f, 1.6f));

            // 보석 하나 = 바위 조각 + 결정 조각, 총 blocksPerGem개
            int count = Mathf.Max(8, blocksPerGem);
            int rocks = count / 3;
            int shards = count - rocks;

            for (int i = 0; i < shards; i++)
            {
                float u = Random.Range(-1f, 1f);
                bool main = i >= shards - 3; // 마지막 3개는 앞쪽의 큰 결정
                float angle = main ? (shards - 2 - i) * 30f + Random.Range(-7f, 7f) : -u * 70f + Random.Range(-12f, 12f);
                float height = main ? (i == shards - 2 ? 0.82f : 0.62f) : Random.Range(0.25f, 0.55f) * (1.15f - Mathf.Abs(u) * 0.4f);
                float width = height * (main ? 0.9f : 0.75f);
                Color c = Color.Lerp(color, main ? Color.white : Color.black, Random.Range(0f, main ? 0.18f : 0.38f));
                c.a = 1f;
                Vector3 pos = new Vector3(main ? (i - (shards - 2)) * 0.15f : u * 0.34f, -0.24f, 0f);
                CaveArt.Add(t, "Crystal", CaveArt.Crystal(), c, 1 + i, pos, new Vector2(width, height), angle);
            }

            for (int i = 0; i < rocks; i++)
            {
                float s = Random.Range(0.2f, 0.36f);
                Color stone = Color.Lerp(new Color(0.42f, 0.32f, 0.29f), color, 0.12f);
                Vector3 pos = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.36f, -0.22f), 0f);
                CaveArt.Add(t, "Rock", CaveArt.Rock(), stone, 1 + shards + i, pos, new Vector2(s, s * 0.8f), Random.Range(-30f, 30f));
            }

            SpriteRenderer sparkle = CaveArt.Add(t, "Sparkle", CaveArt.Sparkle(), Color.white, 2 + count,
                new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0f, 0.3f), 0f), Vector2.zero);

            BoxCollider box = cluster.AddComponent<BoxCollider>();
            box.size = new Vector3(0.9f, 0.85f, 0.8f);

            GemOreNode node = cluster.AddComponent<GemOreNode>();
            node.Cell = cell;
            node.Initialize(this, gemName, hp, gold, color, halo, sparkle);
            _activeGems.Add(node);
        }
    }
}
