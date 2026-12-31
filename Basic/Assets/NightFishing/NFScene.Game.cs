using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace NightFishing
{
    public partial class NFScene
    {
        private enum State { Idle, Casting, Waiting, Bite, Reeling, Landing }

        private State _state = State.Idle;
        private Transform _bobber, _shadow, _mark;
        private LineRenderer _line;
        private Text _status, _info, _gauge;
        private SpriteRenderer _gaugeFill;
        private Transform _gaugeRoot;
        private float _timer, _progress;
        private Bloom _bloom;
        private float _bloomBase;
        private static readonly Vector3 Target = new Vector3(1.6f, -2.5f);

        private void BuildGame()
        {
            _save.lastGold = _save.lastCount = _save.lastBestPrice = 0;
            _save.lastBest = "";
            NFData.Save(_save);

            Pier(-3f, -2f);
            _angler = new NFAngler(_world, new Vector3(-4.3f, -2f), _save.levels[NFData.Rod]);
            NFArt.Container(_world, _save.levels[NFData.Net], 30).position = new Vector3(-5.6f, -1.68f);
            NFArt.Bait(_world, _save.levels[NFData.Bait], 30).position = new Vector3(-6.6f, -1.75f);

            _bobber = NFArt.Bobber(_world, _save.levels[NFData.Float], 25);
            _line = MakeLine();
            _shadow = NFArt.Group(_world, "Shadow");
            NFArt.Block(_shadow, NFArt.Circle, new Color(0, 0.02f, 0.08f, 0.6f), 0, 0, 1.1f, 0.32f, -70);
            NFArt.Block(_shadow, NFArt.Triangle, new Color(0, 0.02f, 0.08f, 0.6f), -0.65f, 0, 0.3f, 0.35f, -70, -90);
            _shadow.gameObject.SetActive(false);

            _mark = NFArt.Group(_world, "BiteMark");
            NFArt.Block(_mark, NFArt.Square, NFArt.Hex("FFE14D"), 0, 0.3f, 0.18f, 0.55f, 65);
            NFArt.Block(_mark, NFArt.Circle, NFArt.Hex("FFE14D"), 0, -0.18f, 0.2f, 0.2f, 65);
            _mark.gameObject.SetActive(false);

            _gaugeRoot = NFArt.Group(_world, "Gauge", 0, -4f);
            NFArt.Block(_gaugeRoot, NFArt.Square, NFArt.Hex("061028", 0.9f), 0, 0, 6.2f, 0.45f, 66);
            _gaugeFill = NFArt.Block(_gaugeRoot, NFArt.Square, NFArt.Hex("6FF0C8"), -3f, 0, 0, 0.3f, 67);
            _gaugeRoot.gameObject.SetActive(false);

            _status = Label(_canvas, "화면을 클릭해 찌를 던져 보세요", 38, 0, 370, Color.white, 1400);
            _info = Label(_canvas, "", 30, -600, 480, NFArt.Hex("FFE08A"), 700);
            _gauge = Label(_canvas, "", 26, 0, -455, Color.white);
            Btn("상점", 620, 480, 180, 60, () => Go(NFKind.Shop));
            Btn("낚시 마치기", 830, 480, 210, 60, () => Go(NFKind.Result));
            UpdateInfo();

            Volume volume = FindFirstObjectByType<Volume>();
            if (volume != null && volume.profile.TryGet(out _bloom)) _bloomBase = _bloom.intensity.value;
        }

        private void UpdateInfo() => _info.text = $"골드 {_save.gold}G   |   오늘 {_save.lastCount}마리";

        private void TickGame()
        {
            float time = Time.time, dt = Time.deltaTime;
            Mouse mouse = Mouse.current;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame && !overUI;
            bool hold = mouse != null && mouse.leftButton.isPressed && !overUI;

            _angler.Tick(time, dt);
            if (_bloom != null) _bloom.intensity.value = Mathf.MoveTowards(_bloom.intensity.value, _bloomBase, dt * 2f);

            Vector3 tip = _angler.tip.position;
            float bob = Mathf.Sin(time * 2.2f) * 0.05f;

            if (_state == State.Idle)
            {
                _bobber.position = tip + new Vector3(Mathf.Sin(time * 1.6f) * 0.08f, -0.8f, 0);
                if (click) StartCoroutine(Cast());
            }
            else if (_state == State.Waiting)
            {
                _bobber.position = Target + new Vector3(0, bob, 0);
                _timer -= dt;
                _shadow.position = Target + new Vector3(Mathf.Cos(time) * (0.4f + _timer * 0.3f), -0.6f, 0);
                _shadow.localScale = new Vector3(Mathf.Sin(time) > 0 ? -1 : 1, 1, 1);
                if (_timer <= 0f)
                {
                    _state = State.Bite;
                    _timer = NFData.BiteWindow(_save.levels[NFData.Float]);
                    _status.text = "입질이 왔어요! 지금 클릭!";
                    _mark.gameObject.SetActive(true);
                    StartCoroutine(Splash(Target));
                }
            }
            else if (_state == State.Bite)
            {
                _timer -= dt;
                _bobber.position = Target + new Vector3(0, -0.18f + Mathf.Sin(time * 25f) * 0.1f, 0);
                _mark.position = Target + new Vector3(0, 0.9f + bob * 2, 0);
                _angler.bend = 4f;
                if (click)
                {
                    _state = State.Reeling;
                    _progress = 0.1f;
                    _mark.gameObject.SetActive(false);
                    _gaugeRoot.gameObject.SetActive(true);
                    _status.text = "마우스를 꾹 눌러 천천히 끌어올리세요";
                }
                else if (_timer <= 0f) ResetToIdle("놓쳤지만 괜찮아요. 다시 던져 볼까요?");
            }
            else if (_state == State.Reeling)
            {
                float reel = NFData.ReelTime(_save.levels[NFData.Rod]);
                _progress = Mathf.Clamp01(_progress + (hold ? dt / reel : -dt * 0.08f));
                _angler.lean = hold ? 14f : 5f;
                _angler.armAngle = hold ? 12f : -5f;
                _angler.rodAngle = 62f;
                _angler.bend = hold ? 11f + Mathf.Sin(time * 22f) * 2f : 6f;
                Vector3 p = Vector3.Lerp(Target, new Vector3(-1.6f, -2.5f), _progress);
                _bobber.position = p + new Vector3(Mathf.Sin(time * 9f) * 0.12f, bob - 0.1f, 0);
                _shadow.position = _bobber.position + Vector3.down * 0.5f;
                _gaugeFill.transform.localScale = new Vector3(6f * _progress, 0.3f, 1);
                _gaugeFill.transform.localPosition = new Vector3(-3f + 3f * _progress, 0, 0);
                _gauge.text = $"끌어올리기 {Mathf.RoundToInt(_progress * 100)}%";
                if (_progress >= 1f) StartCoroutine(Land(_bobber.position));
            }

            float sag = _state == State.Reeling || _state == State.Bite ? 0f : 0.35f;
            _line.enabled = _state != State.Landing;
            if (_line.enabled) DrawLine(_line, _angler.tip.position, _bobber.position + Vector3.up * 0.3f, sag);
        }

        private void ResetToIdle(string message)
        {
            _state = State.Idle;
            _angler.armAngle = -20f; _angler.rodAngle = 55f;
            _angler.lean = _angler.bend = _angler.smile = 0f;
            _mark.gameObject.SetActive(false);
            _shadow.gameObject.SetActive(false);
            _gaugeRoot.gameObject.SetActive(false);
            _gauge.text = "";
            _bobber.gameObject.SetActive(true);
            _status.text = message;
        }

        // 던지기: 뒤로 젖혔다가 앞으로 휘두르고, 찌가 포물선으로 날아갑니다.
        private IEnumerator Cast()
        {
            _state = State.Casting;
            _status.text = "휘익~";
            _angler.armAngle = 80f; _angler.rodAngle = 135f; _angler.lean = 10f; _angler.bend = -5f;
            yield return new WaitForSeconds(0.45f);
            _angler.armAngle = -25f; _angler.rodAngle = 25f; _angler.lean = -12f; _angler.bend = 7f;
            yield return new WaitForSeconds(0.15f);

            Vector3 from = _angler.tip.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
            {
                _bobber.position = Vector3.Lerp(from, Target, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 2f);
                yield return null;
            }
            StartCoroutine(Splash(Target));
            _angler.armAngle = -20f; _angler.rodAngle = 45f; _angler.lean = 0f; _angler.bend = 0f;
            _timer = Random.Range(1.5f, NFData.MaxWait(_save.levels[NFData.Float]));
            _shadow.gameObject.SetActive(true);
            _status.text = "파도 소리를 들으며 기다려요...";
            _state = State.Waiting;
        }

        // 낚아채기: 물고기가 튀어 올라 손으로 날아오고, 어망에 담깁니다.
        private IEnumerator Land(Vector3 from)
        {
            _state = State.Landing;
            _gaugeRoot.gameObject.SetActive(false);
            _gauge.text = "";
            _shadow.gameObject.SetActive(false);
            _bobber.gameObject.SetActive(false);

            NFFish data = NFData.Roll(_save.levels[NFData.Bait]);
            Transform fish = NFArt.Fish(_world, data, 55);
            Vector3 hold = _angler.root.position + new Vector3(1.5f, 2.3f, 0);
            _angler.armAngle = 45f; _angler.rodAngle = 115f; _angler.lean = 12f; _angler.bend = 9f;
            StartCoroutine(Splash(from));

            for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
            {
                fish.position = Vector3.Lerp(from, hold, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 2.4f);
                fish.rotation = Quaternion.Euler(0, 0, (1 - t) * 540f);
                yield return null;
            }

            int price = Mathf.RoundToInt(data.price * NFData.PriceBonus(_save.levels[NFData.Net]));
            _save.gold += price;
            _save.lastGold += price;
            _save.lastCount++;
            if (price > _save.lastBestPrice) { _save.lastBestPrice = price; _save.lastBest = data.name; }
            NFData.Save(_save);
            UpdateInfo();
            _status.text = $"{data.name} 낚았어요!  +{price}G";
            _angler.smile = 1f; _angler.lean = 0f; _angler.bend = 0f; _angler.armAngle = 20f; _angler.rodAngle = 80f;
            if (_bloom != null) _bloom.intensity.value = _bloomBase + Mathf.Min(2f, data.price / 100f);

            for (float t = 0; t < 1.4f; t += Time.deltaTime)
            {
                fish.position = hold + new Vector3(0, Mathf.Sin(t * 5f) * 0.1f, 0);
                fish.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 18f) * 12f);
                yield return null;
            }

            _angler.smile = 0f;
            Vector3 net = new Vector3(-5.6f, -1.5f);
            Vector3 size = fish.localScale;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)
            {
                fish.position = Vector3.Lerp(hold, net, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.2f);
                fish.localScale = size * (1f - t * 0.6f);
                yield return null;
            }
            Destroy(fish.gameObject);
            ResetToIdle("클릭해서 다시 던져 보세요");
        }

        private IEnumerator Splash(Vector3 at)
        {
            Transform root = NFArt.Group(_world, "Splash");
            root.position = at;
            var drops = new SpriteRenderer[14];
            var vel = new Vector3[14];
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i] = NFArt.Block(root, NFArt.Circle, NFArt.Hex("BDE8FF"), 0, 0, 0.1f, 0.1f, 35);
                vel[i] = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(1f, 3.2f), 0);
            }
            SpriteRenderer ring = NFArt.Block(root, NFArt.Glow, NFArt.Hex("BDE8FF", 0.7f), 0, 0, 0.3f, 0.1f, 23);

            for (float t = 0; t < 0.7f; t += Time.deltaTime)
            {
                for (int i = 0; i < drops.Length; i++)
                {
                    vel[i].y -= 8f * Time.deltaTime;
                    drops[i].transform.localPosition += vel[i] * Time.deltaTime;
                }
                ring.transform.localScale = new Vector3(0.3f + t * 4f, 0.1f + t * 0.8f, 1);
                ring.color = new Color(0.75f, 0.9f, 1f, 0.7f * (1 - t / 0.7f));
                yield return null;
            }
            Destroy(root.gameObject);
        }
    }
}
