using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager I;
    public Enemy enemyPrefab, bossPrefab;
    public TMP_Text hpText, scoreText, waveText, centerText, bossText;
    public GameObject bossUI;
    public Image bossFill;
    public int totalWaves = 3;
    public bool Over { get; private set; }
    int score;

    void Awake() { I = this; Enemy.All.Clear(); }

    IEnumerator Start()
    {
        AddScore(0);
        bossUI.SetActive(false);
        for (int w = 1; w <= totalWaves && !Over; w++)
        {
            waveText.text = "WAVE " + w + "/" + totalWaves;
            yield return Message("WAVE " + w);
            int count = 6 + w * 4;
            for (int i = 0; i < count && !Over; i++)
            {
                Spawn(enemyPrefab, Random.Range(-HalfWidth + .5f, HalfWidth - .5f), 1 + w, 1.5f + w * .3f);
                yield return new WaitForSeconds(Mathf.Max(.35f, .9f - w * .15f));
            }
            while (Enemy.All.Count > 0 && !Over) yield return null;
            if (Over) yield break;
            yield return Message("WARNING\nBOSS");
            Enemy boss = Spawn(bossPrefab, 0, 40 + w * 30, 2f);
            boss.level = w;
            bossUI.SetActive(true);
            while (boss != null && !Over)
            {
                bossFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)boss.hp / boss.MaxHp), 1);
                bossText.text = "BOSS " + Mathf.Max(0, boss.hp);
                yield return null;
            }
            bossUI.SetActive(false);
            yield return new WaitForSeconds(1f);
        }
        if (!Over) End("ALL CLEAR!");
    }

    public static float HalfWidth { get { return Mathf.Min(3.4f, Camera.main.orthographicSize * Camera.main.aspect); } }

    Enemy Spawn(Enemy prefab, float x, int hp, float speed)
    {
        Enemy e = Instantiate(prefab, new Vector3(x, 7f, 0), Quaternion.identity);
        e.Init(hp, speed);
        return e;
    }

    IEnumerator Message(string s)
    {
        centerText.text = s;
        yield return new WaitForSeconds(1.5f);
        if (!Over) centerText.text = "";
    }

    public void AddScore(int v) { score += v; scoreText.text = "SCORE " + score; }
    public void SetHp(int hp) { hpText.text = "HP " + hp; }
    public void End(string title)
    {
        Over = true;
        centerText.text = title + "\n<size=50%>SCORE " + score + "\nPRESS R</size>";
    }

    void Update()
    {
        if (Over && Player.RestartPressed()) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
