using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiningGame.V3.Runtime
{
    public class GameSceneController : MonoBehaviour
    {
        [Header("References")]
        public Camera mainCamera;
        public TMP_Text roundGoldText;
        public TMP_Text roundOreText;
        public Button bottomRightShopButton;
        public Button finishAndResultButton;

        private PlayerProgress _progress;
        private int _roundGold;
        private int _roundOres;

        private InputAction _pointerPosAction;
        private InputAction _mineClickAction;
        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>();

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;

            _pointerPosAction = new InputAction("PointerPosition", InputActionType.Value, "<Pointer>/position");
            _mineClickAction = new InputAction("MineClick", InputActionType.Button, "<Mouse>/leftButton");
            _mineClickAction.performed += OnMineClick;
        }

        private void OnEnable()
        {
            _pointerPosAction.Enable();
            _mineClickAction.Enable();
        }

        private void OnDisable()
        {
            _mineClickAction.performed -= OnMineClick;
            _pointerPosAction.Disable();
            _mineClickAction.Disable();
        }

        private void OnDestroy()
        {
            _pointerPosAction.Dispose();
            _mineClickAction.Dispose();
        }

        private void Start()
        {
            _progress = GameStorage.LoadProgress();
            _roundGold = 0;
            _roundOres = 0;
            SaveProgressSnapshot();
            UpdateHUD();

            if (bottomRightShopButton != null)
                bottomRightShopButton.onClick.AddListener(GoToShop);

            if (finishAndResultButton != null)
                finishAndResultButton.onClick.AddListener(GoToResult);
        }

        private bool IsPointerOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;

            PointerEventData eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPos
            };
            _uiRaycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, _uiRaycastResults);
            return _uiRaycastResults.Count > 0;
        }

        private void OnMineClick(InputAction.CallbackContext ctx)
        {
            if (mainCamera == null) return;

            Vector2 screenPos = _pointerPosAction.ReadValue<Vector2>();

            // Safe UI raycast check inside InputAction callback (avoids stale IsPointerOverGameObject warning)
            if (IsPointerOverUI(screenPos))
                return;

            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            Plane plane = new Plane(Vector3.forward, Vector3.zero);
            if (!plane.Raycast(ray, out float enter)) return;

            Vector3 hitPoint = ray.GetPoint(enter);
            float range = _progress.CurrentPickaxeRange;
            int power = _progress.CurrentPickaxePower;

            Collider[] hits = Physics.OverlapSphere(hitPoint, range);
            bool hitAnyGem = false;

            foreach (var col in hits)
            {
                GemOreNode gem = col.GetComponent<GemOreNode>();
                if (gem != null)
                {
                    hitAnyGem = true;
                    if (gem.TakeDamage(power, out int goldEarned))
                    {
                        _roundGold += goldEarned;
                        _roundOres += 1;
                        _progress.totalGold += goldEarned;
                        _progress.totalOresMined += 1;
                        SaveProgressSnapshot();
                        UpdateHUD();
                    }
                }
            }

            if (!hitAnyGem && GameJuice.Instance != null)
            {
                GameJuice.Instance.AddScreenShake(0.05f, 0.05f);
            }
        }

        private void SaveProgressSnapshot()
        {
            _progress.lastRoundGold = _roundGold;
            _progress.lastRoundOres = _roundOres;
            GameStorage.SaveProgress(_progress);
        }

        public void GoToShop()
        {
            SaveProgressSnapshot();
            SceneManager.LoadScene(SceneNames.Shop);
        }

        public void GoToResult()
        {
            SaveProgressSnapshot();
            SceneManager.LoadScene(SceneNames.Result);
        }

        private void UpdateHUD()
        {
            if (roundGoldText != null) roundGoldText.text = $"GOLD  +{_roundGold}";
            if (roundOreText != null) roundOreText.text = $"GEMS  {_roundOres}";
        }
    }
}
