using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MiningGame.V3.Runtime
{
    public class PickaxeCursorUI : MonoBehaviour
    {
        [Header("Cursor Visuals")]
        public RectTransform cursorRect;
        public Image pickaxeImage;
        public Vector2 hotspotOffset = new Vector2(14f, -14f);
        public bool hideSystemCursor = true;

        private InputAction _pointerPosAction;
        private InputAction _clickAction;
        private float _swingTimer;
        private const float SwingDuration = 0.15f;

        private void Awake()
        {
            if (cursorRect == null)
                cursorRect = GetComponent<RectTransform>();

            if (pickaxeImage != null && pickaxeImage.sprite == null)
                pickaxeImage.sprite = CreatePickaxeSprite();

            _pointerPosAction = new InputAction("CursorPos", InputActionType.Value, "<Pointer>/position");
            _clickAction = new InputAction("CursorClick", InputActionType.Button, "<Mouse>/leftButton");
            _clickAction.performed += OnClickSwing;
        }

        private void OnEnable()
        {
            if (hideSystemCursor)
                Cursor.visible = false;

            _pointerPosAction.Enable();
            _clickAction.Enable();
        }

        private void OnDisable()
        {
            if (hideSystemCursor)
                Cursor.visible = true;

            _clickAction.performed -= OnClickSwing;
            _pointerPosAction.Disable();
            _clickAction.Disable();
        }

        private void OnDestroy()
        {
            _pointerPosAction.Dispose();
            _clickAction.Dispose();
        }

        private void OnClickSwing(InputAction.CallbackContext ctx)
        {
            _swingTimer = SwingDuration;
        }

        private void Update()
        {
            if (cursorRect == null) return;

            Vector2 mousePos = _pointerPosAction.ReadValue<Vector2>();
            cursorRect.position = mousePos + hotspotOffset;

            if (_swingTimer > 0f)
            {
                _swingTimer -= Time.unscaledDeltaTime;
                float t = 1f - (_swingTimer / SwingDuration);
                float angle = Mathf.Sin(t * Mathf.PI) * -62f;
                float scaleBoost = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
                cursorRect.localRotation = Quaternion.Euler(0f, 0f, angle);
                cursorRect.localScale = Vector3.one * scaleBoost;
            }
            else
            {
                cursorRect.localRotation = Quaternion.Lerp(cursorRect.localRotation, Quaternion.identity, Time.unscaledDeltaTime * 22f);
                cursorRect.localScale = Vector3.Lerp(cursorRect.localScale, Vector3.one, Time.unscaledDeltaTime * 22f);
            }
        }

        private void LateUpdate()
        {
            transform.SetAsLastSibling(); // 팝업 글자에 곡괭이가 가려지지 않게
        }

        public static Sprite CreatePickaxeSprite()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, clear);

            Color woodDark = new Color(0.36f, 0.20f, 0.09f);
            Color woodLight = new Color(0.62f, 0.39f, 0.18f);
            for (int i = 10; i < 48; i++)
            {
                for (int w = -2; w <= 2; w++)
                {
                    int px = i + w;
                    int py = i - w;
                    if (px >= 0 && px < size && py >= 0 && py < size)
                        tex.SetPixel(px, py, w < 0 ? woodDark : woodLight);
                }
            }

            Color steel = new Color(0.80f, 0.88f, 0.96f);
            Color steelEdge = new Color(1.0f, 1.0f, 1.0f);
            Color steelDark = new Color(0.42f, 0.50f, 0.62f);

            for (int x = 22; x < 58; x++)
            {
                for (int y = 26; y < 60; y++)
                {
                    float dx = x - 34f;
                    float dy = y - 34f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= 15f && dist <= 22f && x + y > 68 && x + y < 98)
                    {
                        Color c = dist > 20f ? steelEdge : (dist < 17f ? steelDark : steel);
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
