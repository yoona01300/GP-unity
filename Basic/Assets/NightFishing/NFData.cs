using System;
using UnityEngine;

namespace NightFishing
{
    [Serializable]
    public class NFSave
    {
        public int gold;
        public int[] levels = new int[4];   // 0 낚싯대, 1 미끼, 2 찌, 3 어망
        public int lastGold, lastCount, lastBestPrice;
        public string lastBest = "";
        public float volume = 0.7f;
    }

    public class NFFish
    {
        public string name; public int price; public float weight; public float size; public Color color;
        public NFFish(string n, int p, float w, float s, Color c) { name = n; price = p; weight = w; size = s; color = c; }
    }

    public static class NFData
    {
        public const int Rod = 0, Bait = 1, Float = 2, Net = 3, MaxLevel = 4;
        public static readonly string[] Categories = { "낚싯대", "미끼", "찌", "어망" };
        public static readonly string[][] Items =
        {
            new[] { "나무 낚싯대", "돌 낚싯대", "철 낚싯대", "황금 낚싯대", "달빛 낚싯대" },
            new[] { "떡밥", "지렁이", "새우", "루어", "별빛 미끼" },
            new[] { "코르크 찌", "깃털 찌", "유리 찌", "전자 찌", "반딧불 찌" },
            new[] { "낡은 양동이", "나무 통", "어망", "아이스박스", "보물 상자" }
        };
        public static readonly int[] Costs = { 120, 350, 800, 1800 };

        // 뒤에 있을수록 희귀한 물고기
        public static readonly NFFish[] Fish =
        {
            new NFFish("전갱이", 10, 40, 0.7f, new Color(0.60f, 0.75f, 0.80f)),
            new NFFish("고등어", 18, 30, 0.85f, new Color(0.25f, 0.55f, 0.75f)),
            new NFFish("우럭", 30, 18, 0.9f, new Color(0.45f, 0.38f, 0.32f)),
            new NFFish("참돔", 60, 9, 1.1f, new Color(1.00f, 0.45f, 0.45f)),
            new NFFish("갈치", 95, 5, 1.4f, new Color(0.85f, 0.92f, 1.00f)),
            new NFFish("황금 잉어", 200, 2, 1.2f, new Color(1.00f, 0.80f, 0.20f)),
            new NFFish("달빛 고래", 500, 0.6f, 1.8f, new Color(0.55f, 0.85f, 1.00f))
        };

        private const string Key = "NightFishing_Save";

        public static NFSave Load()
        {
            NFSave s = PlayerPrefs.HasKey(Key) ? JsonUtility.FromJson<NFSave>(PlayerPrefs.GetString(Key)) : null;
            if (s == null) s = new NFSave();
            if (s.levels == null || s.levels.Length != 4) s.levels = new int[4];
            return s;
        }

        public static void Save(NFSave s)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }

        public static float ReelTime(int rod) => 3.2f - rod * 0.5f;
        public static float MaxWait(int flo) => 5.5f - flo * 0.8f;
        public static float BiteWindow(int flo) => 1.3f + flo * 0.25f;
        public static float PriceBonus(int net) => 1f + net * 0.15f;

        public static string Effect(int cat, int lv)
        {
            if (cat == Rod) return $"끌어올리기 {ReelTime(lv):0.0}초";
            if (cat == Bait) return $"희귀 물고기 확률 +{lv * 35}%";
            if (cat == Float) return $"입질 대기 최대 {MaxWait(lv):0.0}초";
            return $"판매 가격 +{lv * 15}%";
        }

        public static NFFish Roll(int bait)
        {
            float[] w = new float[Fish.Length];
            float total = 0f;
            for (int i = 0; i < Fish.Length; i++)
            {
                w[i] = Fish[i].weight * Mathf.Pow(1f + bait * 0.18f, i);
                total += w[i];
            }
            float r = UnityEngine.Random.value * total;
            for (int i = 0; i < Fish.Length; i++)
            {
                r -= w[i];
                if (r <= 0f) return Fish[i];
            }
            return Fish[0];
        }
    }
}
