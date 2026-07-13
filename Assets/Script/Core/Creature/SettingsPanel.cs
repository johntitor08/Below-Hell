using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Ayarlar paneli: müzik + SFX ses kaydırıcıları (PlayerPrefs'e kalıcı). Menü/duraklat açar.
/// Kendi Canvas'ini kurar; Open()/Close() ile gosterilir.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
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

    GameObject root;
    TMP_Text musicVal, sfxVal;

    void Awake()
    {
        EnsureEventSystem();
        Build();
        root.SetActive(false);
    }

    public static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    public void Open() { root.SetActive(true); }
    public void Close() { root.SetActive(false); }

    void Build()
    {
        var canvasGO = new GameObject("Settings_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 400;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        root = canvasGO;

        var dim = Img("Dim", canvasGO.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0, 0, 0, 0.7f));
        dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = Vector2.zero; dim.rectTransform.offsetMax = Vector2.zero;

        var panel = Img("Panel", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(720, 420), new Color(0.1f, 0.09f, 0.12f, 0.97f));

        Text("Title", panel.transform, new Vector2(0.5f, 0.86f), new Vector2(680, 60), 42, new Color(0.95f, 0.9f, 0.8f), "SETTINGS").fontStyle = FontStyles.Bold;

        musicVal = MakeSliderRow(panel.transform, 0.60f, "Music", GameSettings.MusicVolume, v => { GameSettings.MusicVolume = v; UpdateLabel(musicVal, v); });
        sfxVal = MakeSliderRow(panel.transform, 0.40f, "Sound (SFX)", GameSettings.SfxVolume, v => { GameSettings.SfxVolume = v; UpdateLabel(sfxVal, v); });

        var closeImg = Img("Btn_Close", panel.transform, new Vector2(0.5f, 0.14f), new Vector2(240, 64), new Color(0.3f, 0.35f, 0.5f));
        var btn = closeImg.gameObject.AddComponent<Button>(); btn.targetGraphic = closeImg;
        btn.onClick.AddListener(Close);
        Text("CloseLbl", closeImg.transform, new Vector2(0.5f, 0.5f), new Vector2(240, 64), 28, Color.white, "CLOSE").fontStyle = FontStyles.Bold;
    }

    void UpdateLabel(TMP_Text t, float v) { if (t != null) t.text = Mathf.RoundToInt(v * 100) + "%"; }

    TMP_Text MakeSliderRow(Transform parent, float anchorY, string label, float init, System.Action<float> onChanged)
    {
        Text("L_" + label, parent, new Vector2(0.22f, anchorY), new Vector2(220, 40), 26, new Color(0.85f, 0.85f, 0.9f), label);

        // track
        var track = Img("Track_" + label, parent, new Vector2(0.55f, anchorY), new Vector2(320, 20), new Color(0.05f, 0.05f, 0.08f, 1f));
        var fill = Img("Fill_" + label, track.transform, new Vector2(0, 0.5f), Vector2.zero, new Color(0.3f, 0.7f, 0.9f));
        // fill'i stretch-left yap
        var fr = fill.rectTransform; fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(init, 1);
        fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero; fr.pivot = new Vector2(0.5f, 0.5f);

        var ss = track.gameObject.AddComponent<SimpleSlider>();
        ss.track = track.rectTransform; ss.fill = fr; ss.value = init;
        ss.onChanged = onChanged;

        var valTxt = Text("V_" + label, parent, new Vector2(0.85f, anchorY), new Vector2(90, 40), 24, new Color(0.4f, 0.85f, 1f), Mathf.RoundToInt(init * 100) + "%");
        return valTxt;
    }

    Image Img(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return img;
    }

    TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 size, float fontSize, Color color, string text)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = fontSize; t.color = color;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return t;
    }
}
