using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class VShooterBuilder
{
    const string Root = "Assets/VShooter/Generated/";

    [MenuItem("Tools/VShooter/Create Game")]
    static void Create()
    {
        if (EditorApplication.isPlaying) return;
        if (Resources.Load("TMP Settings") == null)
        {
            EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
            EditorUtility.DisplayDialog("VShooter", "TMP Essential Resources를 Import한 뒤 Create Game을 다시 실행하세요.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Root);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Sprite ship = Art("Ship", (x, y) => y > -.8f && Mathf.Abs(x) < (1 - y) * .5f ? 1 : 0);
        Sprite foe = Art("Foe", (x, y) => Mathf.Abs(x) + Mathf.Abs(y) < 1 ? 1 : 0);
        Sprite dot = Art("Dot", (x, y) => (1 - Mathf.Sqrt(x * x + y * y)) * 2.5f);
        Sprite ringArt = Art("Ring", (x, y) => 1 - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - .85f) * 9);

        Material mat = Glow("VFX", dot);
        ringMat = Glow("Ring", ringArt);

        GameObject hit = Fx("FX_Hit", mat, new Color(1, .9f, .3f), 14, 6, .25f, .25f);
        GameObject boom = Fx("FX_Explode", mat, new Color(1, .45f, .1f), 45, 6, .35f, .7f);
        GameObject bossBoom = Fx("FX_BossExplode", mat, new Color(1, .2f, .7f), 90, 9, .55f, 1f);

        trailMat = new Material(Shader.Find("Sprites/Default"));
        AssetDatabase.CreateAsset(trailMat, Root + "Trail.mat");
        Bullet pb = BulletPrefab("PlayerBullet", dot, Color.cyan, .22f, false);
        Bullet eb = BulletPrefab("EnemyBullet", dot, new Color(1, .3f, .4f), .25f, true);
        Enemy enemy = EnemyPrefab("Enemy", foe, new Color(.6f, 1, .3f), .8f, false, eb, boom);
        Enemy boss = EnemyPrefab("Boss", foe, new Color(.8f, .3f, 1), 2.4f, true, eb, bossBoom);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.orthographic = true;
        cam.orthographicSize = 6;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.02f, .02f, .08f);
        cam.transform.position = new Vector3(0, 0, -10);
        Stars(mat);
        var juice = cam.gameObject.AddComponent<Juice>();

        var player = SpriteObject("Player", ship, new Color(.3f, .8f, 1), .9f, 5).AddComponent<Player>();
        player.transform.position = new Vector3(0, -4, 0);
        player.bulletPrefab = pb;
        player.hitFx = hit;
        player.explodeFx = boom;

        var jet = NewParticles("Thruster", mat, new Color(.2f, .6f, 1));
        jet.transform.SetParent(player.transform, false);
        jet.transform.localPosition = new Vector3(0, -.75f, 0);
        jet.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var jm = jet.main;
        jm.simulationSpace = ParticleSystemSimulationSpace.World;
        jm.startLifetime = .25f;
        jm.startSpeed = 3;
        jm.startSize = .35f;
        var je = jet.emission;
        je.rateOverTime = 60;
        var js = jet.shape;
        js.angle = 8;
        js.radius = .08f;
        Shrink(jet);

        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 1;
        Transform c = canvas.transform;
        juice.flash = Box(c, "Flash", 0, 0, 1, 1, Color.clear);

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.enemyPrefab = enemy;
        gm.bossPrefab = boss;
        Box(c, "TopPanel", 0, .93f, 1, 1, new Color(0, 0, 0, .5f));
        gm.hpText = Text(c, "HP", .03f, .93f, .33f, 1, 48);
        gm.waveText = Text(c, "Wave", .33f, .93f, .66f, 1, 48);
        gm.scoreText = Text(c, "Score", .66f, .93f, .97f, 1, 40);
        gm.centerText = Text(c, "Center", 0, .35f, 1, .65f, 100);
        Image back = Box(c, "BossUI", .1f, .89f, .9f, .92f, new Color(.2f, .2f, .2f));
        gm.bossUI = back.gameObject;
        gm.bossFill = Box(back.transform, "Fill", 0, 0, 1, 1, new Color(.85f, .15f, .3f));
        gm.bossText = Text(back.transform, "BossText", 0, 0, 1, 1, 36);

        string path = Root + "VShooter.unity";
        EditorSceneManager.SaveScene(gm.gameObject.scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("VShooter", "생성 완료! Game 창을 9:16으로 바꾸고 Play 하세요.", "OK");
    }

    static Sprite Art(string name, System.Func<float, float, float> shape)
    {
        var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 64; y++)
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(shape(x / 31.5f - 1, y / 31.5f - 1))));
        string path = Root + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 64;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static GameObject SpriteObject(string name, Sprite s, Color color, float size, int order)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.color = color;
        sr.sortingOrder = order;
        go.transform.localScale = Vector3.one * size;
        return go;
    }

    static T Save<T>(GameObject go) where T : Component
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, Root + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<T>();
    }

    static Bullet BulletPrefab(string name, Sprite s, Color c, float size, bool fromEnemy)
    {
        var go = SpriteObject(name, s, c, size, 4);
        go.AddComponent<Bullet>().fromEnemy = fromEnemy;
        var tr = go.AddComponent<TrailRenderer>();
        tr.sharedMaterial = trailMat;
        tr.time = .08f;
        tr.startWidth = size * .8f;
        tr.endWidth = 0;
        tr.startColor = c;
        tr.endColor = new Color(c.r, c.g, c.b, 0);
        tr.sortingOrder = 3;
        return Save<Bullet>(go);
    }

    static Enemy EnemyPrefab(string name, Sprite s, Color c, float size, bool isBoss, Bullet b, GameObject fx)
    {
        var go = SpriteObject(name, s, c, size, 3);
        var e = go.AddComponent<Enemy>();
        e.isBoss = isBoss;
        e.radius = size * .45f;
        e.bulletPrefab = b;
        e.deathFx = fx;
        return Save<Enemy>(go);
    }

    static ParticleSystem NewParticles(string name, Material mat, Color color)
    {
        var ps = new GameObject(name).AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startColor = color;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.sortingOrder = 10;
        return ps;
    }

    static GameObject Fx(string name, Material mat, Color color, int count, float speed, float size, float life)
    {
        var ps = NewParticles(name, mat, color);
        var main = ps.main;
        main.loop = false;
        main.duration = life;
        main.startLifetime = life;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .3f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * .4f, size);
        main.stopAction = ParticleSystemStopAction.Destroy;
        var em = ps.emission;
        em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = .1f;
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        var lim = ps.limitVelocityOverLifetime;
        lim.enabled = true;
        lim.limit = 1.5f;
        lim.dampen = .1f;

        var sparks = Burst(ps, "Sparks", mat, Color.white, count / 2, speed * 2, .08f, life * .6f);
        var sr = sparks.GetComponent<ParticleSystemRenderer>();
        sr.renderMode = ParticleSystemRenderMode.Stretch;
        sr.velocityScale = .08f;
        sr.lengthScale = 2;

        Burst(ps, "Flash", mat, color, 1, 0, size * 8, .12f);
        var ring = Burst(ps, "Shockwave", ringMat, color, 1, 0, size * 10, life * .5f);
        var rs = ring.sizeOverLifetime;
        rs.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .1f, 1, 1));
        var fade = ring.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        fade.color = g;
        return Save<ParticleSystem>(ps.gameObject).gameObject;
    }

    static Material ringMat, trailMat;

    static Material Glow(string name, Sprite s)
    {
        var sh = Shader.Find("Legacy Shaders/Particles/Additive");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh);
        m.mainTexture = s.texture;
        AssetDatabase.CreateAsset(m, Root + name + ".mat");
        return m;
    }

    static void Shrink(ParticleSystem ps)
    {
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
    }

    static ParticleSystem Burst(ParticleSystem parent, string name, Material mat, Color color, int count, float speed, float size, float life)
    {
        var ps = NewParticles(name, mat, color);
        ps.transform.SetParent(parent.transform, false);
        var main = ps.main;
        main.loop = false;
        main.duration = life;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        var em = ps.emission;
        em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
        var shape = ps.shape;
        shape.enabled = speed > 0;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = .1f;
        Shrink(ps);
        return ps;
    }

    static void Stars(Material mat)
    {
        var ps = NewParticles("Stars", mat, new Color(1, 1, 1, .6f));
        var main = ps.main;
        main.prewarm = true;
        main.startLifetime = 7;
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(.03f, .09f);
        var em = ps.emission;
        em.rateOverTime = 15;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(10, .1f, .1f);
        var v = ps.velocityOverLifetime;
        v.enabled = true;
        v.y = -2.5f;
        v.x = 0f;
        v.z = 0f;
        ps.GetComponent<ParticleSystemRenderer>().sortingOrder = -10;
        ps.transform.position = new Vector3(0, 7, 0);
        ps.Play();
    }

    static RectTransform Rect(Component c, Transform parent, float x0, float y0, float x1, float y1)
    {
        var r = (RectTransform)c.transform;
        r.SetParent(parent, false);
        r.anchorMin = new Vector2(x0, y0);
        r.anchorMax = new Vector2(x1, y1);
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    static Image Box(Transform p, string name, float x0, float y0, float x1, float y1, Color color)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        Rect(img, p, x0, y0, x1, y1);
        img.color = color;
        return img;
    }

    static TMP_Text Text(Transform p, string name, float x0, float y0, float x1, float y1, float size)
    {
        var t = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        Rect(t, p, x0, y0, x1, y1);
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.text = "";
        return t;
    }
}
