using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Esc ile duraklat menusu: Time.timeScale=0, overlay panel (Devam / Menü / Çıkış).
/// Runtime uGUI kurar. Oyuncu prefab'inda tutulur.
/// </summary>
public class PauseMenu : MonoBehaviour
{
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

    GameObject panel;
    bool paused;

    void Start() { SettingsPanel.EnsureEventSystem(); Build(); panel.SetActive(false); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Toggle();
    }

    void Toggle()
    {
        paused = !paused;
        Time.timeScale = paused ? 0f : 1f;
        panel.SetActive(paused);
    }

    void Resume()
    {
        paused = false; Time.timeScale = 1f; panel.SetActive(false);
    }

    void ToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }

    void Quit()
    {
        Time.timeScale = 1f;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void Build()
    {
        var canvasGO = new GameObject("Pause_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        panel = canvasGO;

        var dim = NewImage("Dim", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(1, 1), new Color(0, 0, 0, 0.65f));
        dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = Vector2.zero; dim.rectTransform.offsetMax = Vector2.zero;

        var title = NewText("Title", canvasGO.transform, new Vector2(0.5f, 0.68f), 72, new Color(0.95f, 0.9f, 0.8f), "PAUSED");
        title.fontStyle = FontStyles.Bold;

        MakeButton("RESUME", canvasGO.transform, new Vector2(0.5f, 0.50f), new Color(0.25f, 0.5f, 0.35f), Resume);
        MakeButton("MENU", canvasGO.transform, new Vector2(0.5f, 0.38f), new Color(0.3f, 0.35f, 0.5f), ToMenu);
        MakeButton("QUIT", canvasGO.transform, new Vector2(0.5f, 0.26f), new Color(0.4f, 0.25f, 0.28f), Quit);
    }

    Image NewImage(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return img;
    }

    TMP_Text NewText(string name, Transform parent, Vector2 anchor, float fontSize, Color color, string text)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = fontSize; t.color = color;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1200, fontSize * 1.4f);
        return t;
    }

    void MakeButton(string label, Transform parent, Vector2 anchor, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var img = NewImage("Btn_" + label, parent, anchor, new Vector2(300, 72), color);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors; colors.highlightedColor = color * 1.3f; colors.pressedColor = color * 0.8f; btn.colors = colors;
        btn.onClick.AddListener(onClick);
        var t = NewText("Label", img.transform, new Vector2(0.5f, 0.5f), 30, Color.white, label);
        t.fontStyle = FontStyles.Bold;
    }
}
