using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Player : MonoBehaviour
{
    public static Player I;
    public Bullet bulletPrefab;
    public GameObject hitFx, explodeFx;
    public float speed = 6f, fireDelay = .15f;
    public int hp = 5;
    float nextFire, safeUntil;
    SpriteRenderer sr;

    void Awake() { I = this; sr = GetComponent<SpriteRenderer>(); }
    void Start() { GameManager.I.SetHp(hp); }

    void Update()
    {
        if (GameManager.I.Over) return;
        Vector3 p = transform.position + (Vector3)(MoveInput() * speed * Time.deltaTime);
        float w = GameManager.HalfWidth - .4f;
        p.x = Mathf.Clamp(p.x, -w, w);
        p.y = Mathf.Clamp(p.y, -5.4f, 4f);
        transform.position = p;
        if (Time.time >= nextFire)
        {
            nextFire = Time.time + fireDelay;
            Instantiate(bulletPrefab, p + Vector3.up * .6f, Quaternion.identity).dir = Vector2.up * 12f;
        }
        sr.enabled = Time.time > safeUntil || Mathf.Repeat(Time.time, .2f) < .1f;
    }

    public void Hit()
    {
        if (Time.time < safeUntil || GameManager.I.Over) return;
        safeUntil = Time.time + 1.2f;
        hp--;
        GameManager.I.SetHp(hp);
        Instantiate(hitFx, transform.position, Quaternion.identity);
        Juice.I.Shake(.8f);
        Juice.I.HitStop(.12f);
        Juice.I.Flash(new Color(1, 0, .1f, .5f));
        if (hp > 0) return;
        Instantiate(explodeFx, transform.position, Quaternion.identity);
        GameManager.I.End("GAME OVER");
        gameObject.SetActive(false);
    }

    static Vector2 MoveInput()
    {
        Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return v;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x--;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x++;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y--;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y++;
#else
        v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        return v.normalized;
    }

    public static bool RestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }
}
