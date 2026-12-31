using System.Collections.Generic;
using UnityEngine;

namespace MiningGame.V3.Runtime
{
    // 모든 그래픽을 코드로 생성합니다. 외부 이미지가 필요 없고, Built-in / URP 모두에서 색이 그대로 나옵니다.
    public static class CaveArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Material _spriteMat;
        private static Material _glowMat;

        public static Material SpriteMaterial
        {
            get
            {
                if (_spriteMat == null) _spriteMat = new Material(Shader.Find("Sprites/Default"));
                return _spriteMat;
            }
        }

        public static Material GlowMaterial
        {
            get
            {
                if (_glowMat == null)
                {
                    _glowMat = new Material(Shader.Find("Sprites/Default"));
                    _glowMat.mainTexture = Glow().texture;
                }
                return _glowMat;
            }
        }

        public static SpriteRenderer Add(Transform parent, string name, Sprite sprite, Color color, int order, Vector3 pos, Vector2 scale, float angle = 0f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = SpriteMaterial;
            r.sprite = sprite;
            r.color = color;
            r.sortingOrder = order;
            return r;
        }

        private delegate Color PixelFunc(float u, float v);

        private static Sprite Make(string key, int w, int h, float ppu, Vector2 pivot, PixelFunc f, Vector4 border = default(Vector4))
        {
            Sprite cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels(px);
            tex.Apply();

            Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu, 0, SpriteMeshType.FullRect, border);
            s.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = s;
            return s;
        }

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        // 뾰족한 결정 기둥 (아래쪽이 기준점). 면마다 밝기를 다르게 줘서 보석처럼 보입니다.
        public static Sprite Crystal()
        {
            return Make("crystal", 64, 128, 128f, new Vector2(0.5f, 0.08f), (u, v) =>
            {
                float x = (u - 0.5f) * 2f;
                float half = v > 0.72f ? (1f - v) / 0.28f : Mathf.Lerp(0.6f, 1f, v / 0.72f);
                float edge = (half - Mathf.Abs(x)) * 32f;
                if (edge <= 0f) return Color.clear;
                float shade = x < -0.33f * half ? 0.72f : (x < 0.28f * half ? 1f : 0.52f);
                if (v > 0.72f) shade = x < 0f ? 1f : 0.78f;
                if (edge < 2.2f || Mathf.Abs(x + 0.33f * half) < 0.035f) shade = 1f;
                if (x > -0.2f && x < -0.07f && v > 0.2f && v < 0.66f) shade = 1f;
                return new Color(shade, shade, shade, Mathf.Clamp01(edge));
            });
        }

        // 울퉁불퉁한 바위
        public static Sprite Rock()
        {
            return Make("rock", 64, 64, 64f, Center, (u, v) =>
            {
                float x = u * 2f - 1f, y = v * 2f - 1f;
                float a = Mathf.Atan2(y, x);
                float radius = 0.82f + 0.09f * Mathf.Sin(a * 5f) + 0.06f * Mathf.Sin(a * 8f + 1.7f);
                float edge = (radius - Mathf.Sqrt(x * x + y * y)) * 30f;
                if (edge <= 0f) return Color.clear;
                float n = Mathf.PerlinNoise(u * 7f, v * 7f);
                float light = Mathf.Clamp01(0.62f + y * 0.28f - x * 0.14f + (n - 0.5f) * 0.6f);
                if (edge < 3f) light *= 0.55f;
                return new Color(light, light, light, Mathf.Clamp01(edge));
            });
        }

        // 부드러운 원형 빛
        public static Sprite Glow()
        {
            return Make("glow", 64, 64, 64f, Center, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), Center) * 2f;
                float a = Mathf.Clamp01(1f - d);
                return new Color(1f, 1f, 1f, a * a);
            });
        }

        // 네 갈래 반짝임
        public static Sprite Sparkle()
        {
            return Make("sparkle", 64, 64, 64f, Center, (u, v) =>
            {
                float x = Mathf.Abs(u * 2f - 1f), y = Mathf.Abs(v * 2f - 1f);
                float star = Mathf.Clamp01(1f - (Mathf.Sqrt(x) + Mathf.Sqrt(y)));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(star * 3f));
            });
        }

        // 종유석 (위에서 아래로 매달림, 뒤집으면 석순)
        public static Sprite Stalactite()
        {
            return Make("stalactite", 64, 128, 128f, new Vector2(0.5f, 1f), (u, v) =>
            {
                float x = (u - 0.5f) * 2f;
                float half = Mathf.Pow(v, 1.5f) * (0.9f + 0.1f * Mathf.Sin(v * 34f));
                float edge = (half - Mathf.Abs(x)) * 32f;
                if (edge <= 0f) return Color.clear;
                float light = 0.75f - x * 0.25f + (Mathf.PerlinNoise(u * 6f, v * 14f) - 0.5f) * 0.45f;
                return new Color(light, light, light, Mathf.Clamp01(edge));
            });
        }

        // 동굴 암벽 배경 (세로 10.6 유닛)
        public static Sprite Wall()
        {
            return Make("wall", 640, 270, 270f / 10.6f, Center, (u, v) =>
            {
                float big = Mathf.PerlinNoise(u * 11f + 3f, v * 5f + 7f);
                float mid = Mathf.PerlinNoise(u * 34f, v * 15f);
                float fine = Mathf.PerlinNoise(u * 140f, v * 60f);
                float crack = Mathf.Abs(Mathf.PerlinNoise(u * 19f + 40f, v * 9f + 11f) - 0.5f);

                Color c = Color.Lerp(new Color(0.07f, 0.045f, 0.075f), new Color(0.30f, 0.20f, 0.17f), big * 0.75f + mid * 0.35f - 0.08f);
                c *= 0.82f + fine * 0.36f;
                if (crack < 0.018f) c *= 0.5f;

                float dx = (u - 0.5f) * 1.7f, dy = v - 0.5f;
                c *= Mathf.Clamp01(1.3f - Mathf.Sqrt(dx * dx + dy * dy) * 1.05f);
                c.a = 1f;
                return c;
            });
        }

        // 9-슬라이스용 둥근 버튼
        public static Sprite RoundedButton()
        {
            return Make("button", 64, 64, 100f, Center, (u, v) =>
            {
                float px = u * 64f, py = v * 64f;
                float cx = Mathf.Clamp(px, 16f, 48f), cy = Mathf.Clamp(py, 16f, 48f);
                float edge = 16f - Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                if (edge <= 0f) return Color.clear;
                float light = Mathf.Lerp(0.6f, 1f, v);
                if (py < 9f) light *= 0.7f;
                if (edge < 3.5f) light = 1f;
                return new Color(light, light, light, Mathf.Clamp01(edge));
            }, new Vector4(22f, 22f, 22f, 22f));
        }
    }
}
