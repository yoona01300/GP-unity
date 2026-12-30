using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class Juice : MonoBehaviour
{
    public static Juice I;
    public Image flash;
    Vector3 home;
    float trauma, stopUntil, comboUntil;
    int combo;
    ParticleSystem sparks;

    // 씬에 Juice가 없어도 Play하면 자동으로 붙습니다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
        Attach(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void Attach(Scene s, LoadSceneMode m)
    {
        if (GameManager.I == null || Camera.main == null) return;
        if (Camera.main.GetComponent<Juice>() == null) Camera.main.gameObject.AddComponent<Juice>();
    }

    void Start()
    {
        if (flash == null)
        {
            var c = new GameObject("JuiceCanvas").AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 100;
            flash = new GameObject("Flash").AddComponent<Image>();
            flash.transform.SetParent(c.transform, false);
            flash.rectTransform.anchorMin = Vector2.zero;
            flash.rectTransform.anchorMax = Vector2.one;
            flash.rectTransform.offsetMin = flash.rectTransform.offsetMax = Vector2.zero;
            flash.raycastTarget = false;
            flash.color = Color.clear;
        }

        sparks = new GameObject("JuiceSparks").AddComponent<ParticleSystem>();
        sparks.Stop();
        var main = sparks.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.2f, .6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3, 10);
        main.startSize = new ParticleSystem.MinMaxCurve(.05f, .14f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .5f, .1f), new Color(1, 1, .6f));
        main.maxParticles = 1000;
        var em = sparks.emission;
        em.enabled = false;
        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = .1f;
        var r = sparks.GetComponent<ParticleSystemRenderer>();
        r.material = new Material(Shader.Find("Sprites/Default"));
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = .06f;
        r.lengthScale = 2;
        r.sortingOrder = 15;
        sparks.Play();
    }

    void Awake() { I = this; home = transform.position; Time.timeScale = 1; }
    void OnDestroy() { Time.timeScale = 1; }

    public void Shake(float a) { trauma = Mathf.Min(1, trauma + a); }
    public void HitStop(float t) { stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + t); }
    public void Flash(Color c) { flash.color = c; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        Time.timeScale = Time.unscaledTime < stopUntil ? .05f : 1f;
        trauma = Mathf.Max(0, trauma - dt * 1.8f);
        transform.position = home + (Vector3)(Random.insideUnitCircle * trauma * trauma * .5f);
        Color c = flash.color;
        c.a = Mathf.MoveTowards(c.a, 0, dt * 1.5f);
        flash.color = c;
        Transform s = GameManager.I.scoreText.transform;
        s.localScale = Vector3.Lerp(s.localScale, Vector3.one, dt * 10);
    }

    public void Kill(Vector3 pos, int score)
    {
        combo = Time.time < comboUntil ? combo + 1 : 1;
        comboUntil = Time.time + 1.5f;
        sparks.transform.position = pos;
        sparks.Emit(30);
        Popup(pos, "+" + score, new Color(1, .9f, .3f), 4);
        if (combo > 1) Popup(pos + Vector3.up * .5f, combo + " COMBO!", Color.cyan, 3 + Mathf.Min(combo, 10) * .2f);
        GameManager.I.scoreText.transform.localScale = Vector3.one * 1.35f;
        Shake(.3f);
        HitStop(.04f);
    }

    public void Popup(Vector3 pos, string msg, Color color, float size)
    {
        var t = new GameObject("Popup").AddComponent<TextMeshPro>();
        t.transform.position = pos;
        t.text = msg;
        t.color = color;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.GetComponent<MeshRenderer>().sortingOrder = 30;
        StartCoroutine(Float(t));
    }

    IEnumerator Float(TextMeshPro t)
    {
        for (float a = 0; a < .7f; a += Time.deltaTime)
        {
            t.transform.position += Vector3.up * Time.deltaTime * 1.5f;
            t.transform.localScale = Vector3.one * (1 + Mathf.Max(0, .15f - a) * 5);
            t.alpha = Mathf.Clamp01((.7f - a) * 3);
            yield return null;
        }
        Destroy(t.gameObject);
    }

    public void BossDeath(Vector3 pos, GameObject fx) { StartCoroutine(Chain(pos, fx)); }

    IEnumerator Chain(Vector3 pos, GameObject fx)
    {
        Flash(new Color(1, 1, 1, .8f));
        HitStop(.25f);
        for (int i = 0; i < 8; i++)
        {
            Instantiate(fx, pos + (Vector3)(Random.insideUnitCircle * 1.3f), Quaternion.identity);
            Shake(.5f);
            yield return new WaitForSeconds(.1f);
        }
    }
}
