using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiningGame.V3.Runtime
{
    public class ResultSceneController : MonoBehaviour
    {
        [Header("UI")]
        public TMP_Text earnedGoldText;
        public TMP_Text minedOresText;
        public TMP_Text totalGoldText;
        public Button retryButton;
        public Button shopButton;
        public Button titleButton;

        private void Start()
        {
            PlayerProgress p = GameStorage.LoadProgress();

            if (earnedGoldText != null) earnedGoldText.text = $"Earned Gold: +{p.lastRoundGold}";
            if (minedOresText != null) minedOresText.text = $"Mined Gems: {p.lastRoundOres}";
            if (totalGoldText != null) totalGoldText.text = $"Total Gold: {p.totalGold}";

            if (retryButton != null) retryButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Game));
            if (shopButton != null) shopButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Shop));
            if (titleButton != null) titleButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Title));
        }
    }
}
