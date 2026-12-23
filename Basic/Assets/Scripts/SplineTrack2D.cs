using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways]
public class SplineTrack2D : MonoBehaviour
{
    [Header("스플라인 제어점 (순서대로 폐곡선 트랙 구성)")]
    public List<Vector3> controlPoints = new List<Vector3>()
    {
        new Vector3(7f, 0f, 0f),
        new Vector3(6f, 5f, 0f),
        new Vector3(1f, 6.5f, 0f),
        new Vector3(-3f, 3.5f, 0f),
        new Vector3(-7.5f, 5.5f, 0f),
        new Vector3(-9.5f, 1f, 0f),
        new Vector3(-7f, -4.5f, 0f),
        new Vector3(-1f, -6f, 0f),
        new Vector3(4.5f, -4.5f, 0f)
    };

    [Header("트랙 외형 및 곡선 해상도")]
    [Range(10, 50)]
    public int samplesPerSegment = 25;
    public float roadWidth = 3.2f;

    [HideInInspector]
    public List<Vector3> sampledPoints = new List<Vector3>();

    void OnEnable()
    {
        RebuildSpline();
    }

    void OnValidate()
    {
        RebuildSpline();
    }

    // Catmull-Rom 스플라인 보간으로 부드러운 서킷 경로 점 생성
    public void RebuildSpline()
    {
        sampledPoints.Clear();
        int count = controlPoints.Count;
        if (count < 3) return;

        for (int i = 0; i < count; i++)
        {
            Vector3 p0 = controlPoints[(i - 1 + count) % count];
            Vector3 p1 = controlPoints[i];
            Vector3 p2 = controlPoints[(i + 1) % count];
            Vector3 p3 = controlPoints[(i + 2) % count];

            for (int j = 0; j < samplesPerSegment; j++)
            {
                float t = j / (float)samplesPerSegment;
                Vector3 pt = GetCatmullRomPosition(t, p0, p1, p2, p3);
                sampledPoints.Add(transform.TransformPoint(pt));
            }
        }
    }

    private Vector3 GetCatmullRomPosition(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    // 현재 위치에서 가장 가까운 스플라인 인덱스 반환
    public int GetClosestPointIndex(Vector3 worldPos)
    {
        int bestIdx = 0;
        float minDist = float.MaxValue;

        for (int i = 0; i < sampledPoints.Count; i++)
        {
            float d = (sampledPoints[i] - worldPos).sqrMagnitude;
            if (d < minDist)
            {
                minDist = d;
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    // 인덱스의 진행 방향(접선 벡터) 반환
    public Vector3 GetTangentAtIndex(int index)
    {
        if (sampledPoints.Count < 2) return Vector3.up;
        int next = (index + 1) % sampledPoints.Count;
        return (sampledPoints[next] - sampledPoints[index]).normalized;
    }

    // 씬 뷰(Scene View)에서 스플라인 경로 미리보기
    void OnDrawGizmos()
    {
        if (sampledPoints == null || sampledPoints.Count < 2) RebuildSpline();
        if (sampledPoints.Count < 2) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < sampledPoints.Count; i++)
        {
            Vector3 a = sampledPoints[i];
            Vector3 b = sampledPoints[(i + 1) % sampledPoints.Count];
            Gizmos.DrawLine(a, b);
        }
    }
}
