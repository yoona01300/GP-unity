using System.Collections.Generic;
using UnityEngine;

namespace NightFishing
{
    // 밤바다 배경: 하늘, 달, 별, 섬, 등대, 파도, 달빛 반사, 반딧불
    public class NFSea
    {
        private readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        private readonly List<Transform> _waves = new List<Transform>();
        private readonly List<Vector3> _waveHome = new List<Vector3>();
        private readonly List<Transform> _flies = new List<Transform>();
        private readonly List<Vector3> _flyHome = new List<Vector3>();
        private Transform _beam;
        private SpriteRenderer _shooting;

        public NFSea(Transform parent)
        {
            Transform t = NFArt.Group(parent, "NightSea");
            var sq = NFArt.Square; var ci = NFArt.Circle; var tri = NFArt.Triangle;

            for (int i = 0; i < 24; i++) // 하늘 그라데이션
            {
                float k = i / 23f;
                NFArt.Block(t, sq, Color.Lerp(NFArt.Hex("2B4C7E"), NFArt.Hex("050A1F"), k), 0, -0.4f + i * 0.26f, 22, 0.28f, -100);
            }
            for (int i = 0; i < 90; i++)
            {
                float s = Random.Range(0.025f, 0.07f);
                _stars.Add(NFArt.Block(t, ci, NFArt.Hex("FFF6D8"), Random.Range(-10f, 10f), Random.Range(1f, 5.4f), s, s, -95));
            }
            _shooting = NFArt.Block(t, sq, Color.clear, 0, 4, 1.2f, 0.025f, -94, 22);

            NFArt.Block(t, NFArt.Glow, NFArt.Hex("BFD9FF", 0.45f), 5.8f, 3.2f, 5, 5, -93);
            NFArt.Block(t, ci, NFArt.Hex("FFF8DC"), 5.8f, 3.2f, 1.4f, 1.4f, -92);
            NFArt.Block(t, ci, NFArt.Hex("E8DFC0"), 5.5f, 3.4f, 0.3f, 0.3f, -91);
            NFArt.Block(t, ci, NFArt.Hex("E8DFC0"), 6.1f, 2.95f, 0.22f, 0.22f, -91);

            Color island = NFArt.Hex("0B1733");
            NFArt.Block(t, tri, island, -6.5f, 0.1f, 6, 2, -90);
            NFArt.Block(t, tri, island, -3.8f, -0.1f, 4, 1.4f, -90);
            NFArt.Block(t, tri, island, 8, -0.15f, 4.5f, 1.3f, -90);

            // 등대
            NFArt.Block(t, sq, NFArt.Hex("C9CFE0"), 7.6f, 0.55f, 0.28f, 1f, -88);
            NFArt.Block(t, sq, NFArt.Hex("B8434E"), 7.6f, 0.55f, 0.29f, 0.2f, -87);
            NFArt.Block(t, sq, NFArt.Hex("FFE58A"), 7.6f, 1.15f, 0.25f, 0.2f, -87);
            NFArt.Block(t, tri, NFArt.Hex("B8434E"), 7.6f, 1.38f, 0.4f, 0.28f, -87);
            _beam = NFArt.Group(t, "Beam", 7.6f, 1.15f);
            NFArt.Block(_beam, NFArt.Glow, NFArt.Hex("FFE58A", 0.3f), -1.6f, 0, 3.4f, 0.5f, -86);

            for (int i = 0; i < 20; i++) // 바다
                NFArt.Block(t, sq, Color.Lerp(NFArt.Hex("183A63"), NFArt.Hex("040B1C"), i / 19f), 0, -0.65f - i * 0.26f, 22, 0.28f, -80);

            for (int i = 0; i < 90; i++) // 파도
            {
                float y = Random.Range(-5.2f, -0.65f);
                Vector3 p = new Vector3(Random.Range(-10f, 10f), y, 0);
                var w = NFArt.Block(t, ci, NFArt.Hex("6FA8DC", Random.Range(0.12f, 0.35f)), p.x, p.y, Random.Range(0.3f, 1.1f), 0.04f, -75);
                _waves.Add(w.transform); _waveHome.Add(p);
            }
            for (int i = 0; i < 18; i++) // 달빛 반사
            {
                Vector3 p = new Vector3(5.8f + Random.Range(-0.3f, 0.3f), -0.65f - i * 0.25f, 0);
                var w = NFArt.Block(t, ci, NFArt.Hex("FFF3C4", 0.65f - i * 0.028f), p.x, p.y, 0.4f + i * 0.07f, 0.065f, -74);
                _waves.Add(w.transform); _waveHome.Add(p);
            }
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = new Vector3(Random.Range(-9.5f, 9.5f), Random.Range(-2f, 2f), 0);
                var f = NFArt.Block(t, NFArt.Glow, NFArt.Hex("D8FF8A", 0.8f), p.x, p.y, 0.18f, 0.18f, 40);
                _flies.Add(f.transform); _flyHome.Add(p);
            }
        }

        public void Tick(float time)
        {
            for (int i = 0; i < _stars.Count; i++)
            {
                Color c = _stars[i].color;
                c.a = 0.55f + 0.45f * Mathf.Sin(time * (0.6f + i % 5 * 0.3f) + i);
                _stars[i].color = c;
            }
            for (int i = 0; i < _waves.Count; i++)
                _waves[i].localPosition = _waveHome[i] + new Vector3(Mathf.Sin(time * 0.6f + i * 0.7f) * 0.25f, Mathf.Sin(time * 1.1f + i) * 0.03f, 0);
            for (int i = 0; i < _flies.Count; i++)
                _flies[i].localPosition = _flyHome[i] + new Vector3(Mathf.Sin(time * 0.35f + i * 2) * 0.6f, Mathf.Sin(time * 0.5f + i) * 0.35f, 0);
            _beam.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 0.4f) * 18f);

            float s = time % 9f; // 9초마다 별똥별
            _shooting.transform.localPosition = new Vector3(3f - s * 7f, 5f - s * 2.8f, 0);
            _shooting.color = new Color(1, 1, 1, s < 1f ? Mathf.Sin(s * Mathf.PI) : 0f);
        }
    }
}
