using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Harita seçimi: 4 seçenek (Mezarlık/Kar/Dağ/Rastgele). P1 seçer, arena yüklenir.
/// previews[i] tema i'nin önizleme sprite'ı (sahnede atanır).
/// </summary>
public class MapSelect : MonoBehaviour
{
    public Sprite[] previews;             // 3 tema önizlemesi (Mezarlık/Kar/Dağ)
    public string arenaScene = "CreatureArena";
    public string menuScene = "CreatureMenu";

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

    readonly string[] names = { "Graveyard", "Snow", "Mountain", "Random" };
    readonly int[] values = { 0, 1, 2, -1 };
    readonly List<RectTransform> tiles = new List<RectTransform>();
    Image cursor;
    int sel;

    void Start() { SettingsPanel.EnsureEventSystem(); Build(); Refresh(); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) { sel = Mathf.Max(0, sel - 1); Refresh(); }
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) { sel = Mathf.Min(names.Length - 1, sel + 1); Refresh(); }
        if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.RightControl))
        {
            ArenaConfig.ThemeIndex = values[sel];
            SceneManager.LoadScene(arenaScene);
        }
        if (Input.GetKeyDown(KeyCode.Escape)) SceneManager.LoadScene(menuScene);
    }

    void Refresh()
    {
        if (cursor != null && sel < tiles.Count) cursor.rectTransform.anchoredPosition = tiles[sel].anchoredPosition;
    }

    void Build()
    {
        var canvasGO = new GameObject("Map_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);

        Text(canvasGO.transform, new Vector2(0.5f, 0.86f), new Vector2(1000, 60), 44, new Color(0.95f, 0.9f, 0.8f), "SELECT MAP").fontStyle = FontStyles.Bold;

        var row = new GameObject("Row", typeof(RectTransform)); row.transform.SetParent(canvasGO.transform, false);
        var rrt = row.GetComponent<RectTransform>(); rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f); rrt.pivot = new Vector2(0.5f, 0.5f);
        float tile = 340f, gap = 30f, total = names.Length * tile + (names.Length - 1) * gap;

        cursor = Img(rrt, new Vector2(tile + 12, tile * 0.62f + 12), new Color(0.3f, 0.7f, 1f, 0.9f));

        for (int i = 0; i < names.Length; i++)
        {
            float x = -total / 2 + tile / 2 + i * (tile + gap);
            var t = Img(rrt, new Vector2(tile, tile * 0.62f), new Color(0.12f, 0.11f, 0.15f, 0.95f)).rectTransform;
            t.anchoredPosition = new Vector2(x, 0);
            var img = Img(t, new Vector2(tile - 20, tile * 0.62f - 60), new Color(0.2f, 0.2f, 0.24f));
            img.rectTransform.anchoredPosition = new Vector2(0, 26);
            if (i < 3 && previews != null && i < previews.Length && previews[i] != null) { img.sprite = previews[i]; img.color = Color.white; }
            else if (i == 3) { img.color = new Color(0.3f, 0.25f, 0.35f); }
            Text(t, new Vector2(0.5f, 0f), new Vector2(tile, 40), 26, Color.white, names[i]).rectTransform.anchoredPosition = new Vector2(0, 24);
            tiles.Add(t);
        }

        Text(canvasGO.transform, new Vector2(0.5f, 0.12f), new Vector2(1400, 30), 24, new Color(0.7f, 0.7f, 0.75f), "A/D or arrows · select · F/Enter confirm · Esc menu");
    }

    Image Img(Transform parent, Vector2 size, Color color)
    {
        var go = new GameObject("img", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color; img.preserveAspect = true;
        var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return img;
    }

    TMP_Text Text(Transform parent, Vector2 anchor, Vector2 size, float fs, Color color, string t)
    {
        var go = new GameObject("txt", typeof(RectTransform)); go.transform.SetParent(parent, false);
        var tt = go.AddComponent<TextMeshProUGUI>(); tt.text = t; tt.fontSize = fs; tt.color = color;
        tt.alignment = TextAlignmentOptions.Center; tt.raycastTarget = false;
        var rt = tt.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return tt;
    }
}
