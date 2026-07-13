using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Arena karakter seçimi: 20 hayvanlık ızgara, iki oyuncu ayrı imleçle seçer.
/// Her ikisi de onaylayınca ArenaConfig'e yazar ve arena sahnesini yükler.
/// portraits[i] CreatureDatabase.All[i] ile hizalı (sahnede atanır).
/// </summary>
public class CharacterSelect : MonoBehaviour
{
    public Sprite[] portraits;            // 20, All ile aynı sıra
    public string arenaScene = "MapSelect";
    public string menuScene = "CreatureMenu";
    public int cols = 5;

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

    IReadOnlyList<CreatureDef> defs;
    readonly List<RectTransform> cells = new List<RectTransform>();
    Image p1Cursor, p2Cursor;
    TMP_Text p1Info, p2Info, hint;
    int p1Idx, p2Idx = 4;
    bool p1Ready, p2Ready;
    float cell = 150f;

    void Start()
    {
        SettingsPanel.EnsureEventSystem();
        defs = CreatureDatabase.All;
        Build();
        if (ArenaConfig.P2IsBot) { p2Idx = Random.Range(0, defs.Count); p2Ready = true; }
        if (ArenaConfig.Online) { p2Ready = true; }   // online: yalnız yerel oyuncu (P1) seçer
        Refresh();
    }

