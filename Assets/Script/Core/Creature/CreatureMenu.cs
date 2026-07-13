using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Creature-mode ana menusu (mevcut oyun MainMenu'sunden ayri). Runtime uGUI kurar:
/// baslik + Basla (Bolum 1'i yukler) + Cikis. Parallax arka plan sahnede.
/// </summary>
public class CreatureMenu : MonoBehaviour
{
    public string firstLevel = "CreatureTest";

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

    SettingsPanel settings;

    void Start()
    {
        SettingsPanel.EnsureEventSystem();
        settings = gameObject.AddComponent<SettingsPanel>();
        Build();
    }

    void Build()
    {
        var canvasGO = new GameObject("Menu_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var dim = NewImage("Dim", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(1, 1), new Color(0, 0, 0, 0.35f));
        Stretch(dim.rectTransform);

        var title = NewText("Title", canvasGO.transform, new Vector2(0.5f, 0.72f), 92, new Color(0.95f, 0.9f, 0.8f), "TRANSFORM");
        title.fontStyle = FontStyles.Bold;
        NewText("Sub", canvasGO.transform, new Vector2(0.5f, 0.63f), 30, new Color(0.75f, 0.7f, 0.8f),
            "Collect Essence · become the beast · descend");

        bool hasSave = GameProgress.HasSave;
        float y = hasSave ? 0.66f : 0.60f;
        float dy = 0.092f;

        if (hasSave)
        {
            MakeButton("CONTINUE", canvasGO.transform, new Vector2(0.5f, y), new Color(0.25f, 0.5f, 0.4f), () => {
                string scene = GameProgress.LoadSave();
                if (!string.IsNullOrEmpty(scene)) SceneManager.LoadScene(scene);
            });
            y -= dy;
        }

        MakeButton(hasSave ? "ADVENTURE (NEW)" : "ADVENTURE", canvasGO.transform, new Vector2(0.5f, y), new Color(0.25f, 0.5f, 0.35f), () => {
            GameProgress.Reset();
            GameProgress.ClearSave();
            SceneManager.LoadScene(firstLevel);
        });
        y -= dy;
        MakeButton("ARENA · 2 PLAYERS", canvasGO.transform, new Vector2(0.5f, y), new Color(0.5f, 0.3f, 0.4f), () => {
            ArenaConfig.P2IsBot = false; ArenaConfig.Online = false;
            SceneManager.LoadScene("CharacterSelect");
        });
        y -= dy;
        MakeButton("ARENA · VS CPU", canvasGO.transform, new Vector2(0.5f, y), new Color(0.5f, 0.35f, 0.3f), () => {
            ArenaConfig.P2IsBot = true; ArenaConfig.Online = false;
            SceneManager.LoadScene("CharacterSelect");
        });
        y -= dy;
        MakeButton("ARENA · ONLINE", canvasGO.transform, new Vector2(0.5f, y), new Color(0.35f, 0.3f, 0.5f), () => {
            ArenaConfig.P2IsBot = false; ArenaConfig.Online = true;
            SceneManager.LoadScene("CharacterSelect");
        });
        y -= dy;
        MakeButton("SETTINGS", canvasGO.transform, new Vector2(0.5f, y), new Color(0.3f, 0.35f, 0.5f), () => {
            if (settings != null) settings.Open();
        });
        y -= dy;
        MakeButton("QUIT", canvasGO.transform, new Vector2(0.5f, y), new Color(0.4f, 0.25f, 0.28f), () => {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        });

        NewText("Hint", canvasGO.transform, new Vector2(0.5f, 0.10f), 22, new Color(0.6f, 0.6f, 0.65f),
            "A/D run · Space jump · 1/2/3 transform · F/G ability · Q drop");
    }

    Image NewImage(string name, Transform parent, Vector2 anchorCenter, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchorCenter; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        return img;
    }

    TMP_Text NewText(string name, Transform parent, Vector2 anchorCenter, float fontSize, Color color, string text)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = fontSize; t.color = color;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchorCenter; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1400, fontSize * 1.4f);
        return t;
    }

    void MakeButton(string label, Transform parent, Vector2 anchorCenter, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var img = NewImage("Btn_" + label, parent, anchorCenter, new Vector2(320, 80), color);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors; colors.highlightedColor = color * 1.3f; colors.pressedColor = color * 0.8f; btn.colors = colors;
        btn.onClick.AddListener(onClick);
        var t = NewText("Label", img.transform, new Vector2(0.5f, 0.5f), 34, Color.white, label);
        t.fontStyle = FontStyles.Bold;
    }

    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
}
