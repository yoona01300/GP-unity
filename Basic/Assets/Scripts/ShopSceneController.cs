using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiningGame.V3.Runtime
{
    public class ShopSceneController : MonoBehaviour
    {
        [Header("UI")]
        public TMP_Text totalGoldText;
        public TMP_Text powerUpgradeText;
        public Button buyPowerButton;
        public TMP_Text rangeUpgradeText;
        public Button buyRangeButton;
        public Button backToTitleButton;
        public Button startGameButton;

        private PlayerProgress _progress;

        private void Start()
        {
            _progress = GameStorage.LoadProgress();
            RefreshUI();

            if (buyPowerButton != null) buyPowerButton.onClick.AddListener(() =>
            {
                int cost = _progress.GetPowerUpgradeCost();
                if (_progress.totalGold >= cost)
                {
                    _progress.totalGold -= cost;
                    _progress.powerUpgradeLevel++;
                    GameStorage.SaveProgress(_progress);
                    RefreshUI();
                }
            });

            if (buyRangeButton != null) buyRangeButton.onClick.AddListener(() =>
            {
                int cost = _progress.GetRangeUpgradeCost();
                if (_progress.totalGold >= cost)
                {
                    _progress.totalGold -= cost;
                    _progress.rangeUpgradeLevel++;
                    GameStorage.SaveProgress(_progress);
                    RefreshUI();
                }
            });

            if (backToTitleButton != null) backToTitleButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Title));
            if (startGameButton != null) startGameButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Game));
        }

        private void RefreshUI()
        {
            if (totalGoldText != null) totalGoldText.text = $"Total Gold: {_progress.totalGold}";
            if (powerUpgradeText != null) powerUpgradeText.text = $"Pickaxe Power Lv.{_progress.powerUpgradeLevel}  (DMG {_progress.CurrentPickaxePower})  |  Cost: {_progress.GetPowerUpgradeCost()}";
            if (rangeUpgradeText != null) rangeUpgradeText.text = $"Pickaxe Range Lv.{_progress.rangeUpgradeLevel}  ({_progress.CurrentPickaxeRange:0.0}m)  |  Cost: {_progress.GetRangeUpgradeCost()}";
        }
    }
}
