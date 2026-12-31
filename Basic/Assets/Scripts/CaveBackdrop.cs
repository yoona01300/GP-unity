using System.Collections.Generic;
using UnityEngine;

namespace MiningGame.V3.Runtime
{
    public class CaveBackdrop : MonoBehaviour
    {
        private struct Flicker { public SpriteRenderer r; public Vector3 scale; public float seed; public float alpha; }

        private readonly List<Flicker> _lights = new List<Flicker>();
        private readonly List<Transform> _dust = new List<Transform>();

        private void Start()
        {
            Camera cam = Camera.main;
            float h = cam != null ? cam.orthographicSize : 5.2f;
            float w = h * (cam != null ? cam.aspect : 16f / 9f);

            CaveArt.Add(transform, "Wall", CaveArt.Wall(), Color.white, -100, Vector3.zero, Vector2.one);

            // 벽 속에서 은은하게 빛나는 작은 수정
            Color[] tints = { new Color(0.2f, 0.6f, 1f), new Color(1f, 0.25f, 0.55f), new Color(0.6f, 0.3f, 1f), new Color(0.25f, 1f, 0.6f) };
            Vector2[] spots = { new Vector2(-0.93f, -0.72f), new Vector2(0.92f, 0.3f), new Vector2(-0.9f, 0.55f), new Vector2(0.55f, -0.86f), new Vector2(-0.42f, -0.9f) };
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 p = new Vector3(spots[i].x * w, spots[i].y * h, 0f);
                Color t = tints[i % tints.Length];
                AddLight(p, t, 2.6f, 0.28f, -90);
                for (int k = -1; k <= 1; k++)
                    CaveArt.Add(transform, "WallCrystal", CaveArt.Crystal(), t * 0.75f + new Color(0, 0, 0, 0.25f), -85,
                        p + new Vector3(k * 0.2f, 0f, 0f), new Vector2(0.45f, k == 0 ? 0.8f : 0.55f), -k * 32f);
            }

            // 천장의 종유석과 바닥의 석순
            for (float x = -w; x <= w + 0.5f; x += 0.75f)
            {
                Color rock = new Color(0.22f, 0.15f, 0.15f) * Random.Range(0.7f, 1.2f);
                rock.a = 1f;
                CaveArt.Add(transform, "Stalactite", CaveArt.Stalactite(), rock, -80,
                    new Vector3(x + Random.Range(-0.2f, 0.2f), h + 0.1f, 0f), new Vector2(Random.Range(1f, 1.9f), Random.Range(0.5f, 1.5f)));
                CaveArt.Add(transform, "Stalagmite", CaveArt.Stalactite(), rock, -80,
                    new Vector3(x + Random.Range(-0.2f, 0.2f), -h - 0.1f, 0f), new Vector2(Random.Range(1f, 1.9f), -Random.Range(0.4f, 1.1f)));
            }

            // 좌우 암벽
            for (float y = -h; y <= h; y += 0.8f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float s = Random.Range(1.1f, 1.9f);
                    CaveArt.Add(transform, "SideRock", CaveArt.Rock(), new Color(0.17f, 0.11f, 0.12f), -75,
                        new Vector3(side * (w + 0.15f), y, 0f), new Vector2(s, s), Random.Range(0f, 360f));
                }
            }

            // 횃불
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 p = new Vector3(side * (w - 1.1f), 1.6f, 0f);
                AddLight(p, new Color(1f, 0.52f, 0.15f), 6.5f, 0.32f, -70);
                CaveArt.Add(transform, "TorchStick", CaveArt.RoundedButton(), new Color(0.4f, 0.22f, 0.1f), -65, p + Vector3.down * 0.55f, new Vector2(0.28f, 1.4f));
                AddLight(p, new Color(1f, 0.4f, 0.05f), 1.2f, 0.95f, -60);
                AddLight(p + Vector3.down * 0.05f, new Color(1f, 0.95f, 0.55f), 0.6f, 1f, -59);
            }

            // 떠다니는 먼지
            for (int i = 0; i < 55; i++)
            {
                float s = Random.Range(0.04f, 0.11f);
                SpriteRenderer d = CaveArt.Add(transform, "Dust", CaveArt.Glow(), new Color(1f, 0.85f, 0.6f, Random.Range(0.25f, 0.6f)), -10,
                    new Vector3(Random.Range(-w, w), Random.Range(-h, h), 0f), new Vector2(s, s));
                _dust.Add(d.transform);
            }
        }

        private void AddLight(Vector3 pos, Color color, float size, float alpha, int order)
        {
            color.a = alpha;
            SpriteRenderer r = CaveArt.Add(transform, "Light", CaveArt.Glow(), color, order, pos, new Vector2(size, size));
            _lights.Add(new Flicker { r = r, scale = r.transform.localScale, seed = Random.value * 100f, alpha = alpha });
        }

        private void Update()
        {
            foreach (Flicker f in _lights)
            {
                float n = Mathf.PerlinNoise(f.seed, Time.unscaledTime * 3.5f);
                f.r.transform.localScale = f.scale * (0.9f + n * 0.2f);
                Color c = f.r.color;
                c.a = f.alpha * (0.8f + n * 0.35f);
                f.r.color = c;
            }

            for (int i = 0; i < _dust.Count; i++)
            {
                Vector3 p = _dust[i].localPosition;
                p.y += (0.08f + (i % 5) * 0.025f) * Time.unscaledDeltaTime;
                p.x += Mathf.Sin(Time.unscaledTime * 0.6f + i) * 0.08f * Time.unscaledDeltaTime;
                if (p.y > 5.4f) p.y = -5.4f;
                _dust[i].localPosition = p;
            }
        }
    }
}
