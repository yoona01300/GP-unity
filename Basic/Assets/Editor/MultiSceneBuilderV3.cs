#if UNITY_EDITOR
using System.IO;
using MiningGame.V3.Runtime;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MiningGame.V3.EditorTools
{
    public static class MultiSceneBuilderV3
    {
        private const string ScenesFolder = "Assets/Scenes";

        [MenuItem("Tools/Mining Game V3/Build All 4 Scenes")]
        public static void BuildAllScenes()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro 필요",
                    "Window > TextMeshPro > Import TMP Essential Resources 를 먼저 실행한 뒤 다시 빌드해 주세요.", "확인");
                return;
            }

            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!Directory.Exists(ScenesFolder))
                Directory.CreateDirectory(ScenesFolder);

            BuildTitleScene();
            BuildGameScene();
            BuildResultScene();
            BuildShopScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesFolder}/{SceneNames.Title}.unity", true),
                new EditorBuildSettingsScene($"{ScenesFolder}/{SceneNames.Game}.unity", true),
                new EditorBuildSettingsScene($"{ScenesFolder}/{SceneNames.Result}.unity", true),
                new EditorBuildSettingsScene($"{ScenesFolder}/{SceneNames.Shop}.unity", true)
            };

            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene($"{ScenesFolder}/{SceneNames.Title}.unity");
            Debug.Log("All 4 Mining Game V3 Scenes Built Successfully!");
        }

        private static Canvas SetupBaseScene(Color bgColor)
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.orthographic = true;
                cam.orthographicSize = 5.2f;
                cam.backgroundColor = bgColor;
            }

            GameObject lightGo = GameObject.Find("Directional Light");
            Light light = lightGo != null ? lightGo.GetComponent<Light>() : null;
            if (light != null)
            {
                light.intensity = 1.35f;
                light.color = new Color(1.0f, 0.97f, 0.90f);
                light.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            }

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject juiceGo = new GameObject("GameJuice");
            GameJuice juice = juiceGo.AddComponent<GameJuice>();
            juice.targetCamera = cam;
            juice.uiCanvas = canvas;

            new GameObject("CaveBackdrop").AddComponent<CaveBackdrop>();

            CreatePickaxeCursor(canvasGo.transform);

            return canvas;
        }

        private static void CreatePickaxeCursor(Transform canvasTransform)
        {
            GameObject cursorGo = new GameObject("PickaxeCursor", typeof(RectTransform), typeof(Image), typeof(PickaxeCursorUI));
            cursorGo.transform.SetParent(canvasTransform, false);
            RectTransform rt = cursorGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(72, 72);
            Image img = cursorGo.GetComponent<Image>();
            img.raycastTarget = false;

            PickaxeCursorUI cursor = cursorGo.GetComponent<PickaxeCursorUI>();
            cursor.cursorRect = rt;
            cursor.pickaxeImage = img;
            cursorGo.transform.SetAsLastSibling();
        }

        private static void BuildTitleScene()
        {
            Canvas canvas = SetupBaseScene(new Color(0.07f, 0.08f, 0.13f));
            TitleSceneController ctrl = canvas.gameObject.AddComponent<TitleSceneController>();

            GameObject panel = CreatePanel(canvas.transform, "TitlePanel", new Color(0.04f, 0.02f, 0.05f, 0.25f));
            CreateCard(panel.transform, new Vector2(700, 620));
            CreateTMPText(panel.transform, "TitleText", "GEM MINER", 74, new Vector2(0, 200), new Color(0.45f, 0.95f, 1.0f));
            ctrl.startButton = CreateTMPButton(panel.transform, "StartButton", "START GAME", new Vector2(0, 30), new Vector2(340, 78));
            ctrl.shopButton = CreateTMPButton(panel.transform, "ShopButton", "UPGRADE SHOP", new Vector2(0, -68), new Vector2(340, 66));
            ctrl.settingsButton = CreateTMPButton(panel.transform, "SettingsButton", "SETTINGS", new Vector2(0, -152), new Vector2(340, 66));

            GameObject popup = CreatePanel(canvas.transform, "SettingsPopup", new Color(0.04f, 0.02f, 0.05f, 0.7f));
            CreateCard(popup.transform, new Vector2(700, 520));
            CreateTMPText(popup.transform, "SettingsTitle", "SETTINGS", 48, new Vector2(0, 180), Color.white);
            ctrl.volumeValueText = CreateTMPText(popup.transform, "VolumeText", "85%", 28, new Vector2(0, 60), Color.white);
            ctrl.volumeSlider = CreateSlider(popup.transform, "VolumeSlider", new Vector2(0, 10));
            ctrl.popupToggle = CreateToggle(popup.transform, "PopupToggle", "Show Damage Popup", new Vector2(0, -65));
            ctrl.closeSettingsButton = CreateTMPButton(popup.transform, "CloseBtn", "CLOSE", new Vector2(0, -160), new Vector2(240, 60));
            popup.SetActive(false);
            ctrl.settingsPopup = popup;

            Transform cursor = canvas.transform.Find("PickaxeCursor");
            if (cursor != null) cursor.SetAsLastSibling();

            EditorSceneManager.SaveScene(canvas.gameObject.scene, $"{ScenesFolder}/{SceneNames.Title}.unity");
        }

        private static void BuildGameScene()
        {
            Canvas canvas = SetupBaseScene(new Color(0.09f, 0.11f, 0.17f));

            GameObject spawnerGo = new GameObject("GemOreSpawner");
            spawnerGo.AddComponent<GemOreSpawner>();

            GameObject ctrlGo = new GameObject("GameSceneController");
            GameSceneController ctrl = ctrlGo.AddComponent<GameSceneController>();
            ctrl.mainCamera = Camera.main;

            ctrl.roundGoldText = CreateTMPText(canvas.transform, "RoundGoldText", "GOLD  +0", 36, new Vector2(-680, 465), new Color(1f, 0.85f, 0.25f));
            ctrl.roundOreText = CreateTMPText(canvas.transform, "RoundOreText", "GEMS  0", 36, new Vector2(680, 465), new Color(0.45f, 0.95f, 1f));

            // Bottom-Right Shop Button
            ctrl.bottomRightShopButton = CreateAnchoredButton(
                canvas.transform,
                "BottomRightShopButton",
                "SHOP",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-150f, 85f),
                new Vector2(220f, 72f),
                new Color(0.95f, 0.62f, 0.16f)
            );

            // Top-Center Result Button (optional end-round review)
            ctrl.finishAndResultButton = CreateAnchoredButton(
                canvas.transform,
                "FinishResultButton",
                "RESULT",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -65f),
                new Vector2(190f, 56f),
                new Color(0.25f, 0.55f, 0.88f)
            );

            Transform cursor = canvas.transform.Find("PickaxeCursor");
            if (cursor != null) cursor.SetAsLastSibling();

            EditorSceneManager.SaveScene(canvas.gameObject.scene, $"{ScenesFolder}/{SceneNames.Game}.unity");
        }

        private static void BuildResultScene()
        {
            Canvas canvas = SetupBaseScene(new Color(0.08f, 0.10f, 0.15f));
            ResultSceneController ctrl = canvas.gameObject.AddComponent<ResultSceneController>();

            GameObject panel = CreatePanel(canvas.transform, "ResultPanel", new Color(0.04f, 0.02f, 0.05f, 0.25f));
            CreateCard(panel.transform, new Vector2(960, 600));
            CreateTMPText(panel.transform, "ResultTitle", "GEM RESULT", 58, new Vector2(0, 210), new Color(0.45f, 0.95f, 1.0f));
            ctrl.earnedGoldText = CreateTMPText(panel.transform, "EarnedGold", "Earned Gold: +0", 38, new Vector2(0, 90), Color.white);
            ctrl.minedOresText = CreateTMPText(panel.transform, "MinedOres", "Mined Gems: 0", 38, new Vector2(0, 25), Color.white);
            ctrl.totalGoldText = CreateTMPText(panel.transform, "TotalGold", "Total Gold: 0", 34, new Vector2(0, -40), new Color(1f, 0.86f, 0.3f));

            ctrl.retryButton = CreateTMPButton(panel.transform, "RetryBtn", "PLAY AGAIN", new Vector2(-260, -155), new Vector2(240, 68));
            ctrl.shopButton = CreateTMPButton(panel.transform, "ShopBtn", "SHOP", new Vector2(20, -155), new Vector2(220, 68));
            ctrl.titleButton = CreateTMPButton(panel.transform, "TitleBtn", "TITLE", new Vector2(280, -155), new Vector2(220, 68));

            Transform cursor = canvas.transform.Find("PickaxeCursor");
            if (cursor != null) cursor.SetAsLastSibling();

            EditorSceneManager.SaveScene(canvas.gameObject.scene, $"{ScenesFolder}/{SceneNames.Result}.unity");
        }

        private static void BuildShopScene()
        {
            Canvas canvas = SetupBaseScene(new Color(0.09f, 0.11f, 0.16f));
            ShopSceneController ctrl = canvas.gameObject.AddComponent<ShopSceneController>();

            GameObject panel = CreatePanel(canvas.transform, "ShopPanel", new Color(0.04f, 0.02f, 0.05f, 0.25f));
            CreateCard(panel.transform, new Vector2(1160, 660));
            CreateTMPText(panel.transform, "ShopTitle", "PICKAXE SHOP", 58, new Vector2(0, 240), new Color(0.45f, 0.95f, 1.0f));
            ctrl.totalGoldText = CreateTMPText(panel.transform, "TotalGold", "Total Gold: 0", 36, new Vector2(0, 160), new Color(1f, 0.85f, 0.25f));

            ctrl.powerUpgradeText = CreateTMPText(panel.transform, "PowerUpText", "Pickaxe Power Lv.0", 28, new Vector2(-200, 35), Color.white);
            ctrl.buyPowerButton = CreateTMPButton(panel.transform, "BuyPowerBtn", "UPGRADE", new Vector2(320, 35), new Vector2(210, 58));

            ctrl.rangeUpgradeText = CreateTMPText(panel.transform, "RangeUpText", "Pickaxe Range Lv.0", 28, new Vector2(-200, -65), Color.white);
            ctrl.buyRangeButton = CreateTMPButton(panel.transform, "BuyRangeBtn", "UPGRADE", new Vector2(320, -65), new Vector2(210, 58));

            ctrl.backToTitleButton = CreateTMPButton(panel.transform, "TitleBtn", "TITLE", new Vector2(-160, -210), new Vector2(240, 66));
            ctrl.startGameButton = CreateTMPButton(panel.transform, "StartBtn", "PLAY NOW", new Vector2(160, -210), new Vector2(240, 66));

            Transform cursor = canvas.transform.Find("PickaxeCursor");
            if (cursor != null) cursor.SetAsLastSibling();

            EditorSceneManager.SaveScene(canvas.gameObject.scene, $"{ScenesFolder}/{SceneNames.Shop}.unity");
        }

        private static GameObject CreatePanel(Transform parent, string name, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = bgColor;
            return go;
        }

        private static void CreateCard(Transform parent, Vector2 size)
        {
            GameObject go = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(CaveButtonStyle));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.16f, 0.09f, 0.11f, 0.94f);
            Outline line = go.AddComponent<Outline>();
            line.effectColor = new Color(0.85f, 0.6f, 0.25f, 0.9f);
            line.effectDistance = new Vector2(4f, -4f);
        }

        private static void StyleButton(GameObject go, Color color)
        {
            go.GetComponent<Image>().color = color;
            go.AddComponent<CaveButtonStyle>();
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(4f, -7f);
        }

        private static TMP_Text CreateTMPText(Transform parent, string name, string text, int fontSize, Vector2 pos, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(920, 80);
            rt.anchoredPosition = pos;
            TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateTMPButton(Transform parent, string name, string label, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            StyleButton(go, new Color(0.78f, 0.45f, 0.13f));

            TMP_Text tmp = CreateTMPText(go.transform, "Label", label, 28, Vector2.zero, Color.white);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.sizeDelta = Vector2.zero;
            return go.GetComponent<Button>();
        }

        private static Button CreateAnchoredButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            StyleButton(go, bgColor);

            TMP_Text tmp = CreateTMPText(go.transform, "Label", label, 28, Vector2.zero, Color.white);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.sizeDelta = Vector2.zero;
            return go.GetComponent<Button>();
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360, 30);
            rt.anchoredPosition = pos;

            GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            bg.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            bg.GetComponent<RectTransform>().anchorMax = Vector2.one;
            bg.GetComponent<Image>().color = Color.gray;

            RectTransform fillArea = CreateRect(go.transform, "FillArea", Vector2.zero, Vector2.one);
            RectTransform fill = CreateRect(fillArea, "Fill", Vector2.zero, Vector2.one);
            fill.gameObject.AddComponent<Image>().color = new Color(1f, 0.7f, 0.2f);

            RectTransform handleArea = CreateRect(go.transform, "HandleArea", Vector2.zero, Vector2.one);
            RectTransform handle = CreateRect(handleArea, "Handle", Vector2.zero, Vector2.one);
            handle.sizeDelta = new Vector2(30f, 14f);
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handle.gameObject.AddComponent<CaveButtonStyle>();

            Slider s = go.GetComponent<Slider>();
            s.fillRect = fill;
            s.handleRect = handle;
            s.targetGraphic = handleImage;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = 0.85f;
            return s;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Toggle CreateToggle(Transform parent, string name, string label, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(420, 48);
            rt.anchoredPosition = pos;

            Vector2 mid = new Vector2(0.5f, 0.5f);
            RectTransform box = CreateRect(go.transform, "Box", mid, mid);
            box.sizeDelta = new Vector2(40f, 40f);
            box.anchoredPosition = new Vector2(-170f, 0f);
            Image boxImage = box.gameObject.AddComponent<Image>();
            boxImage.color = Color.white;

            RectTransform check = CreateRect(box, "Checkmark", Vector2.zero, Vector2.one);
            check.offsetMin = new Vector2(8f, 8f);
            check.offsetMax = new Vector2(-8f, -8f);
            Image checkImage = check.gameObject.AddComponent<Image>();
            checkImage.color = new Color(0.1f, 0.6f, 0.3f);

            TMP_Text text = CreateTMPText(go.transform, "Label", label, 26, new Vector2(30, 0), Color.white);
            text.rectTransform.sizeDelta = new Vector2(340, 48);
            text.raycastTarget = true;

            Toggle toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = boxImage;
            toggle.graphic = checkImage;
            toggle.isOn = true;
            return toggle;
        }
    }
}
#endif
