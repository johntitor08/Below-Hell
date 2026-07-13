using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Yerel 2 oyuncu arena: iki oyuncu sabit birer hayvan seçer, dövüşür.
/// Ortak savaş çekirdeğini (PlayerController2D + AbilitySystem + EssenceController) yeniden kullanır;
/// dönüşüm kapalı, hasar Damageable üzerinden karşı oyuncuya gider. Best-of-3.
/// </summary>
public class ArenaManager : MonoBehaviour
{
    public GameObject playerPrefab;         // CreaturePlayer.prefab (sahnede atanır)
    public string p1Creature = "11-kirpi";
    public string p2Creature = "05-akrep";
    public Transform p1Spawn, p2Spawn;
    public int winsNeeded = 2;
    public int hpMultiplier = 6;
    public string menuScene = "CreatureMenu";

    [System.Serializable]
    public class Theme { public string name; public Sprite[] layers; }
    public Theme[] themes;                   // sahnede atanır (mezarlık/kar/dağ)

    string mapName = "";
    readonly List<ArenaPlayer> players = new List<ArenaPlayer>();
    Image hp1Fill, hp2Fill;
    TMP_Text score1, score2, centerText;
    bool roundResolving, matchOver, frozen;
    float timer, introTimer;

    static Sprite _ui;
    static Sprite UI()
    {
        if (_ui != null) return _ui;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px); tex.Apply();
        _ui = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return _ui;
    }

    void Start()
    {
        SettingsPanel.EnsureEventSystem();
        // Seçim ekranından gelen karakterler (yoksa varsayılan)
        p1Creature = string.IsNullOrEmpty(ArenaConfig.P1) ? p1Creature : ArenaConfig.P1;
        p2Creature = string.IsNullOrEmpty(ArenaConfig.P2) ? p2Creature : ArenaConfig.P2;
        BuildMap();
        BuildUI();
        SpawnPlayer(1, p1Creature, p1Spawn ? p1Spawn.position : new Vector3(-6, -1, 0), 1);
        SpawnPlayer(2, p2Creature, p2Spawn ? p2Spawn.position : new Vector3(6, -1, 0), -1);
        if (ArenaConfig.P2IsBot && players.Count >= 2)
            players[1].gameObject.AddComponent<ArenaBot>();   // P2 = CPU
        StartRound();
    }

    void SpawnPlayer(int idx, string creatureId, Vector3 pos, int facing)
    {
        var go = Instantiate(playerPrefab, pos, Quaternion.identity);
        go.name = "ArenaPlayer" + idx;

        // macera-özel bileşenleri kapat + Awake'de kurdukları Canvas'ları temizle
        StripComponent(go, "CreatureHUD");
        StripComponent(go, "RadialFormMenu");
        StripComponent(go, "PauseMenu");
        foreach (Transform child in go.transform)
            if (child.name.EndsWith("_Canvas")) Destroy(child.gameObject);

        // girdi haritası
        var pin = go.GetComponent<PlayerInput>();
        if (pin == null) pin = go.AddComponent<PlayerInput>();
        pin.mode = PlayerInput.Mode.Keys;
        if (idx == 1)
        {
            pin.kLeft = KeyCode.A; pin.kRight = KeyCode.D; pin.kUp = KeyCode.W; pin.kDown = KeyCode.S;
            pin.kJump = KeyCode.Space; pin.kAbility = KeyCode.F; pin.kAbility2 = KeyCode.G;
            pin.kSpecial = KeyCode.C; pin.kClimb = KeyCode.LeftShift; pin.kAttack = KeyCode.LeftAlt;
        }
        else
        {
            pin.kLeft = KeyCode.LeftArrow; pin.kRight = KeyCode.RightArrow; pin.kUp = KeyCode.UpArrow; pin.kDown = KeyCode.DownArrow;
            pin.kJump = KeyCode.RightShift; pin.kAbility = KeyCode.RightControl; pin.kAbility2 = KeyCode.Keypad0;
            pin.kSpecial = KeyCode.Keypad1; pin.kClimb = KeyCode.Keypad2; pin.kAttack = KeyCode.Keypad3;
        }

        // form kilitle (dönüşüm yok)
        var ec = go.GetComponent<EssenceController>();
        ec.autoStartForm = false; ec.debugHotkeys = false; ec.drawDebugHud = false;
        ec.ForceForm(creatureId);

        // dövüş canı
        var def = CreatureDatabase.Get(creatureId);
        var dmg = go.AddComponent<Damageable>();
        dmg.maxHp = Mathf.Max(1, (def != null ? def.hp : 5) * hpMultiplier);
        dmg.hp = dmg.maxHp; dmg.deactivateOnDeath = false; dmg.showPopup = true;

        // baslangic yonu
        var ctrl = go.GetComponent<PlayerController2D>();
        var vis = go.transform.Find("Visual");
        if (vis != null) { var s = vis.localScale; s.x = Mathf.Abs(s.x) * facing; vis.localScale = s; }

        var ap = go.AddComponent<ArenaPlayer>();
        ap.index = idx; ap.hp = dmg; ap.spawn = pos; ap.creatureName = def != null ? def.name : creatureId;
        players.Add(ap);
    }

    void StripComponent(GameObject go, string typeName)
    {
        foreach (var mb in go.GetComponents<MonoBehaviour>())
            if (mb.GetType().Name == typeName) Destroy(mb);
    }

    // ---------------- Rastgele harita (tema + platform düzeni) ----------------
    static readonly Vector4[][] Layouts = new Vector4[][]
    {
        // simetrik
        new[]{ new Vector4(0,-4,26,1), new Vector4(-6,-1,4,0.5f), new Vector4(6,-1,4,0.5f), new Vector4(0,1.5f,4,0.5f) },
        // basamaklı
        new[]{ new Vector4(0,-4,26,1), new Vector4(-8,-1.5f,3,0.5f), new Vector4(-3,0.5f,3,0.5f), new Vector4(3,0.5f,3,0.5f), new Vector4(8,-1.5f,3,0.5f) },
        // sütunlar
        new[]{ new Vector4(0,-4,26,1), new Vector4(-9,-1,2.5f,0.5f), new Vector4(0,-1,2.5f,0.5f), new Vector4(9,-1,2.5f,0.5f), new Vector4(-4.5f,1.6f,2.5f,0.5f), new Vector4(4.5f,1.6f,2.5f,0.5f) },
    };
    static readonly string[] LayoutNames = { "Symmetric", "Steps", "Pillars" };

    void BuildMap()
    {
        int groundLayer = LayerMask.NameToLayer("Ground");
        var mapRoot = new GameObject("ArenaMap");
        var stone = new Color(0.5f, 0.47f, 0.52f);

        // tema (parallax) — seçili ya da rastgele
        if (themes != null && themes.Length > 0)
        {
            int ti = ArenaConfig.ThemeIndex >= 0 && ArenaConfig.ThemeIndex < themes.Length
                ? ArenaConfig.ThemeIndex : Random.Range(0, themes.Length);
            var theme = themes[ti];
            mapName = theme.name;
            if (theme.layers != null)
                for (int i = 0; i < theme.layers.Length; i++)
                {
                    if (theme.layers[i] == null) continue;
                    var go = new GameObject($"BG_{i}");
                    go.transform.SetParent(mapRoot.transform);
                    go.transform.position = new Vector3(0, 0.5f, i);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = theme.layers[i]; sr.sortingOrder = -100 + i;
                }
        }

        // platform düzeni — rastgele
        int li = Random.Range(0, Layouts.Length);
        mapName = (string.IsNullOrEmpty(mapName) ? "" : mapName + " · ") + LayoutNames[li];
        foreach (var p in Layouts[li])
        {
            var go = new GameObject("Plat");
            go.transform.SetParent(mapRoot.transform);
            go.layer = groundLayer; go.transform.position = new Vector3(p.x, p.y, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = UI(); sr.drawMode = SpriteDrawMode.Sliced; sr.size = new Vector2(p.z, p.w); sr.color = stone; sr.sortingOrder = 1;
            var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(p.z, p.w);
        }
    }

    void StartRound()
    {
        roundResolving = false;
        Time.timeScale = 1f;
        foreach (var ap in players)
        {
            ap.hp.hp = ap.hp.maxHp;
            ap.transform.position = ap.spawn;
            var rb = ap.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
        // round başlangıç sayacı: oyuncular dondurulur (3.6 = "3-2-1" + kısa "DÖVÜŞ!")
        frozen = true; introTimer = 3.6f;
        SetControlEnabled(false);
    }

    void SetControlEnabled(bool on)
    {
        foreach (var ap in players)
        {
            foreach (var mb in ap.GetComponents<MonoBehaviour>())
            {
                var n = mb.GetType().Name;
                if (n == "PlayerController2D" || n == "AbilitySystem") mb.enabled = on;
            }
            if (!on) { var rb = ap.GetComponent<Rigidbody2D>(); if (rb != null) rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); }
        }
    }

    void Update()
    {
        if (players.Count < 2) return;

        // can barları
        if (hp1Fill != null) hp1Fill.fillAmount = (float)players[0].hp.hp / players[0].hp.maxHp;
        if (hp2Fill != null) hp2Fill.fillAmount = (float)players[1].hp.hp / players[1].hp.maxHp;

        // round başlangıç sayacı (oyuncular donuk)
        if (frozen)
        {
            introTimer -= Time.unscaledDeltaTime;
            if (introTimer > 0.6f)
                centerText.text = $"<size=110>{Mathf.Clamp(Mathf.CeilToInt(introTimer - 0.6f), 1, 3)}</size>";
            else
                centerText.text = "<color=#7f7><size=80>FIGHT!</size></color>";
            if (introTimer <= 0f) { frozen = false; centerText.text = ""; SetControlEnabled(true); }
            return;
        }

        // void'e düşme = KO
        foreach (var ap in players)
            if (ap.transform.position.y < -14f && ap.hp.hp > 0) ap.hp.hp = 0;

        if (matchOver)
        {
            if (Input.GetKeyDown(KeyCode.R)) { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
            // Esc→menü artık ArenaPause overlay'inde (her an çalışır, maç bitmese de).
            return;
        }

        if (roundResolving)
        {
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f) StartRound();
            return;
        }

        // KO kontrol
        var p1 = players[0]; var p2 = players[1];
        bool d1 = p1.IsDown, d2 = p2.IsDown;
        if (d1 || d2)
        {
            ArenaPlayer winner = d1 && d2 ? null : (d1 ? p2 : p1);
            if (winner != null) winner.roundWins++;
            UpdateScores();
            SetControlEnabled(false);          // dövüş durur

            if (winner != null && winner.roundWins >= winsNeeded)
            {
                matchOver = true; Time.timeScale = 1f;
                centerText.text = $"{winner.creatureName} (Player {winner.index}) WINS!\n<size=22>R: rematch · Esc: menu</size>";
            }
            else
            {
                roundResolving = true; timer = 2f; Time.timeScale = 0.4f;   // KO ağır çekim
                centerText.text = winner != null ? $"Player {winner.index} wins the round!" : "Draw!";
            }
        }
    }

    void UpdateScores()
    {
        if (players.Count < 2) return;
        if (score1 != null) score1.text = new string('●', players[0].roundWins) + new string('○', Mathf.Max(0, winsNeeded - players[0].roundWins));
        if (score2 != null) score2.text = new string('●', players[1].roundWins) + new string('○', Mathf.Max(0, winsNeeded - players[1].roundWins));
    }

    // ---------------- UI ----------------
    void BuildUI()
    {
        var canvasGO = new GameObject("Arena_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);

        var d1def = CreatureDatabase.Get(p1Creature); var d2def = CreatureDatabase.Get(p2Creature);
        string n1 = d1def != null ? d1def.name : p1Creature; string n2 = d2def != null ? d2def.name : p2Creature;
        // P1 sol
        Text(canvasGO.transform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 34), 26, new Color(0.6f, 0.9f, 1f), TextAlignmentOptions.Left, "P1 · " + n1);
        Img(canvasGO.transform, new Vector2(0, 1), new Vector2(40, -66), new Vector2(500, 26), new Color(0.1f, 0.03f, 0.04f, 0.9f), new Vector2(0, 1));
        hp1Fill = Img(canvasGO.transform, new Vector2(0, 1), new Vector2(40, -66), new Vector2(500, 26), new Color(0.85f, 0.25f, 0.28f), new Vector2(0, 1));
        hp1Fill.type = Image.Type.Filled; hp1Fill.fillMethod = Image.FillMethod.Horizontal; hp1Fill.fillOrigin = 0;
        score1 = Text(canvasGO.transform, new Vector2(0, 1), new Vector2(40, -96), new Vector2(400, 30), 24, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.Left, "");

        // P2 sağ
        Text(canvasGO.transform, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(400, 34), 26, new Color(1f, 0.7f, 0.6f), TextAlignmentOptions.Right, (ArenaConfig.P2IsBot ? "CPU · " : "P2 · ") + n2);
        Img(canvasGO.transform, new Vector2(1, 1), new Vector2(-40, -66), new Vector2(500, 26), new Color(0.1f, 0.03f, 0.04f, 0.9f), new Vector2(1, 1));
        hp2Fill = Img(canvasGO.transform, new Vector2(1, 1), new Vector2(-40, -66), new Vector2(500, 26), new Color(0.85f, 0.25f, 0.28f), new Vector2(1, 1));
        hp2Fill.type = Image.Type.Filled; hp2Fill.fillMethod = Image.FillMethod.Horizontal; hp2Fill.fillOrigin = 1;
        score2 = Text(canvasGO.transform, new Vector2(1, 1), new Vector2(-40, -96), new Vector2(400, 30), 24, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.Right, "");

        centerText = Text(canvasGO.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 140), 44, Color.white, TextAlignmentOptions.Center, "");
        centerText.fontStyle = FontStyles.Bold; centerText.richText = true;

        Text(canvasGO.transform, new Vector2(0.5f, 0.97f), Vector2.zero, new Vector2(900, 30), 22, new Color(0.75f, 0.7f, 0.8f), TextAlignmentOptions.Center, "Map: " + mapName);

        UpdateScores();
    }

    Image Img(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Vector2 pivot)
    {
        var go = new GameObject("bar", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
        return img;
    }

    TMP_Text Text(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float fs, Color color, TextAlignmentOptions align, string t)
    {
        var go = new GameObject("txt", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tt = go.AddComponent<TextMeshProUGUI>();
        tt.text = t; tt.fontSize = fs; tt.color = color; tt.alignment = align; tt.raycastTarget = false; tt.enableWordWrapping = false;
        var rt = tt.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(anchor.x, anchor.y); rt.anchoredPosition = pos; rt.sizeDelta = size;
        return tt;
    }
}