    void Update()
    {
        // P1: WASD + F/Space onay, geri Esc(iptal->menu)
        if (!p1Ready)
        {
            if (Input.GetKeyDown(KeyCode.A)) Move(ref p1Idx, -1);
            if (Input.GetKeyDown(KeyCode.D)) Move(ref p1Idx, +1);
            if (Input.GetKeyDown(KeyCode.W)) Move(ref p1Idx, -cols);
            if (Input.GetKeyDown(KeyCode.S)) Move(ref p1Idx, +cols);
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space)) { p1Ready = true; Refresh(); }
        }
        else if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.LeftShift)) { p1Ready = false; Refresh(); }

        // P2: oklar + RightCtrl/Return onay (CPU / online değilse)
        if (!ArenaConfig.P2IsBot && !ArenaConfig.Online && !p2Ready)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)) Move(ref p2Idx, -1);
            if (Input.GetKeyDown(KeyCode.RightArrow)) Move(ref p2Idx, +1);
            if (Input.GetKeyDown(KeyCode.UpArrow)) Move(ref p2Idx, -cols);
            if (Input.GetKeyDown(KeyCode.DownArrow)) Move(ref p2Idx, +cols);
            if (Input.GetKeyDown(KeyCode.RightControl) || Input.GetKeyDown(KeyCode.Return)) { p2Ready = true; Refresh(); }
        }
        else if (!ArenaConfig.P2IsBot && (Input.GetKeyDown(KeyCode.RightControl) || Input.GetKeyDown(KeyCode.RightShift))) { p2Ready = false; Refresh(); }

        if (Input.GetKeyDown(KeyCode.Escape)) SceneManager.LoadScene(menuScene);

        if (p1Ready && p2Ready)
        {
            ArenaConfig.P1 = defs[p1Idx].id;
            if (!ArenaConfig.Online) ArenaConfig.P2 = defs[p2Idx].id;
            // Online: creature seçimi burada yapılır (ArenaConfig.P1), sonra ServicesManager
            // relay lobisi (MPCLobby) → oda oluştur/katıl → NetArena. Yerel: doğrudan arena.
            SceneManager.LoadScene(ArenaConfig.Online ? "MPCLobby" : arenaScene);
        }
    }

    void Move(ref int idx, int delta)
    {
        int n = defs.Count;
        int ni = idx + delta;
        if (ni >= 0 && ni < n) idx = ni;
        Refresh();
    }

    void Refresh()
    {
        if (cells.Count == 0) return;
        p1Cursor.rectTransform.anchoredPosition = cells[p1Idx].anchoredPosition;
        p2Cursor.rectTransform.anchoredPosition = cells[p2Idx].anchoredPosition;
        p1Cursor.color = p1Ready ? new Color(0.3f, 0.9f, 0.5f, 0.9f) : new Color(0.3f, 0.7f, 1f, 0.9f);
        p2Cursor.color = p2Ready ? new Color(0.3f, 0.9f, 0.5f, 0.9f) : new Color(1f, 0.5f, 0.4f, 0.9f);
        p1Info.text = $"<color=#6cf>PLAYER 1</color>  {defs[p1Idx].name}" + (p1Ready ? "  <color=#5e5>READY</color>" : "");
        if (ArenaConfig.Online)
            p2Info.text = "<color=#f86>ONLINE</color>  <size=20>opponent joins in lobby</size>";
        else {
            string p2Label = ArenaConfig.P2IsBot ? "<color=#f86>CPU</color>" : "<color=#f86>PLAYER 2</color>";
            p2Info.text = $"{p2Label}  {defs[p2Idx].name}" + (p2Ready && !ArenaConfig.P2IsBot ? "  <color=#5e5>READY</color>" : "");
        }
        hint.text = "P1: WASD + F select   ·   P2: Arrows + RightCtrl select   ·   Esc: menu";
    }

    void Build()
    {
        var canvasGO = new GameObject("Select_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);

        Text(canvasGO.transform, new Vector2(0.5f, 0.93f), new Vector2(1200, 60), 44, new Color(0.95f, 0.9f, 0.8f), "SELECT CHARACTER").fontStyle = FontStyles.Bold;

        // ızgara kabı (ortalanmış)
        int n = defs.Count;
        int rows = (n + cols - 1) / cols;
        var grid = new GameObject("Grid", typeof(RectTransform));
        grid.transform.SetParent(canvasGO.transform, false);
        var grt = grid.GetComponent<RectTransform>();
        grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f); grt.pivot = new Vector2(0.5f, 0.5f);
        grt.anchoredPosition = new Vector2(0, 20);
        float gw = cols * cell, gh = rows * cell;

        // imleçler (hücrelerin arkasında)
        p1Cursor = Img(grt, new Vector2(cell + 8, cell + 8), new Color(0.3f, 0.7f, 1f, 0.9f));
        p2Cursor = Img(grt, new Vector2(cell + 8, cell + 8), new Color(1f, 0.5f, 0.4f, 0.9f));

        for (int i = 0; i < n; i++)
        {
            int cx = i % cols, cy = i / cols;
            float x = -gw / 2 + cell / 2 + cx * cell;
            float y = gh / 2 - cell / 2 - cy * cell;
            var cellRt = Img(grt, new Vector2(cell - 12, cell - 12), new Color(0.12f, 0.11f, 0.15f, 0.95f)).rectTransform;
            cellRt.anchoredPosition = new Vector2(x, y);
            var port = Img(cellRt, new Vector2(cell - 24, cell - 24), Color.white);
            port.preserveAspect = true;
            if (portraits != null && i < portraits.Length) port.sprite = portraits[i];
            cells.Add(cellRt);
        }

        p1Info = Text(canvasGO.transform, new Vector2(0.25f, 0.08f), new Vector2(700, 40), 28, Color.white, "");
        p2Info = Text(canvasGO.transform, new Vector2(0.75f, 0.08f), new Vector2(700, 40), 28, Color.white, "");
        hint = Text(canvasGO.transform, new Vector2(0.5f, 0.03f), new Vector2(1600, 30), 22, new Color(0.6f, 0.6f, 0.65f), "");
    }

    Image Img(Transform parent, Vector2 size, Color color)
    {
        var go = new GameObject("img", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return img;
    }

    TMP_Text Text(Transform parent, Vector2 anchor, Vector2 size, float fs, Color color, string t)
    {
        var go = new GameObject("txt", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tt = go.AddComponent<TextMeshProUGUI>();
        tt.text = t; tt.fontSize = fs; tt.color = color; tt.alignment = TextAlignmentOptions.Center; tt.raycastTarget = false; tt.richText = true;
        var rt = tt.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return tt;
    }
}
