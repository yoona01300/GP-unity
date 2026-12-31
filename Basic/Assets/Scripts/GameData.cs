using System;
using UnityEngine;

namespace MiningGame.V3.Runtime
{
    [Serializable]
    public class GameSettings
    {
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        public float mouseSensitivity = 1.0f;
        public bool showDamagePopup = true;
    }

    [Serializable]
    public class PlayerProgress
    {
        public int totalGold = 0;
        public int totalOresMined = 0;

        public int lastRoundGold = 0;
        public int lastRoundOres = 0;

        public int powerUpgradeLevel = 0;
        public int rangeUpgradeLevel = 0;

        public int basePickaxePower = 1;
        public int powerPerLevel = 1;

        public float basePickaxeRange = 1.25f;
        public float rangePerLevel = 0.45f;

        public int CurrentPickaxePower => basePickaxePower + powerUpgradeLevel * powerPerLevel;
        public float CurrentPickaxeRange => basePickaxeRange + rangeUpgradeLevel * rangePerLevel;

        public int GetPowerUpgradeCost() => 40 + powerUpgradeLevel * 45;
        public int GetRangeUpgradeCost() => 55 + rangeUpgradeLevel * 55;
    }

    public static class SceneNames
    {
        public const string Title = "TitleScene";
        public const string Game = "GameScene";
        public const string Result = "ResultScene";
        public const string Shop = "ShopScene";
    }

    public static class GameStorage
    {
        private const string SettingsKey = "MGV3_Settings";
        private const string ProgressKey = "MGV3_Progress";

        public static GameSettings LoadSettings()
        {
            if (PlayerPrefs.HasKey(SettingsKey))
                return JsonUtility.FromJson<GameSettings>(PlayerPrefs.GetString(SettingsKey)) ?? new GameSettings();
            return new GameSettings();
        }

        public static void SaveSettings(GameSettings settings)
        {
            PlayerPrefs.SetString(SettingsKey, JsonUtility.ToJson(settings));
            PlayerPrefs.Save();
        }

        public static PlayerProgress LoadProgress()
        {
            if (PlayerPrefs.HasKey(ProgressKey))
                return JsonUtility.FromJson<PlayerProgress>(PlayerPrefs.GetString(ProgressKey)) ?? new PlayerProgress();
            return new PlayerProgress();
        }

        public static void SaveProgress(PlayerProgress progress)
        {
            PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }
    }
}
