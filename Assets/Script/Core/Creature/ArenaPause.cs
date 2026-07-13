using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Arena (yerel + online) için her an çalışan Esc/menü overlay'i.
/// Köşede "☰ MENU" butonu + Esc ile RESUME/MENU paneli açılır.
/// Yerel arenada Time.timeScale=0 ile duraklatır; online'da (networked) duraklatmaz.
/// MENU: ağ açıksa NetworkManager.Shutdown; relay akışıysa (ServicesManager) GameOptions'a,
/// değilse creature menüsüne döner.
/// </summary>
public class ArenaPause : MonoBehaviour
{
    public string localMenuScene = "CreatureMenu";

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

    static readonly Color Cream = new Color(0.95f, 0.9f, 0.8f);

    bool online;
    GameObject panel;
    bool open;

    void Start()
    {
        SettingsPanel.EnsureEventSystem();
        online = SceneManager.GetActiveScene().name == "NetArena";
        Build();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Toggle();
    }

    void Toggle()
    {
        open = !open;
        if (panel != null) panel.SetActive(open);
        if (!online) Time.timeScale = open ? 0f : 1f;
    }

    void ToMenu()
    {
        if (!online) Time.timeScale = 1f;
        var nm = NetworkManager.Singleton;
        if (nm != null && nm.IsListening) nm.Shutdown();
        SceneManager.LoadScene(ServicesManager.Instance != null ? "GameOptions" : localMenuScene);
    }

    void Build()
    {
        var canvasGO = new GameObject("ArenaPause_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 500;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);

        // köşe buton (her zaman görünür)
        var corner = MakeButton("Menu (Esc)", canvasGO.transform, new Vector2(0.92f, 0.95f), new Vector2(200, 60),
            new Color(0.16f, 0.16f, 0.2f, 0.9f), 22, Toggle);

        // duraklat overlay (gizli)
        panel = new GameObject("PausePanel", typeof(RectTransform));
        panel.transform.SetParent(canvasGO.transform, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;

        var dim = Img("Dim", panel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0, 0, 0, 0.7f));
        dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.offsetMin = Vector2.zero; dim.rectTransform.offsetMax = Vector2.zero;

        Text(panel.transform, new Vector2(0.5f, 0.62f), new Vector2(900, 100), 64, Cream, "PAUSED").fontStyle = FontStyles.Bold;
        MakeButton("RESUME", panel.transform, new Vector2(0.5f, 0.46f), new Vector2(320, 74), new Color(0.25f, 0.5f, 0.35f), 30, () => { open = false; panel.SetActive(false); if (!online) Time.timeScale = 1f; });
        MakeButton("MENU", panel.transform, new Vector2(0.5f, 0.34f), new Vector2(320, 74), new Color(0.4f, 0.25f, 0.28f), 30, ToMenu);

        panel.SetActive(false);
    }

    Button MakeButton(string label, Transform parent, Vector2 anchor, Vector2 size, Color color, float fs, UnityEngine.Events.UnityAction onClick)
    {
        var img = Img("Btn_" + label, parent, anchor, size, color);
        var btn = img.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
        var c = btn.colors; c.highlightedColor = color * 1.3f; c.pressedColor = color * 0.8f; btn.colors = c;
        btn.onClick.AddListener(onClick);
        var t = Text(img.transform, new Vector2(0.5f, 0.5f), size, fs, Color.white, label); t.fontStyle = FontStyles.Bold;
        return btn;
    }

    Image Img(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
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
