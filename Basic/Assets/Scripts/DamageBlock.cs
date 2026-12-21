using System.Collections.Generic;
using UnityEngine;

public class DamageBlock : MonoBehaviour
{
    [Header("데미지 설정")]
    [Tooltip("한 번 닿을 때 줄어드는 체력")]
    public float damage = 20f;

    [Tooltip("계속 닿아 있을 때 다시 닳는 간격(초)")]
    public float damageInterval = 0.5f;

    [Tooltip("해제(기본): 어디든 닿으면 감소 / 체크: 블럭 위쪽을 밟았을 때만 감소")]
    public bool onlyTopStep = false;

    [Header("체력바 연결 (비워두면 자동 탐색)")]
    public BlockHealthBar targetBar;

    [Header("디버그")]
    [Tooltip("콘솔에 충돌·데미지 로그 출력")]
    public bool showDebugLog = true;

    private Collider2D myCollider;
    private readonly List<Collider2D> touchingSolids = new List<Collider2D>();
    private readonly List<Collider2D> touchingTriggers = new List<Collider2D>();

    private float nextDamageTime;
    private bool warnedNoBar;

    private void Awake()
    {
        myCollider = GetComponent<Collider2D>();
    }

    private void OnDisable()
    {
        touchingSolids.Clear();
        touchingTriggers.Clear();
    }

    private void Update()
    {
        CleanupList(touchingSolids);
        CleanupList(touchingTriggers);

        if (Time.time < nextDamageTime) return;

        bool canHit = touchingTriggers.Count > 0;

        if (!canHit && touchingSolids.Count > 0)
        {
            if (!onlyTopStep)
            {
                canHit = true;
            }
            else
            {
                for (int i = 0; i < touchingSolids.Count; i++)
                {
                    if (IsStandingOnTop(touchingSolids[i]))
                    {
                        canHit = true;
                        break;
                    }
                }
            }
        }

        if (canHit)
        {
            ApplyDamage();
        }
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (!IsPlayer(col.gameObject)) return;

        AddUnique(touchingSolids, col.collider);
        if (col.rigidbody != null) col.rigidbody.WakeUp();

        TryHitNow(col.collider, isTrigger: false);
    }

    private void OnCollisionStay2D(Collision2D col)
    {
        if (!IsPlayer(col.gameObject)) return;

        AddUnique(touchingSolids, col.collider);
        if (col.rigidbody != null) col.rigidbody.WakeUp();

        TryHitNow(col.collider, isTrigger: false);
    }

    private void OnCollisionExit2D(Collision2D col)
    {
        touchingSolids.Remove(col.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other.gameObject)) return;

        AddUnique(touchingTriggers, other);
        if (other.attachedRigidbody != null) other.attachedRigidbody.WakeUp();

        TryHitNow(other, isTrigger: true);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!IsPlayer(other.gameObject)) return;

        AddUnique(touchingTriggers, other);
        if (other.attachedRigidbody != null) other.attachedRigidbody.WakeUp();

        TryHitNow(other, isTrigger: true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        touchingTriggers.Remove(other);
    }

    private void TryHitNow(Collider2D playerCol, bool isTrigger)
    {
        if (Time.time < nextDamageTime) return;
        if (!isTrigger && onlyTopStep && !IsStandingOnTop(playerCol)) return;

        ApplyDamage();
    }

    private void ApplyDamage()
    {
        BlockHealthBar bar = FindTargetBar();
        if (bar == null)
        {
            if (!warnedNoBar)
            {
                Debug.LogWarning($"[DamageBlock] '{name}': 씬에서 BlockHealthBar를 찾지 못했습니다! 체력바 오브젝트에 BlockHealthBar를 붙이거나 Target Bar 칸에 직접 넣어주세요.", this);
                warnedNoBar = true;
            }
            return;
        }

        if (bar.IsDead) return;

        if (showDebugLog)
        {
            Debug.Log($"[DamageBlock] '{name}' -> '{bar.name}' 데미지 -{damage}", this);
        }

        bar.TakeDamage(damage);
        nextDamageTime = Time.time + Mathf.Max(0.05f, damageInterval);
    }

    private BlockHealthBar FindTargetBar()
    {
        if (targetBar != null) return targetBar;

        if (TryGetComponent<BlockHealthBar>(out BlockHealthBar selfBar))
        {
            targetBar = selfBar;
            return targetBar;
        }

        targetBar = FindFirstObjectByType<BlockHealthBar>();
        return targetBar;
    }

    private bool IsStandingOnTop(Collider2D playerCol)
    {
        if (playerCol == null) return false;
        if (myCollider == null) myCollider = GetComponent<Collider2D>();
        if (myCollider == null) return true;

        // 충돌 노멀 방향에 의존하지 않고 실제 발 위치(min.y)와 블럭 윗면(max.y) 비교
        Bounds blockBounds = myCollider.bounds;
        Bounds playerBounds = playerCol.bounds;
        float tolerance = Mathf.Min(0.25f, blockBounds.size.y * 0.6f);
        return playerBounds.min.y >= blockBounds.max.y - tolerance;
    }

    private bool IsPlayer(GameObject obj)
    {
        Transform t = obj.transform;
        while (t != null)
        {
            if (t.name == "Player" ||
                t.GetComponent("Player") != null ||
                t.GetComponent("PlayerController") != null)
            {
                return true;
            }

            try
            {
                if (t.CompareTag("Player")) return true;
            }
            catch { }

            t = t.parent;
        }

        return false;
    }

    private static void AddUnique(List<Collider2D> list, Collider2D col)
    {
        if (col != null && !list.Contains(col))
        {
            list.Add(col);
        }
    }

    private static void CleanupList(List<Collider2D> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            Collider2D col = list[i];
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
            {
                list.RemoveAt(i);
            }
        }
    }
}
