using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }
    public PlayerController Player { get; private set; }
    public bool Running { get; private set; }

    private const float RoundLength = 60f;
    private float timeLeft;
    private float spawnClock;
    private int level = 1;
    private int xp;
    private int xpNeeded = 5;
    private Text timerText, hpText, xpText, bestText, titleText;
    private GameObject upgradePanel, endPanel;
    private readonly List<Enemy> enemies = new List<Enemy>();
    private Sprite circleSprite, squareSprite;

    private void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;
        circleSprite = MakeSprite(true);
        squareSprite = MakeSprite(false);
        SetupCamera();
        SetupUI();
        StartGame();
    }

    private void SetupCamera()
    {
        var go = new GameObject("Main Camera");
        var cam = go.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.orthographic = true;
        cam.orthographicSize = 9f;
        cam.backgroundColor = new Color(0.025f, 0.035f, 0.09f);
        go.transform.position = new Vector3(0, 0, -10);
    }

    private void SetupUI()
    {
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        timerText = Label(canvasGO.transform, "60.0", 64, new Vector2(0, -70), TextAnchor.UpperCenter);
        hpText = Label(canvasGO.transform, "HP", 36, new Vector2(35, -45), TextAnchor.UpperLeft);
        xpText = Label(canvasGO.transform, "XP", 34, new Vector2(35, -95), TextAnchor.UpperLeft);
        bestText = Label(canvasGO.transform, "", 28, new Vector2(-35, -45), TextAnchor.UpperRight);

        upgradePanel = Panel(canvasGO.transform, new Color(0.03f, 0.04f, 0.11f, 0.96f));
        titleText = Label(upgradePanel.transform, "ВЫБЕРИТЕ УСИЛЕНИЕ", 48, new Vector2(0, -300), TextAnchor.UpperCenter);
        upgradePanel.SetActive(false);

        endPanel = Panel(canvasGO.transform, new Color(0.015f, 0.02f, 0.07f, 0.97f));
        Label(endPanel.transform, "", 70, new Vector2(0, -560), TextAnchor.UpperCenter).name = "EndTitle";
        Button(endPanel.transform, "ЕЩЁ РАЗ", new Vector2(0, -850), Restart);
        endPanel.SetActive(false);
    }

    private void StartGame()
    {
        timeLeft = RoundLength;
        Running = true;
        var p = NewWorldObject("Player", Vector2.zero, circleSprite, new Color(0.15f, 0.9f, 1f), 0.85f);
        Player = p.AddComponent<PlayerController>();
    }

    private void Update()
    {
        if (!Running) return;
        timeLeft -= Time.deltaTime;
        spawnClock -= Time.deltaTime;
        if (spawnClock <= 0f)
        {
            spawnClock = Mathf.Max(0.22f, 0.8f - (RoundLength - timeLeft) * 0.008f);
            SpawnEnemy();
        }
        timerText.text = Mathf.Max(0, timeLeft).ToString("0.0");
        hpText.text = "HP  " + Mathf.CeilToInt(Player.HP) + "/" + Mathf.CeilToInt(Player.MaxHP);
        xpText.text = "УРОВЕНЬ " + level + "   ОПЫТ " + xp + "/" + xpNeeded;
        bestText.text = "РЕКОРД " + PlayerPrefs.GetInt("Best", 0) + "с";
        if (timeLeft <= 0) End(true);
    }

    private void SpawnEnemy()
    {
        Vector2 pos = Random.insideUnitCircle.normalized * 10.5f;
        var go = NewWorldObject("Enemy", pos, circleSprite, new Color(1f, 0.18f, 0.38f), Random.Range(0.58f, 0.9f));
        var e = go.AddComponent<Enemy>();
        float elapsed = RoundLength - timeLeft;
        e.Init(15f + elapsed * 0.7f, 1.25f + elapsed * 0.01f, 8f + elapsed * 0.08f);
        enemies.Add(e);
    }

    public Enemy ClosestEnemy(Vector2 pos)
    {
        enemies.RemoveAll(e => e == null);
        Enemy best = null;
        float d = float.MaxValue;
        foreach (var e in enemies)
        {
            float n = ((Vector2)e.transform.position - pos).sqrMagnitude;
            if (n < d) { d = n; best = e; }
        }
        return best;
    }

    public void EnemyDefeated(Enemy e)
    {
        enemies.Remove(e);
        xp++;
        if (xp >= xpNeeded)
        {
            xp -= xpNeeded;
            level++;
            xpNeeded = Mathf.CeilToInt(xpNeeded * 1.35f);
            ShowUpgrades();
        }
    }

    private void ShowUpgrades()
    {
        Time.timeScale = 0f;
        upgradePanel.SetActive(true);
        foreach (Transform c in upgradePanel.transform)
            if (c.name.StartsWith("Choice")) Destroy(c.gameObject);

        var pool = new List<int> { 0, 1, 2, 3 };
        string[] names = { "СИЛА
+35% к урону", "СКОРОСТЬ
+25% к темпу огня", "РЫВОК
+18% к движению", "ЖИВУЧЕСТЬ
+30 HP и лечение" };
        for (int i = 0; i < 3; i++)
        {
            int pickAt = Random.Range(0, pool.Count);
            int kind = pool[pickAt]; pool.RemoveAt(pickAt);
            int captured = kind;
            var b = Button(upgradePanel.transform, names[kind], new Vector2(0, -520 - i * 250), () => ChooseUpgrade(captured));
            b.name = "Choice" + i;
        }
    }

    private void ChooseUpgrade(int kind)
    {
        if (kind == 0) Player.Damage *= 1.35f;
        if (kind == 1) Player.FireInterval *= 0.75f;
        if (kind == 2) Player.Speed *= 1.18f;
        if (kind == 3) { Player.MaxHP += 30; Player.HP = Mathf.Min(Player.MaxHP, Player.HP + 45); }
        upgradePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void End(bool won)
    {
        if (!Running) return;
        Running = false;
        int survived = Mathf.FloorToInt(RoundLength - Mathf.Max(0, timeLeft));
        if (survived > PlayerPrefs.GetInt("Best", 0)) PlayerPrefs.SetInt("Best", survived);
        endPanel.SetActive(true);
        var t = endPanel.transform.Find("EndTitle").GetComponent<Text>();
        t.text = won ? "РАССВЕТ!
ГОРОД СПАСЁН" : "ТЬМА ПОБЕДИЛА
" + survived + " СЕК.";
    }

    private void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public GameObject NewWorldObject(string n, Vector2 p, Sprite s, Color color, float scale)
    {
        var go = new GameObject(n);
        go.transform.position = p;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.color = color;
        return go;
    }

    public Sprite ProjectileSprite => squareSprite;

    private Sprite MakeSprite(bool circle)
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float dx = x - 31.5f, dy = y - 31.5f;
            bool inside = circle ? dx * dx + dy * dy < 31f * 31f : x > 4 && x < 59 && y > 4 && y < 59;
            pixels[y * size + x] = inside ? Color.white : Color.clear;
        }
        tex.SetPixels(pixels); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 64);
    }

    private Text Label(Transform parent, string value, int size, Vector2 pos, TextAnchor anchor)
    {
        var go = new GameObject(value.Length > 0 ? value : "Label"); go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.AddComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); t.text = value; t.fontSize = size; t.color = Color.white; t.alignment = anchor; t.rectTransform.anchoredPosition = pos; t.fontStyle = FontStyle.Bold;
        return t;
    }

    private GameObject Panel(Transform parent, Color color)
    {
        var go = new GameObject("Panel"); go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.AddComponent<Image>().color = color; return go;
    }

    private GameObject Button(Transform parent, string caption, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject("Button"); go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>(); rt.anchorMin = new Vector2(.5f, 1); rt.anchorMax = new Vector2(.5f, 1); rt.sizeDelta = new Vector2(820, 180); rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>(); img.color = new Color(0.12f, 0.25f, 0.48f, 1);
        var b = go.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(action);
        var text = Label(go.transform, caption, 40, Vector2.zero, TextAnchor.MiddleCenter); text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        return go;
    }
}
