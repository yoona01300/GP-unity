using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightFishing
{
    public enum NFKind { Title, Game, Result, Shop }

    // 씬마다 하나씩 배치됩니다. 화면은 실행할 때 코드로 만들어집니다.
    public partial class NFScene : MonoBehaviour
    {
        public NFKind kind;

        private NFSave _save;
        private NFSea _sea;
        private Transform _world, _canvas;
        private Font _font;
        private System.Collections.Generic.List<Transform> _titleBlocks;
        private System.Collections.Generic.List<Vector3> _titleHome;
        private NFAngler _angler;

        private void Start()
        {
            Time.timeScale = 1f;
            _save = NFData.Load();
            AudioListener.volume = _save.volume;
            _world = NFArt.Group(transform, "World");
            _sea = new NFSea(_world);
            _font = LoadKoreanFont();
            _canvas = CreateCanvas();
            StartOceanSound();

            if (kind == NFKind.Title) BuildTitle();
            else if (kind == NFKind.Game) BuildGame();
            else if (kind == NFKind.Result) BuildResult();
            else BuildShop();
        }

        private void Update()
        {
            _sea.Tick(Time.time);
            if (_titleBlocks != null)
                for (int i = 0; i < _titleBlocks.Count; i++)
                    _titleBlocks[i].localPosition = _titleHome[i] + new Vector3(0, Mathf.Sin(Time.time * 1.5f + _titleHome[i].x) * 0.05f, 0);
            if (kind == NFKind.Game) TickGame();
            else if (_angler != null) _angler.Tick(Time.time, Time.deltaTime);
        }

        // ───────── 한글 폰트: Resources/KoreanFont 가 있으면 우선, 없으면 OS 한글 폰트 ─────────
        private static Font LoadKoreanFont()
        {
            Font f = Resources.Load<Font>("KoreanFont");
            if (f != null) return f;
            return Font.CreateDynamicFontFromOSFont(new[]
            {
                "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "AppleGothic",
                "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic", "Droid Sans Fallback"
            }, 40);
        }

        // ───────── UI ─────────
        private Transform CreateCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 1f;
            return go.transform;
        }

        private Text Label(Transform parent, string text, int size, float x, float y, Color color, float width = 900)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, size * 2.6f);
            Text t = go.GetComponent<Text>();
            t.font = _font; t.text = text; t.fontSize = size; t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private Button Btn(string text, float x, float y, float w, float h, UnityAction action)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(_canvas, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            go.GetComponent<Image>().color = NFArt.Hex("14305C", 0.9f);
            go.GetComponent<Outline>().effectColor = NFArt.Hex("8FD3FF", 0.8f);
            Button b = go.GetComponent<Button>();
            b.onClick.AddListener(action);
            Label(go.transform, text, 30, 0, 0, Color.white, w);
            return b;
        }

        private static void Go(NFKind k) => SceneManager.LoadScene("NF_" + k);

        private void Pier(float rightEdge, float top)
        {
            for (float x = rightEdge - 0.25f; x > -10.5f; x -= 0.5f)
                NFArt.Block(_world, NFArt.Square, NFArt.Hex(((int)Math.Abs(x * 2)) % 2 == 0 ? "6B4426" : "5A381F"), x, top - 0.15f, 0.47f, 0.3f, 5);
            for (float x = rightEdge - 0.4f; x > -10f; x -= 1.8f)
                NFArt.Block(_world, NFArt.Square, NFArt.Hex("3B2515"), x, top - 1.4f, 0.28f, 2.4f, 4);
            // 랜턴
            float lx = rightEdge - 4.2f;
            NFArt.Block(_world, NFArt.Glow, NFArt.Hex("FFB347", 0.45f), lx, top + 0.5f, 3.5f, 3f, 6);
            NFArt.Block(_world, NFArt.Square, NFArt.Hex("2B2F3A"), lx, top + 0.3f, 0.4f, 0.55f, 7);
            NFArt.Block(_world, NFArt.Square, NFArt.Hex("FFE9A0"), lx, top + 0.3f, 0.26f, 0.36f, 8);
            NFArt.Block(_world, NFArt.Triangle, NFArt.Hex("2B2F3A"), lx, top + 0.7f, 0.55f, 0.28f, 8);
        }

        // ───────── 타이틀 ─────────
        private void BuildTitle()
        {
            _titleBlocks = NFArt.Title(_world, 1.7f);
            _titleHome = _titleBlocks.ConvertAll(b => b.localPosition);
            Label(_canvas, "~ 밤바다 힐링 낚시 ~", 34, 0, 95, NFArt.Hex("CFE9FF"));

            Pier(-4.2f, -2.4f);
            _angler = new NFAngler(_world, new Vector3(-5.4f, -2.4f), _save.levels[NFData.Rod]);
            NFArt.Bobber(_world, _save.levels[NFData.Float], 25).position = new Vector3(-1.9f, -3.4f);
            DrawLine(MakeLine(), _angler.tip.position, new Vector3(-1.9f, -3.1f), 0.5f);

            // 타이틀 장식 물고기
            NFArt.Fish(_world, NFData.Fish[3], 62).position = new Vector3(-5.6f, 2.8f);
            Transform f = NFArt.Fish(_world, NFData.Fish[5], 62);
            f.position = new Vector3(4.6f, 1.2f);
            f.localScale = new Vector3(-1.1f, 1.1f, 1);

            Btn("낚시하러 가기", 0, -20, 360, 84, () => Go(NFKind.Game));
            Btn("낚시 상점", 0, -120, 360, 74, () => Go(NFKind.Shop));
            Text vol = null;
            Button v = Btn("", 0, -212, 360, 66, () =>
            {
                _save.volume = _save.volume > 0.9f ? 0f : Mathf.Min(1f, _save.volume + 0.35f);
                AudioListener.volume = _save.volume;
                NFData.Save(_save);
                vol.text = $"파도 소리 {Mathf.RoundToInt(_save.volume * 100)}%";
            });
            vol = v.GetComponentInChildren<Text>();
            vol.text = $"파도 소리 {Mathf.RoundToInt(_save.volume * 100)}%";
        }

        // ───────── 결과 ─────────
        private void BuildResult()
        {
            NFArt.Block(_world, NFArt.Square, NFArt.Hex("0A1A38", 0.88f), 0, 0.3f, 10, 6.6f, 50);
            Label(_canvas, "오늘 밤의 낚시", 60, 0, 280, NFArt.Hex("9EE6FF"));
            Label(_canvas, $"잡은 물고기  {_save.lastCount}마리", 38, 0, 140, Color.white);
            Label(_canvas, $"번 골드  +{_save.lastGold}G", 38, 0, 70, NFArt.Hex("FFE08A"));
            Label(_canvas, _save.lastCount > 0 ? $"최고의 한 마리: {_save.lastBest} ({_save.lastBestPrice}G)" : "파도 소리만으로도 좋은 밤이었어요", 32, 0, 0, Color.white);
            Label(_canvas, $"보유 골드  {_save.gold}G", 32, 0, -70, NFArt.Hex("CFE9FF"));
            Btn("다시 낚시", -300, -210, 250, 70, () => Go(NFKind.Game));
            Btn("상점", 0, -210, 250, 70, () => Go(NFKind.Shop));
            Btn("타이틀", 300, -210, 250, 70, () => Go(NFKind.Title));
        }

        // ───────── 상점: 4종류 × 5단계, 장비 그림이 단계별로 바뀜 ─────────
        private void BuildShop()
        {
            Label(_canvas, "낚시 상점", 58, 0, 470, NFArt.Hex("9EE6FF"));
            Text gold = Label(_canvas, "", 36, 0, 395, NFArt.Hex("FFE08A"));
            Transform[] previews = new Transform[4];
            Text[] names = new Text[4], infos = new Text[4], buys = new Text[4];

            Action refresh = () =>
            {
                gold.text = $"보유 골드  {_save.gold}G";
                for (int c = 0; c < 4; c++)
                {
                    int lv = _save.levels[c];
                    float x = (c - 1.5f) * 4.4f;
                    if (previews[c] != null) Destroy(previews[c].gameObject);
                    previews[c] = NFArt.Group(_world, "Preview", x, 1.1f);
                    if (c == NFData.Rod)
                    {
                        Transform mount = NFArt.Group(previews[c], "Mount", -1f, -0.9f);
                        mount.localRotation = Quaternion.Euler(0, 0, 40);
                        NFArt.Rod(mount, lv, 62, out _);
                    }
                    else
                    {
                        Transform item = c == NFData.Bait ? NFArt.Bait(previews[c], lv, 62)
                                       : c == NFData.Float ? NFArt.Bobber(previews[c], lv, 62)
                                       : NFArt.Container(previews[c], lv, 62);
                        item.localScale = Vector3.one * (c == NFData.Net ? 1.8f : 2.6f);
                    }

                    bool max = lv >= NFData.MaxLevel;
                    names[c].text = $"{NFData.Items[c][lv]}\nLv.{lv + 1} / {NFData.MaxLevel + 1}";
                    infos[c].text = NFData.Effect(c, lv) + (max ? "\n최고 단계!" : $"\n다음: {NFData.Items[c][lv + 1]}\n{NFData.Effect(c, lv + 1)}");
                    buys[c].text = max ? "완료" : $"강화 {NFData.Costs[lv]}G";
                    buys[c].transform.parent.GetComponent<Button>().interactable = !max && _save.gold >= NFData.Costs[lv];
                }
            };

            for (int c = 0; c < 4; c++)
            {
                int cat = c;
                float ux = (c - 1.5f) * 440f;
                NFArt.Block(_world, NFArt.Square, NFArt.Hex("0D2247", 0.92f), ux / 100f, -0.2f, 4.2f, 6.9f, 50);
                NFArt.Block(_world, NFArt.Square, NFArt.Hex("1B3F73"), ux / 100f, 1.1f, 3.9f, 2.8f, 51);
                Label(_canvas, NFData.Categories[c], 40, ux, 288, Color.white, 400);
                names[c] = Label(_canvas, "", 30, ux, -85, NFArt.Hex("9EE6FF"), 400);
                infos[c] = Label(_canvas, "", 26, ux, -215, Color.white, 400);
                Button b = Btn("", ux, -325, 300, 68, () =>
                {
                    int lv = _save.levels[cat];
                    if (lv >= NFData.MaxLevel || _save.gold < NFData.Costs[lv]) return;
                    _save.gold -= NFData.Costs[lv];
                    _save.levels[cat]++;
                    NFData.Save(_save);
                    refresh();
                });
                buys[c] = b.GetComponentInChildren<Text>();
            }
            refresh();
            Btn("타이틀", -200, -465, 300, 70, () => Go(NFKind.Title));
            Btn("낚시하러 가기", 200, -465, 300, 70, () => Go(NFKind.Game));
        }

        // ───────── 낚싯줄 ─────────
        private LineRenderer MakeLine()
        {
            LineRenderer l = NFArt.Group(_world, "Line").gameObject.AddComponent<LineRenderer>();
            l.sharedMaterial = NFArt.Mat;
            l.startColor = l.endColor = new Color(0.85f, 0.93f, 1f, 0.8f);
            l.widthMultiplier = 0.022f;
            l.positionCount = 16;
            l.sortingOrder = 24;
            return l;
        }

        private static void DrawLine(LineRenderer l, Vector3 a, Vector3 b, float sag)
        {
            for (int i = 0; i < 16; i++)
            {
                float t = i / 15f;
                l.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1 - t)));
            }
        }

        // ───────── 파도 소리 (코드로 생성) ─────────
        private void StartOceanSound()
        {
            const int rate = 22050;
            float[] data = new float[rate * 8];
            var rng = new System.Random(7);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                low = Mathf.Lerp(low, (float)rng.NextDouble() * 2f - 1f, 0.04f);
                float swell = 0.55f - 0.45f * Mathf.Cos(2f * Mathf.PI * i / data.Length * 2f);
                data[i] = low * swell * 0.7f;
            }
            AudioClip clip = AudioClip.Create("Ocean", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.volume = 0.5f; src.Play();
        }
    }
}
