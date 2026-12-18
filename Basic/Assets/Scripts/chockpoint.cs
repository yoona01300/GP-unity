using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2D 트리거 충돌 시 Car를 지정된 시간(기본 2초) 동안 이동 불가 상태로 만드는 스크립트.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class chockpoint : MonoBehaviour
{
    [Header("정지 설정")]
    [Tooltip("이동 불가 유지 시간(초)")]
    [SerializeField] private float stopDuration = 2f;

    [Tooltip("체크하면 체크포인트당 한 번만 작동합니다.")]
    [SerializeField] private bool triggerOnce = true;

    [Tooltip("Car에 Rigidbody2D가 있을 때 정지하는 동안 X축 속도를 0으로 고정합니다.")]
    [SerializeField] private bool stopRigidbodyVelocity = true;

    private bool hasTriggered;
    private readonly HashSet<Car> frozenCars = new HashSet<Car>();

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerOnce && hasTriggered)
        {
            return;
        }

        // Collider2D가 Car의 자식 오브젝트(Top, Bottom, Wheel 등)에 있어도 찾도록 GetComponentInParent 사용
        Car car = other.GetComponentInParent<Car>();
        if (car == null || !car.enabled || frozenCars.Contains(car))
        {
            return;
        }

        hasTriggered = true;
        StartCoroutine(StopCarCoroutine(car));
    }

    private IEnumerator StopCarCoroutine(Car car)
    {
        frozenCars.Add(car);

        Rigidbody2D rb = car.GetComponent<Rigidbody2D>();
        car.enabled = false;
        ResetHorizontalVelocity(rb);

        float elapsed = 0f;
        float duration = Mathf.Max(0f, stopDuration);

        while (elapsed < duration)
        {
            if (car == null)
            {
                frozenCars.Remove(car);
                yield break;
            }

            ResetHorizontalVelocity(rb);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (car != null)
        {
            car.enabled = true;
        }

        frozenCars.Remove(car);
    }

    private void ResetHorizontalVelocity(Rigidbody2D rb)
    {
        if (!stopRigidbodyVelocity || rb == null || rb.bodyType == RigidbodyType2D.Static)
        {
            return;
        }

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
#else
        rb.velocity = new Vector2(0f, rb.velocity.y);
#endif
    }

    private void OnDisable()
    {
        // 정지 대기 중 이 오브젝트가 비활성화/삭제되더라도 차가 영구 정지되지 않도록 복구
        foreach (Car car in frozenCars)
        {
            if (car != null)
            {
                car.enabled = true;
            }
        }

        frozenCars.Clear();
    }
}