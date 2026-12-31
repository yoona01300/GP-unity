using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiningGame.V3.Runtime
{
    public class TitleSceneController : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject settingsPopup;

        [Header("Title Buttons")]
        public Button startButton;
        public Button shopButton;
        public Button settingsButton;

        [Header("Settings UI")]
        public Slider volumeSlider;
        public TMP_Text volumeValueText;
        public Toggle popupToggle;
        public Button closeSettingsButton;

        private GameSettings _settings;

        private void Start()
        {
            _settings = GameStorage.LoadSettings();
            AudioListener.volume = _settings.masterVolume;

            if (settingsPopup != null)
                settingsPopup.SetActive(false);

            RefreshSettingsUI();

            if (startButton != null)
                startButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Game));
            if (shopButton != null)
                shopButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Shop));
            if (settingsButton != null)
                settingsButton.onClick.AddListener(() =>
                {
                    RefreshSettingsUI();
                    if (settingsPopup != null) settingsPopup.SetActive(true);
                });

            if (volumeSlider != null)
                volumeSlider.onValueChanged.AddListener(val =>
                {
                    _settings.masterVolume = val;
                    AudioListener.volume = val;
                    if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(val * 100)}%";
                    GameStorage.SaveSettings(_settings);
                });

            if (popupToggle != null)
                popupToggle.onValueChanged.AddListener(val =>
                {
                    _settings.showDamagePopup = val;
                    GameStorage.SaveSettings(_settings);
                });

            if (closeSettingsButton != null)
                closeSettingsButton.onClick.AddListener(() =>
                {
                    if (settingsPopup != null) settingsPopup.SetActive(false);
                });
        }

        private void RefreshSettingsUI()
        {
            if (volumeSlider != null) volumeSlider.value = _settings.masterVolume;
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(_settings.masterVolume * 100)}%";
            if (popupToggle != null) popupToggle.isOn = _settings.showDamagePopup;
        }
    }
}
