using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Speed25Game : MonoBehaviour
{
    [Header("UI 연결 (에디터 빌더가 자동 연결)")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI nextNumberText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI bestTimeText;
    public TextMeshProUGUI messageText;
    public Button startButton;
    public Button resetButton;
    public Button[] gridButtons; // 25개 버튼

    private int currentTarget = 1;
    private float elapsedTime = 0f;
    private bool isPlaying = false;
    private float bestTime = -1f;

    private const string BestTimeKey = "Speed25_BestTime";

    void Start()
    {
        // 최고 기록 불러오기
        if (PlayerPrefs.HasKey(BestTimeKey))
        {
            bestTime = PlayerPrefs.GetFloat(BestTimeKey);
            bestTimeText.text = $"최고 기록: {bestTime:F2}초";
        }
        else
        {
            bestTimeText.text = "최고 기록: --.--초";
        }

        // 버튼 이벤트 등록
        startButton.onClick.AddListener(StartGame);
        resetButton.onClick.AddListener(ResetBoard);

        for (int i = 0; i < gridButtons.Length; i++)
        {
            int index = i;
            gridButtons[i].onClick.AddListener(() => OnGridButtonClick(index));
        }

        ResetBoard();
    }

    void Update()
    {
        if (isPlaying)
        {
            elapsedTime += Time.deltaTime;
            timerText.text = $"시간: {elapsedTime:F2}초";
        }
    }

    public void StartGame()
    {
        currentTarget = 1;
        elapsedTime = 0f;
        isPlaying = true;

        nextNumberText.text = "다음 숫자: 1";
        timerText.text = "시간: 0.00초";
        messageText.text = "1부터 25까지 순서대로 누르세요!";
        startButton.interactable = false;

        // 1~25 숫자 섞기 (Fisher-Yates Shuffle)
        List<int> numbers = new List<int>();
        for (int i = 1; i <= 25; i++) numbers.Add(i);

        for (int i = numbers.Count - 1; i > 0; i--)
        {
            int rnd = Random.Range(0, i + 1);
            int temp = numbers[i];
            numbers[i] = numbers[rnd];
            numbers[rnd] = temp;
        }

        // 버튼에 숫자 배치
        for (int i = 0; i < gridButtons.Length; i++)
        {
            gridButtons[i].interactable = true;
            Image img = gridButtons[i].GetComponent<Image>();
            img.color = new Color(0.22f, 0.28f, 0.38f, 1f); // 기본 버튼색

            TextMeshProUGUI btnText = gridButtons[i].GetComponentInChildren<TextMeshProUGUI>();
            btnText.text = numbers[i].ToString();
            btnText.color = Color.white;
        }
    }

    public void ResetBoard()
    {
        isPlaying = false;
        currentTarget = 1;
        elapsedTime = 0f;

        nextNumberText.text = "다음 숫자: -";
        timerText.text = "시간: 0.00초";
        messageText.text = "[게임 시작] 버튼을 눌러주세요.";
        startButton.interactable = true;

        for (int i = 0; i < gridButtons.Length; i++)
        {
            gridButtons[i].interactable = false;
            Image img = gridButtons[i].GetComponent<Image>();
            img.color = new Color(0.16f, 0.19f, 0.25f, 1f);

            TextMeshProUGUI btnText = gridButtons[i].GetComponentInChildren<TextMeshProUGUI>();
            btnText.text = (i + 1).ToString();
            btnText.color = new Color(0.6f, 0.6f, 0.6f, 1f);
        }
    }

    void OnGridButtonClick(int index)
    {
        if (!isPlaying) return;

        TextMeshProUGUI btnText = gridButtons[index].GetComponentInChildren<TextMeshProUGUI>();
        if (!int.TryParse(btnText.text, out int clickedNumber)) return;

        if (clickedNumber == currentTarget)
        {
            // 정답 처리
            gridButtons[index].interactable = false;
            gridButtons[index].GetComponent<Image>().color = new Color(0.15f, 0.55f, 0.35f, 1f); // 초록색
            btnText.color = new Color(0.85f, 1f, 0.9f, 0.6f);

            currentTarget++;

            if (currentTarget > 25)
            {
                // 게임 클리어
                isPlaying = false;
                nextNumberText.text = "완료!";
                messageText.text = $"클리어! 기록: {elapsedTime:F2}초";
                startButton.interactable = true;

                if (bestTime < 0f || elapsedTime < bestTime)
                {
                    bestTime = elapsedTime;
                    PlayerPrefs.SetFloat(BestTimeKey, bestTime);
                    PlayerPrefs.Save();
                    bestTimeText.text = $"최고 기록: {bestTime:F2}초";
                    messageText.text = $"신기록 달성! ({elapsedTime:F2}초)";
                }
            }
            else
            {
                nextNumberText.text = $"다음 숫자: {currentTarget}";
                messageText.text = "좋아요! 계속 누르세요.";
            }
        }
        else
        {
            // 오답 피드백 (패널티 대신 안내 메시지)
            messageText.text = $"틀렸습니다! 지금 눌러야 할 숫자는 {currentTarget}입니다.";
        }
    }
}