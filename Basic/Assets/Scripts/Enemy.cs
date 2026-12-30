using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();
    public bool isBoss;
    public float radius = .45f;
    public Bullet bulletPrefab;
    public GameObject deathFx;
    [HideInInspector] public int hp, level = 1;
    public int MaxHp { get; private set; }
    float speed, nextFire, age, startX;
    int pattern;
    float punch, baseScale;
    Color baseColor;
    SpriteRenderer sr;

    public void Init(int health, float moveSpeed)
    {
        hp = MaxHp = health;
        speed = moveSpeed;
        startX = transform.position.x;
        nextFire = Time.time + Random.Range(1f, 2.5f);
        All.Add(this);
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;
        baseScale = transform.localScale.x;
    }

    void Update()
    {
        if (GameManager.I.Over) return;
        age += Time.deltaTime;
        punch = Mathf.Max(0, punch - Time.deltaTime * 10);
        sr.color = punch > .5f ? Color.white : baseColor;
        transform.localScale = Vector3.one * baseScale * (1 + punch * (isBoss ? .08f : .25f));
        Vector3 p = transform.position;
        if (isBoss)
        {
            if (p.y > 3.5f) p.y -= speed * Time.deltaTime;
            else p.x = Mathf.Sin(age) * 2f;
        }
        else
        {
            p.y -= speed * Time.deltaTime;
            p.x = startX + Mathf.Sin(age * 2f) * .5f;
        }
        transform.position = p;
        Player pl = Player.I;
        if (Vector2.Distance(p, pl.transform.position) < radius + .2f) pl.Hit();
        if (Time.time >= nextFire && p.y < 5.5f) Fire(pl.transform.position - p);
        if (p.y < -7f) Remove();
    }

    void Fire(Vector2 aim)
    {
        if (!isBoss)
        {
            nextFire = Time.time + 2.5f;
            Shoot(aim.normalized * 4f);
            return;
        }
        nextFire = Time.time + 1.3f - level * .15f;
        if (pattern++ % 2 == 0)
        {
            int n = 10 + level * 3;
            for (int i = 0; i < n; i++)
                Shoot(Quaternion.Euler(0, 0, 360f * i / n + pattern * 7) * Vector2.down * 3f);
        }
        else
            for (int i = -level; i <= level; i++)
                Shoot(Quaternion.Euler(0, 0, i * 12f) * aim.normalized * 4.5f);
    }

    void Shoot(Vector2 v) { Instantiate(bulletPrefab, transform.position, Quaternion.identity).dir = v; }

    public void Damage(int d)
    {
        if (hp <= 0) return;
        hp -= d;
        punch = 1;
        if (hp > 0) return;
        Instantiate(deathFx, transform.position, Quaternion.identity);
        int score = isBoss ? 1000 * level : 100;
        GameManager.I.AddScore(score);
        Juice.I.Kill(transform.position, score);
        if (isBoss) Juice.I.BossDeath(transform.position, deathFx);
        Remove();
    }

    void Remove() { All.Remove(this); Destroy(gameObject); }
}
