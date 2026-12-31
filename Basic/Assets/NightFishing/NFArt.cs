using System.Collections.Generic;
using UnityEngine;

namespace NightFishing
{
    // 모든 그림은 기본 블럭(사각형, 원, 삼각형)을 조합해서 만듭니다.
    public static class NFArt
    {
        private static Sprite _square, _circle, _triangle, _glow;
        private static Material _mat;
        public static Material Mat => _mat != null ? _mat : (_mat = new Material(Shader.Find("Sprites/Default")));

        public static Sprite Square => _square != null ? _square : (_square = Make(8, (u, v) => 1f));
        public static Sprite Circle => _circle != null ? _circle : (_circle = Make(128, (u, v) =>
            Mathf.Clamp01((0.5f - Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f)) * 128f)));
        public static Sprite Triangle => _triangle != null ? _triangle : (_triangle = Make(128, (u, v) =>
            Mathf.Clamp01(((1f - v) * 0.5f - Mathf.Abs(u - 0.5f)) * 128f)));
        public static Sprite Glow => _glow != null ? _glow : (_glow = Make(64, (u, v) =>
        {
            float a = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f) * 2f);
            return a * a;
        }));

        private delegate float AlphaFunc(float u, float v);

        private static Sprite Make(int size, AlphaFunc f)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    t.SetPixel(x, y, new Color(1, 1, 1, f((x + 0.5f) / size, (y + 0.5f) / size)));
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }

        public static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            c.a = a;
            return c;
        }

        public static Transform Group(Transform parent, string name, float x = 0, float y = 0)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, 0);
            return t;
        }

        public static SpriteRenderer Block(Transform parent, Sprite s, Color c, float x, float y, float w, float h, int order, float angle = 0)
        {
            Transform t = Group(parent, "Block", x, y);
            t.localScale = new Vector3(w, h, 1);
            t.localRotation = Quaternion.Euler(0, 0, angle);
            SpriteRenderer r = t.gameObject.AddComponent<SpriteRenderer>();
            r.sharedMaterial = Mat;
            r.sprite = s;
            r.color = c;
            r.sortingOrder = order;
            return r;
        }

        // ───────── 타이틀 글자 그림: "밤낚시" 를 작은 블럭 200개 이상으로 그립니다 ─────────
        private static readonly float[][] Letters =
        {
            // 밤 (선 하나 = x1,y1,x2,y2)
            new float[] { 1,9,1,5,  5,9,5,5,  1,7,5,7,  1,5,5,5,  7.5f,10,7.5f,4.5f,  7.5f,7,9.3f,7,
                          2,3.3f,8,3.3f,  2,0,8,0,  2,3.3f,2,0,  8,3.3f,8,0 },
            // 낚
            new float[] { 1,9.3f,1,5.3f,  1,5.3f,5,5.3f,  7,10,7,4.5f,  7,7.3f,9,7.3f,
                          1,3.3f,4,3.3f,  4,3.3f,4,0,  6,3.3f,9,3.3f,  9,3.3f,9,0 },
            // 시
            new float[] { 3.5f,9.3f,3.5f,7,  3.5f,7,0.5f,1,  3.5f,7,6.5f,1,  8.5f,10,8.5f,0 }
        };

        public static List<Transform> Title(Transform parent, float y)
        {
            List<Transform> blocks = new List<Transform>();
            Transform root = Group(parent, "TitleLogo", 0, y);
            const float unit = 0.22f;
            for (int i = 0; i < Letters.Length; i++)
            {
                float left = (i - 1) * 2.8f - 1.1f;
                float[] s = Letters[i];
                for (int k = 0; k < s.Length; k += 4)
                {
                    Vector2 a = new Vector2(s[k], s[k + 1]) * unit, b = new Vector2(s[k + 2], s[k + 3]) * unit;
                    int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.15f);
                    for (int j = 0; j <= n; j++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, (float)j / n);
                        Color c = Color.Lerp(Hex("3FA9F5"), Hex("F4FDFF"), p.y / 2.2f);
                        Block(root, Square, Hex("081630"), left + p.x + 0.07f, p.y - 0.08f, 0.24f, 0.24f, 60);
                        blocks.Add(Block(root, Square, c, left + p.x, p.y, 0.2f, 0.2f, 61).transform);
                    }
                }
            }
            return blocks;
        }

        // ───────── 작은 물고기 ─────────
        public static Transform Fish(Transform parent, NFFish f, int order)
        {
            Transform t = Group(parent, "Fish");
            Color dark = Color.Lerp(f.color, Color.black, 0.35f);
            Block(t, Triangle, dark, -0.55f, 0, 0.5f, 0.4f, order, -90);
            Block(t, Triangle, dark, 0, 0.24f, 0.4f, 0.25f, order);
            Block(t, Circle, f.color, 0, 0, 1f, 0.5f, order + 1);
            Block(t, Circle, Color.Lerp(f.color, Color.white, 0.55f), 0.03f, -0.1f, 0.75f, 0.22f, order + 2);
            Block(t, Circle, Color.white, 0.3f, 0.07f, 0.14f, 0.14f, order + 3);
            Block(t, Circle, Color.black, 0.32f, 0.07f, 0.07f, 0.07f, order + 4);
            for (int i = 0; i < 3; i++)
                Block(t, Circle, dark, -0.25f + i * 0.17f, 0.06f, 0.07f, 0.07f, order + 3);
            t.localScale = Vector3.one * f.size;
            return t;
        }

        // ───────── 업그레이드에 따라 모양이 바뀌는 장비 ─────────
        private static readonly string[] RodMain = { "8B5A2B", "8D9299", "B8C7D9", "FFC93C", "7DE3FF" };
        private static readonly string[] RodSub = { "5C3A1A", "565C66", "5F7290", "B37A00", "C9A6FF" };

        // 끝부분이 휘어질 수 있는 5마디 낚싯대. tip 은 낚싯줄이 연결되는 지점입니다.
        public static Transform[] Rod(Transform parent, int lv, int order, out Transform tip)
        {
            Transform[] seg = new Transform[5];
            Color main = Hex(RodMain[lv]), sub = Hex(RodSub[lv]);
            Transform p = parent;
            const float len = 0.6f;
            for (int i = 0; i < seg.Length; i++)
            {
                seg[i] = Group(p, "RodSeg", i == 0 ? 0 : len, 0);
                float th = 0.13f - i * 0.018f;
                Block(seg[i], Square, main, len / 2, 0, len, th, order);
                Block(seg[i], Square, sub, len - 0.04f, 0, 0.08f, th + 0.05f, order + 1);
                if (lv == 0) Block(seg[i], Circle, sub, 0.25f, 0, 0.09f, th, order + 1);                       // 나무 옹이
                if (lv == 1) Block(seg[i], Square, sub, 0.3f, 0.02f, 0.13f, th * 0.8f, order + 1, 30);          // 돌 조각
                if (lv == 2) Block(seg[i], Square, Color.white, 0.3f, th * 0.25f, len * 0.8f, 0.02f, order + 2); // 금속 광택
                if (lv == 3) Block(seg[i], Square, Hex("FFF3B0"), 0.3f, 0, 0.13f, 0.13f, order + 2, 45);        // 황금 장식
                if (lv == 4) Block(seg[i], Glow, Hex("9EEBFF", 0.6f), 0.3f, 0, 0.9f, 0.6f, order - 1);          // 달빛 오라
                p = seg[i];
            }
            Block(seg[0], Square, sub, 0.12f, 0, 0.35f, 0.18f, order + 2);        // 손잡이
            Block(seg[0], Circle, Hex("2B2F3A"), 0.38f, -0.15f, 0.24f, 0.24f, order + 2); // 릴
            Block(seg[0], Circle, main, 0.38f, -0.15f, 0.11f, 0.11f, order + 3);
            tip = Group(seg[4], "Tip", len, 0);
            return seg;
        }

        public static Transform Bait(Transform parent, int lv, int order)
        {
            Transform t = Group(parent, "Bait");
            if (lv == 0)
            {
                Block(t, Circle, Hex("C9A06A"), 0, 0, 0.4f, 0.36f, order);
                Block(t, Circle, Hex("E8C999"), -0.06f, 0.06f, 0.14f, 0.12f, order + 1);
            }
            else if (lv == 1)
                for (int i = 0; i < 7; i++)
                    Block(t, Circle, Hex(i % 2 == 0 ? "E2717F" : "C9505F"), -0.3f + i * 0.1f, Mathf.Sin(i * 1.3f) * 0.09f, 0.17f, 0.17f, order + i);
            else if (lv == 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = (20 + i * 38) * Mathf.Deg2Rad;
                    Block(t, Circle, Hex("FF8A65"), Mathf.Cos(a) * 0.2f, Mathf.Sin(a) * 0.2f, 0.22f - i * 0.02f, 0.22f - i * 0.02f, order);
                }
                Block(t, Circle, Color.black, 0.2f, 0.08f, 0.05f, 0.05f, order + 1);
                Block(t, Square, Hex("FFC1A6"), 0.32f, 0.16f, 0.3f, 0.025f, order + 1, 30);
            }
            else if (lv == 3)
            {
                Block(t, Circle, Hex("35D07F"), 0, 0, 0.55f, 0.25f, order);
                Block(t, Square, Hex("FFE14D"), 0, 0, 0.1f, 0.22f, order + 1);
                Block(t, Triangle, Hex("FF4D6D"), -0.34f, 0, 0.24f, 0.2f, order, -90);
                Block(t, Circle, Color.white, 0.16f, 0.03f, 0.09f, 0.09f, order + 2);
                Block(t, Square, Hex("D9E2EC"), 0.05f, -0.2f, 0.04f, 0.18f, order);
                Block(t, Square, Hex("D9E2EC"), 0.1f, -0.28f, 0.13f, 0.04f, order);
            }
            else
            {
                Block(t, Glow, Hex("FFF2A8", 0.8f), 0, 0, 1.1f, 1.1f, order);
                for (int i = 0; i < 4; i++)
                    Block(t, Triangle, Hex("FFF2A8"), Mathf.Sin(i * Mathf.PI / 2) * 0.17f, Mathf.Cos(i * Mathf.PI / 2) * 0.17f, 0.17f, 0.28f, order + 1, -i * 90);
                Block(t, Circle, Color.white, 0, 0, 0.22f, 0.22f, order + 2);
            }
            return t;
        }

        public static Transform Bobber(Transform parent, int lv, int order)
        {
            string[] top = { "D9534F", "F4F1EA", "8FE8FF", "2D2F3A", "C8FF6A" };
            string[] bottom = { "C9A06A", "FF8C42", "4FB8E8", "FF3355", "FFF2A8" };
            Transform t = Group(parent, "Bobber");
            Block(t, Circle, Hex(bottom[lv]), 0, -0.05f, 0.22f, 0.22f, order);
            Block(t, Circle, Hex(top[lv]), 0, 0.08f, 0.2f, 0.2f, order + 1);
            Block(t, Square, Color.white, 0, 0.24f, 0.035f, 0.2f, order);
            if (lv == 1) Block(t, Triangle, Hex("FF8C42"), 0.05f, 0.4f, 0.14f, 0.24f, order + 2, -20);
            if (lv >= 2) Block(t, Glow, Hex(top[lv == 3 ? 0 : lv], 0.6f), 0, 0.2f, 0.8f, 0.8f, order + 2);
            return t;
        }

        public static Transform Container(Transform parent, int lv, int order)
        {
            string[] body = { "7A8088", "8B5A2B", "3E6B5A", "2F80C9", "9B5A24" };
            Transform t = Group(parent, "Container");
            Block(t, Square, Hex(body[lv]), 0, 0, 0.7f, 0.55f, order);
            Block(t, Square, Hex("20232B"), 0, 0.29f, 0.78f, 0.08f, order + 1);
            if (lv == 0) Block(t, Circle, Hex("A8623A"), 0.15f, -0.08f, 0.18f, 0.14f, order + 1);
            if (lv == 1) for (int i = -1; i <= 1; i += 2) Block(t, Square, Hex("3A2816"), 0, i * 0.14f, 0.74f, 0.06f, order + 2);
            if (lv == 2) for (int i = -2; i <= 2; i++)
            {
                Block(t, Square, Hex("BFE3C9"), i * 0.14f, 0, 0.025f, 0.55f, order + 2);
                Block(t, Square, Hex("BFE3C9"), 0, i * 0.11f, 0.7f, 0.025f, order + 2);
            }
            if (lv == 3) Block(t, Square, Color.white, 0, 0.1f, 0.7f, 0.16f, order + 2);
            if (lv == 4)
            {
                Block(t, Circle, Hex("B86F2E"), 0, 0.3f, 0.72f, 0.34f, order);
                Block(t, Square, Hex("FFD24A"), 0, 0.02f, 0.12f, 0.6f, order + 2);
                Block(t, Glow, Hex("FFD24A", 0.5f), 0, 0.2f, 1.3f, 1f, order + 3);
            }
            return t;
        }
    }
}
