using System.Collections;
using UnityEngine;

public class DisappearingBlock : MonoBehaviour
{
    public enum TriggerMode
    {
        OnExit, // 밟았다가 지나가면(떨어지면) 사라짐
        OnStep  // 밟는 순간 바로 사라지기 시작
    }

    [Header("사라지는 조건")]
    [Tooltip("OnExit: 지나가면(벗어나면) 사라짐 / OnStep: 밟으면 바로 카운트 시작")]
    public TriggerMode triggerMode = TriggerMode.OnExit;

    [Tooltip("체크하면 윗면을 밟았을 때만 반응 (옆면·아랫면 스침 방지)")]
    public bool onlyTopStep = true;

    [Tooltip("플레이어 판별용 태그 (이름이 'Player'여도 자동 인식)")]
    public string playerTag = "Player";

    [Header("사라짐 / 재생성 시간 (초)")]
    [Tooltip("사라지기까지 걸리는 시간 (0이면 즉시 사라짐)")]
    public float disappearDelay = 0.25f;

    [Tooltip("체크하면 사라질 때 점점 투명해지고, 해제하면 그대로 있다가 툭 사라짐")]
    public bool fadeOut = true;

    [Tooltip("체크하면 일정 시간 뒤 블럭이 다시 나타남")]
    public bool respawn = true;

    [Tooltip("다시 나타나기까지 걸리는 시간(초)")]
    public float respawnTime = 3.0f;

    private SpriteRenderer spriteRenderer;
    private Collider2D[] colliders;
    private Color baseColor = Color.white;

    private bool isPlayerOnBlock;
    private bool isDisappearing;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        colliders = GetComponents<Collider2D>();

        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (isDisappearing || !IsPlayer(col.gameObject)) return;

        if (!onlyTopStep || IsTopContact(col))
        {
            HandlePlayerEntered();
        }
    }

    private void OnCollisionStay2D(Collision2D col)
    {
        if (isDisappearing || isPlayerOnBlock || !IsPlayer(col.gameObject)) return;

        if (!onlyTopStep || IsTopContact(col))
        {
            HandlePlayerEntered();
        }
    }

    private void OnCollisionExit2D(Collision2D col)
    {
        if (isDisappearing || !IsPlayer(col.gameObject)) return;

        if (triggerMode == TriggerMode.OnExit && isPlayerOnBlock)
        {
            StartDisappear();
        }

        isPlayerOnBlock = false;
    }

    // Box Collider 2D의 'Is Trigger'를 체크해 통과형 블럭으로 쓸 때도 동작
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDisappearing || !IsPlayer(other.gameObject)) return;

        HandlePlayerEntered();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (isDisappearing || !IsPlayer(other.gameObject)) return;

        if (triggerMode == TriggerMode.OnExit && isPlayerOnBlock)
        {
            StartDisappear();
        }

        isPlayerOnBlock = false;
    }

    private void HandlePlayerEntered()
    {
        isPlayerOnBlock = true;

        if (triggerMode == TriggerMode.OnStep)
        {
            StartDisappear();
        }
    }

    private bool IsPlayer(GameObject obj)
    {
        if (obj.name == "Player") return true;
        return !string.IsNullOrEmpty(playerTag) && obj.CompareTag(playerTag);
    }

    private bool IsTopContact(Collision2D col)
    {
        for (int i = 0; i < col.contactCount; i++)
        {
            // 플레이어(위)에서 블럭(아래)을 향하는 법선 벡터는 아래쪽(-Y)
            if (col.GetContact(i).normal.y < -0.5f)
            {
                return true;
            }
        }
        return false;
    }

    private void StartDisappear()
    {
        if (isDisappearing) return;
        isDisappearing = true;
        isPlayerOnBlock = false;
        StartCoroutine(DisappearRoutine());
    }

    private IEnumerator DisappearRoutine()
    {
        float delay = Mathf.Max(0f, disappearDelay);

        if (delay > 0f)
        {
            if (fadeOut && spriteRenderer != null)
            {
                float elapsed = 0f;
                while (elapsed < delay)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Lerp(baseColor.a, 0f, elapsed / delay);
                    spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(delay);
            }
        }

        SetBlockVisible(false);

        if (respawn)
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, respawnTime));
            SetBlockVisible(true);
            isDisappearing = false;
        }
        else
        {
            isDisappearing = false;
            gameObject.SetActive(false);
        }
    }

    private void SetBlockVisible(bool visible)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = visible;
            spriteRenderer.color = baseColor;
        }

        if (colliders != null)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = visible;
                }
            }
        }
    }
}
