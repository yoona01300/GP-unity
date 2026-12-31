using System.Collections;
using TMPro;
using UnityEngine;

namespace MiningGame.V3.Runtime
{
    public class GameJuice : MonoBehaviour
    {
        public static GameJuice Instance { get; private set; }

        [Header("Juice Settings")]
        public Camera targetCamera;
        public Canvas uiCanvas;
        public float defaultShakeDuration = 0.14f;
        public float defaultShakeMagnitude = 0.18f;

        private Vector3 _camOriginLocalPos;
        private float _shakeTimer;
        private float _shakeMag;
        private bool _hitstopActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (targetCamera == null)
                targetCamera = Camera.main;
            if (targetCamera != null)
                _camOriginLocalPos = targetCamera.transform.localPosition;
            if (uiCanvas == null)
                {
                GameObject canvasGo = GameObject.Find("Canvas");
                if (canvasGo != null) uiCanvas = canvasGo.GetComponent<Canvas>();
            }

            // 어느 씬에서 시작해도 저장된 볼륨이 적용되도록
            AudioListener.volume = GameStorage.LoadSettings().masterVolume;
        }

        private void OnDestroy()
        {
            // 히트스톱 도중 씬이 바뀌면 게임이 슬로우 상태로 남는 버그 방지
            if (_hitstopActive) Time.timeScale = 1f;
        }

        private void Update()
        {
            if (targetCamera == null) return;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                Vector2 offset = Random.insideUnitCircle * _shakeMag * Mathf.Clamp01(_shakeTimer / defaultShakeDuration);
                targetCamera.transform.localPosition = _camOriginLocalPos + new Vector3(offset.x, offset.y, 0f);
            }
            else
            {
                targetCamera.transform.localPosition = Vector3.Lerp(
                    targetCamera.transform.localPosition,
                    _camOriginLocalPos,
                    Time.unscaledDeltaTime * 25f
                );
            }
        }

        public void AddScreenShake(float duration = -1f, float magnitude = -1f)
        {
            _shakeTimer = duration > 0f ? duration : defaultShakeDuration;
            _shakeMag = magnitude > 0f ? magnitude : defaultShakeMagnitude;
        }

        public void TriggerHitstop(float duration = 0.032f)
        {
            if (!_hitstopActive)
                StartCoroutine(HitstopRoutine(duration));
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            _hitstopActive = true;
            float prevScale = Time.timeScale;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = prevScale <= 0.01f ? 1f : prevScale;
            _hitstopActive = false;
        }

        public void SpawnFloatingText(Vector3 worldPos, string label, Color color)
        {
            if (uiCanvas == null || targetCamera == null) return;
            var settings = GameStorage.LoadSettings();
            if (!settings.showDamagePopup) return;

            GameObject go = new GameObject("JuicePopup", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(uiCanvas.transform, false);

            TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 30;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            Vector3 screenPos = targetCamera.WorldToScreenPoint(worldPos + new Vector3(0f, 0.55f, 0f));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.position = screenPos;
            rt.sizeDelta = new Vector2(240, 60);

            StartCoroutine(AnimatePopup(go, rt, tmp));
        }

        private IEnumerator AnimatePopup(GameObject go, RectTransform rt, TMP_Text tmp)
        {
            float elapsed = 0f;
            float dur = 0.65f;
            Vector3 startPos = rt.position;
            Color c = tmp.color;

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / dur;
                rt.position = startPos + new Vector3(0f, t * 75f, 0f);
                rt.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.25f);
                c.a = 1f - t;
                tmp.color = c;
                yield return null;
            }
            Destroy(go);
        }

        private AudioClip _hitClip;
        private AudioClip _breakClip;
        private AudioSource _audio;
        private int _lastHitFrame = -1;
        private int _lastBreakFrame = -1;

        public void PlayHitSound(bool broken)
        {
            // 범위 채굴 시 같은 소리가 겹쳐 터지지 않도록 프레임당 한 번만 재생
            if (broken) { if (_lastBreakFrame == Time.frameCount) return; _lastBreakFrame = Time.frameCount; }
            else { if (_lastHitFrame == Time.frameCount) return; _lastHitFrame = Time.frameCount; }

            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();

            // 클립은 한 번만 만들어 재사용 (매번 생성하면 메모리가 계속 늘어남)
            if (broken && _breakClip == null) _breakClip = CreateClip(true);
            if (!broken && _hitClip == null) _hitClip = CreateClip(false);
            _audio.PlayOneShot(broken ? _breakClip : _hitClip);
        }

        private static AudioClip CreateClip(bool broken)
        {
            int sampleRate = 44100;
            float length = broken ? 0.22f : 0.08f;
            int samples = Mathf.CeilToInt(sampleRate * length);
            AudioClip clip = AudioClip.Create(broken ? "GemBreakSFX" : "GemHitSFX", samples, 1, sampleRate, false);

            float[] data = new float[samples];
            float startFreq = broken ? 520f : 260f;
            float endFreq = broken ? 140f : 120f;
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                phase += 2f * Mathf.PI * Mathf.Lerp(startFreq, endFreq, t) / sampleRate;
                float noise = Random.Range(-0.25f, 0.25f) * (broken ? 1f : 0.4f);
                data[i] = (Mathf.Sin(phase) * 0.7f + noise) * (1f - t) * 0.45f;
            }

            clip.SetData(data, 0);
            return clip;
        }
    }
}
