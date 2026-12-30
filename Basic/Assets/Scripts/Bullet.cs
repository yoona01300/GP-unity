using UnityEngine;

public class Bullet : MonoBehaviour
{
    public bool fromEnemy;
    [HideInInspector] public Vector2 dir;

    void Update()
    {
        transform.position += (Vector3)(dir * Time.deltaTime);
        Vector2 p = transform.position;
        if (Mathf.Abs(p.y) > 8f || Mathf.Abs(p.x) > 5f) { Destroy(gameObject); return; }
        Player pl = Player.I;
        if (fromEnemy)
        {
            if (pl.gameObject.activeSelf && Vector2.Distance(p, pl.transform.position) < .3f)
            {
                pl.Hit();
                Destroy(gameObject);
            }
            return;
        }
        for (int i = Enemy.All.Count - 1; i >= 0; i--)
        {
            Enemy e = Enemy.All[i];
            if (Vector2.Distance(p, e.transform.position) > e.radius) continue;
            Instantiate(pl.hitFx, p, Quaternion.identity);
            e.Damage(1);
            Destroy(gameObject);
            return;
        }
    }
}
