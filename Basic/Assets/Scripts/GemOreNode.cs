using UnityEngine;

namespace MiningGame.V3.Runtime
{
    public class GemOreNode : MonoBehaviour
    {
        public string gemName = "Ruby";
        public int maxHp = 3;
        public int goldValue = 20;

        private int _currentHp;
        private Vector3 _baseScale;
        private Vector3 _basePosition;
        private float _hitShakeTimer;
        private GemOreSpawner _owner;
        private SpriteRenderer[] _renderers;
        private Color[] _originalColors;
        private Color _gemColor;
        private float _flashTimer;
        private float _phase;
        private SpriteRenderer _halo;
        private SpriteRenderer _sparkle;

        public int Cell { get; set; }

        public void Initialize(GemOreSpawner owner, string name, int hp, int gold, Color gemColor, SpriteRenderer halo, SpriteRenderer sparkle)
        {
            _owner = owner;
            gemName = name;
            maxHp = hp;
            _currentHp = hp;
            goldValue = gold;
            _gemColor = gemColor;
            _halo = halo;
            _sparkle = sparkle;
            _baseScale = transform.localScale;
            _basePosition = transform.localPosition;
            _phase = Random.Range(0f, Mathf.PI * 2f);

            _renderers = GetComponentsInChildren<SpriteRenderer>();
            _originalColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
                _originalColors[i] = _renderers[i].color;
        }

        private void Update()
        {
            _phase += Time.deltaTime * 2.4f;
            transform.localPosition = _basePosition + new Vector3(0f, Mathf.Sin(_phase) * 0.04f, 0f);

            if (_hitShakeTimer > 0f)
            {
                _hitShakeTimer -= Time.unscaledDeltaTime;
                transform.localScale = _baseScale * (1f + Mathf.Sin(_hitShakeTimer * 65f) * 0.18f);
            }
            else
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Time.deltaTime * 16f);
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_flashTimer / 0.12f);
                for (int i = 0; i < _renderers.Length; i++)
                {
                    Color white = new Color(1f, 1f, 1f, _originalColors[i].a);
                    _renderers[i].color = Color.Lerp(_originalColors[i], white, t);
                }
            }

            if (_halo != null)
            {
                Color c = _halo.color;
                c.a = 0.34f + Mathf.Sin(_phase) * 0.1f;
                _halo.color = c;
            }

            if (_sparkle != null)
            {
                float k = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_phase * 0.9f)), 10f);
                _sparkle.transform.localScale = Vector3.one * (k * 0.55f);
                _sparkle.transform.localRotation = Quaternion.Euler(0f, 0f, _phase * 40f);
            }
        }

        public bool TakeDamage(int damage, out int goldEarned)
        {
            goldEarned = 0;
            if (_currentHp <= 0) return false; // 이미 부서진 보석의 중복 보상 방지

            _currentHp -= damage;
            _hitShakeTimer = 0.16f;
            _flashTimer = 0.12f;

            GameJuice juice = GameJuice.Instance;
            if (juice != null)
                juice.SpawnFloatingText(transform.position, $"-{damage}", new Color(1f, 0.95f, 0.7f));

            if (_currentHp <= 0)
            {
                goldEarned = goldValue;
                SpawnGemShardBurst(26, 6f);

                if (juice != null)
                {
                    juice.TriggerHitstop(0.035f);
                    juice.AddScreenShake(0.16f, 0.22f);
                    juice.PlayHitSound(true);
                    juice.SpawnFloatingText(transform.position + Vector3.up * 0.35f, $"+{goldValue}G", _gemColor);
                }

                if (_owner != null)
                    _owner.NotifyGemDestroyed(this);

                Destroy(gameObject);
                return true;
            }

            SpawnGemShardBurst(6, 3f);
            if (juice != null)
            {
                juice.AddScreenShake(0.08f, 0.10f);
                juice.PlayHitSound(false);
            }

            return false;
        }

        private void SpawnGemShardBurst(int count, float speed)
        {
            GameObject pGo = new GameObject("GemSparkleBurst");
            pGo.transform.position = transform.position;
            ParticleSystem ps = pGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(_gemColor, Color.white);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.30f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startLifetime = 0.55f;
            main.loop = false;
            main.maxParticles = count;
            main.gravityModifier = 0.65f;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            // 머티리얼을 지정하지 않으면 파티클이 분홍색 사각형으로 나옵니다.
            var pr = pGo.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = CaveArt.GlowMaterial;
            pr.sortingOrder = 30;

            ps.Play();
            Destroy(pGo, 1.1f);
        }
    }
}
