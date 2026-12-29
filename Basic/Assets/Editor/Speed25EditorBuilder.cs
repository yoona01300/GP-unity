using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Speed25EditorBuilder
{
    [MenuItem("Tools/Create Speed 25 UI Game")]
    public static void CreateGame()
    {
        // 기존 생성된 오브젝트 제거
        GameObject oldCanvas = GameObject.Find("Speed25_Canvas");
        if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

        // EventSystem 확인 및 생성
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // 1. Canvas 생성
        GameObject canvasObj = new GameObject("Speed25_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // 게임 로직 컴포넌트 연결
        Speed25Game game = canvasObj.AddComponent<Speed25Game>();

        // 2. 전체 배경 Panel
        GameObject bgPanel = CreatePanel("Background", canvasObj.transform, new Color(0.10f, 0.12f, 0.16f, 1f));
        SetStretch(bgPanel.GetComponent<RectTransform>());

        // 3. 상단 타이틀 및 정보 영역
        GameObject headerPanel = CreatePanel("HeaderPanel", bgPanel.transform, new Color(0.14f, 0.17f, 0.23f, 1f));
        RectTransform headerRect = headerPanel.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0.05f, 0.80f);
        headerRect.anchorMax = new Vector2(0.95f, 0.96f);
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;

        game.titleText = CreateTMP("TitleText", headerPanel.transform, "SPEED 25", 60, FontStyles.Bold, Color.white);
        SetAnchors(game.titleText.rectTransform, new Vector2(0.02f, 0.52f), new Vector2(0.98f, 0.96f));

        game.nextNumberText = CreateTMP("NextNumberText", headerPanel.transform, "다음 숫자: -", 36, FontStyles.Bold, new Color(0.4f, 0.85f, 1f, 1f));
        SetAnchors(game.nextNumberText.rectTransform, new Vector2(0.02f, 0.08f), new Vector2(0.35f, 0.48f));

        game.timerText = CreateTMP("TimerText", headerPanel.transform, "시간: 0.00초", 36, FontStyles.Normal, Color.white);
        SetAnchors(game.timerText.rectTransform, new Vector2(0.35f, 0.08f), new Vector2(0.68f, 0.48f));

        game.bestTimeText = CreateTMP("BestTimeText", headerPanel.transform, "최고 기록: --.--초", 32, FontStyles.Normal, new Color(1f, 0.82f, 0.35f, 1f));
        SetAnchors(game.bestTimeText.rectTransform, new Vector2(0.68f, 0.08f), new Vector2(0.98f, 0.48f));

        // 4. 중앙 5x5 게임 보드 영역 (보드 크기에 맞춰 셀 크기 자동 계산)
        GameObject boardPanel = CreatePanel("BoardPanel", bgPanel.transform, new Color(0.07f, 0.09f, 0.12f, 1f));
        RectTransform boardRect = boardPanel.GetComponent<RectTransform>();
        boardRect.anchorMin = new Vector2(0.08f, 0.24f);
        boardRect.anchorMax = new Vector2(0.92f, 0.76f);
        boardRect.offsetMin = Vector2.zero;
        boardRect.offsetMax = Vector2.zero;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(boardRect);

        int columns = 5;
        int rows = 5;
        int padding = 18;
        float spacing = 12f;

        float boardWidth = boardRect.rect.width > 0f ? boardRect.rect.width : 900f;
        float boardHeight = boardRect.rect.height > 0f ? boardRect.rect.height : 900f;

        float usableWidth = boardWidth - padding * 2f - spacing * (columns - 1);
        float usableHeight = boardHeight - padding * 2f - spacing * (rows - 1);
        float cellSize = Mathf.Max(32f, Mathf.Floor(Mathf.Min(usableWidth / columns, usableHeight / rows)));

        GridLayoutGroup grid = boardPanel.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(padding, padding, padding, padding);
        grid.spacing = new Vector2(spacing, spacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.cellSize = new Vector2(cellSize, cellSize);

        game.gridButtons = new Button[25];
        for (int i = 0; i < 25; i++)
        {
            Button btn = CreateButton($"Cell_{i + 1}", boardPanel.transform, (i + 1).ToString(), 46, new Color(0.22f, 0.28f, 0.38f, 1f));
            game.gridButtons[i] = btn;
        }

        // 5. 하단 메시지 및 컨트롤 버튼 영역
        game.messageText = CreateTMP("MessageText", bgPanel.transform, "[게임 시작] 버튼을 눌러주세요.", 34, FontStyles.Normal, new Color(0.9f, 0.9f, 0.9f, 1f));
        SetAnchors(game.messageText.rectTransform, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.22f));

        game.startButton = CreateButton("StartButton", bgPanel.transform, "게임 시작", 42, new Color(0.20f, 0.60f, 0.90f, 1f));
        SetAnchors(game.startButton.GetComponent<RectTransform>(), new Vector2(0.12f, 0.04f), new Vector2(0.48f, 0.12f));

        game.resetButton = CreateButton("ResetButton", bgPanel.transform, "초기화", 42, new Color(0.45f, 0.45f, 0.50f, 1f));
        SetAnchors(game.resetButton.GetComponent<RectTransform>(), new Vector2(0.52f, 0.04f), new Vector2(0.88f, 0.12f));

        Selection.activeGameObject = canvasObj;
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Speed 25 UI Game");

        Debug.Log($"Speed 25 UI 재생성 완료! 계산된 버튼 크기: {cellSize}x{cellSize}");
    }

    static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        img.color = color;
        return obj;
    }

    static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float fontSize, FontStyles style, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = true;
        return tmp;
    }

    static Button CreateButton(string name, Transform parent, string label, float fontSize, Color bgColor)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        Image img = obj.GetComponent<Image>();
        img.color = bgColor;

        Button btn = obj.GetComponent<Button>();
        TextMeshProUGUI tmp = CreateTMP("Text", obj.transform, label, fontSize, FontStyles.Bold, Color.white);
        SetStretch(tmp.rectTransform);

        return btn;
    }

    static void SetStretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}