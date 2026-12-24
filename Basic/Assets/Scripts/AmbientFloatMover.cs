using UnityEngine;

/// <summary>
/// 해, 구름 등 배경 오브젝트의 상하 부유 및 맥동(Pulse) 효과를 담당하는 스크립트
/// </summary>
public class AmbientFloatMover : MonoBehaviour
{
    public float bobAmplitude = 0.1f;
    public float bobFrequency = 1.0f;
    public float horizontalDriftSpeed = 0f;
    public float scalePulseAmplitude = 0f;

    private float startY;
    private Vector3 startScale;
    private float phaseOffset;

    public void Configure(float amp, float freq, float drift, float pulse = 0f)
    {
        bobAmplitude = amp;
        bobFrequency = freq;
        horizontalDriftSpeed = drift;
        scalePulseAmplitude = pulse;
    }

    private void Start()
    {
        startY = transform.localPosition.y;
        startScale = transform.localScale;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        float wave = Mathf.Sin(Time.time * bobFrequency + phaseOffset);
        float newY = startY + wave * bobAmplitude;

        transform.localPosition = new Vector3(
            transform.localPosition.x + horizontalDriftSpeed * Time.deltaTime,
            newY,
            transform.localPosition.z
        );

        if (scalePulseAmplitude > 0f)
        {
            float scaleOffset = 1f + wave * scalePulseAmplitude;
            transform.localScale = startScale * scaleOffset;
        }
    }
}
