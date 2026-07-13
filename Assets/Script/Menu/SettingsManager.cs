using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Settings screen. Builds a functional options panel at runtime (Master / Music / SFX
/// volume sliders, Quality &amp; Resolution cyclers, VSync &amp; Fullscreen toggles) wired to
/// GameSettings (PlayerPrefs, applied globally). Back returns to MainMenu.
/// </summary>
public class SettingsManager : MonoBehaviour
{
    private UserManager userManager;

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
    static readonly Color PanelDark = new Color(0.1f, 0.09f, 0.12f, 0.97f);
    static readonly Color Accent = new Color(0.3f, 0.6f, 0.45f);
    static readonly Color BtnDark = new Color(0.2f, 0.2f, 0.26f, 1f);

    // resolution options (distinct WxH)
    readonly List<Vector2Int> resOptions = new List<Vector2Int>();
    int resIndex;
    TMP_Text resValue;

    private void Start()
    {
        var ud = GameObject.Find("UserData");
        if (ud != null) userManager = ud.GetComponent<UserManager>();

        GameSettings.Apply();
        Build();
    }

    public void Back()
    {
        SceneManager.LoadScene("MainMenu");
    }

    void Build()
    {
        var canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null) return;
        if (canvasGO.transform.Find("OptionsPanel") != null) return;

        var panel = Img("OptionsPanel", canvasGO.transform, new Vector2(0.5f, 0.4f), new Vector2(820, 600), PanelDark);

        MakeSliderRow(panel.transform, 0.90f, "Master Volume", GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
        MakeSliderRow(panel.transform, 0.78f, "Music", GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
        MakeSliderRow(panel.transform, 0.66f, "Sound (SFX)", GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);

        // Quality cycler
        string[] qNames = QualitySettings.names;
        MakeCyclerRow(panel.transform, 0.52f, "Quality", qNames, GameSettings.QualityLevel,
            i => qNames[Mathf.Clamp(i, 0, qNames.Length - 1)],
            i => GameSettings.QualityLevel = i, qNames.Length);

        // Resolution cycler
        BuildResOptions();
        string[] resLabels = new string[resOptions.Count];
        for (int i = 0; i < resOptions.Count; i++) resLabels[i] = resOptions[i].x + " x " + resOptions[i].y;
        MakeCyclerRow(panel.transform, 0.40f, "Resolution", resLabels, resIndex,
            i => resLabels.Length > 0 ? resLabels[Mathf.Clamp(i, 0, resLabels.Length - 1)] : "-",
            i => { resIndex = i; var r = resOptions[i]; GameSettings.SetResolution(r.x, r.y); }, Mathf.Max(1, resOptions.Count));

        MakeToggleRow(panel.transform, 0.26f, "VSync", GameSettings.VSync, v => GameSettings.VSync = v);
        MakeToggleRow(panel.transform, 0.12f, "Fullscreen", GameSettings.Fullscreen, v => GameSettings.Fullscreen = v);
    }

    void BuildResOptions()
    {
        resOptions.Clear();
        var seen = new HashSet<long>();
        foreach (var r in Screen.resolutions)
        {
            long key = ((long)r.width << 20) | (uint)r.height;
            if (seen.Add(key)) resOptions.Add(new Vector2Int(r.width, r.height));
        }
        if (resOptions.Count == 0)
            resOptions.Add(new Vector2Int(Screen.width, Screen.height));

        int curW = GameSettings.ResWidth > 0 ? GameSettings.ResWidth : Screen.width;
        int curH = GameSettings.ResHeight > 0 ? GameSettings.ResHeight : Screen.height;
        resIndex = 0;
        for (int i = 0; i < resOptions.Count; i++)
            if (resOptions[i].x == curW && resOptions[i].y == curH) { resIndex = i; break; }
    }

    void MakeSliderRow(Transform parent, float anchorY, string label, float init, System.Action<float> onChanged)
    {
        Text("L_" + label, parent, new Vector2(0.20f, anchorY), new Vector2(280, 40), 26, TextAlignmentOptions.Left, Cream, label);

        var track = Img("Track_" + label, parent, new Vector2(0.56f, anchorY), new Vector2(300, 18), new Color(0.05f, 0.05f, 0.08f, 1f));
        var slider = track.gameObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f; slider.maxValue = 1f; slider.wholeNumbers = false;

        var fill = Img("Fill_" + label, track.transform, new Vector2(0.5f, 0.5f), new Vector2(300, 18), Accent);
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = Vector2.zero; fill.rectTransform.offsetMax = Vector2.zero;

        var handle = Img("Handle_" + label, track.transform, new Vector2(0.5f, 0.5f), new Vector2(26, 34), Cream);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.SetValueWithoutNotify(init);

        var valLabel = Text("V_" + label, parent, new Vector2(0.86f, anchorY), new Vector2(120, 40), 24, TextAlignmentOptions.Left, Cream, Pct(init));
        slider.onValueChanged.AddListener(v => { onChanged(v); valLabel.text = Pct(v); });
    }

    void MakeCyclerRow(Transform parent, float anchorY, string label, string[] options, int index,
        System.Func<int, string> labelFor, System.Action<int> onChanged, int count)
    {
        Text("L_" + label, parent, new Vector2(0.20f, anchorY), new Vector2(280, 40), 26, TextAlignmentOptions.Left, Cream, label);

        int cur = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));
        var value = Text("V_" + label, parent, new Vector2(0.62f, anchorY), new Vector2(240, 40), 24, TextAlignmentOptions.Center, Cream, labelFor(cur));
        if (label == "Resolution") resValue = value;

        System.Action<int> step = dir =>
        {
            if (count <= 0) return;
            cur = (cur + dir + count) % count;
            value.text = labelFor(cur);
            onChanged(cur);
        };

        MakeButton("Prev_" + label, parent, new Vector2(0.48f, anchorY), "<", () => step(-1));
        MakeButton("Next_" + label, parent, new Vector2(0.76f, anchorY), ">", () => step(+1));
    }

    void MakeToggleRow(Transform parent, float anchorY, string label, bool init, System.Action<bool> onChanged)
    {
        Text("L_" + label, parent, new Vector2(0.20f, anchorY), new Vector2(280, 40), 26, TextAlignmentOptions.Left, Cream, label);

        var box = Img("Box_" + label, parent, new Vector2(0.56f, anchorY), new Vector2(40, 40), new Color(0.05f, 0.05f, 0.08f, 1f));
        var toggle = box.gameObject.AddComponent<Toggle>();
        toggle.transition = Selectable.Transition.None;
        toggle.targetGraphic = box;

        var check = Img("Check_" + label, box.transform, new Vector2(0.5f, 0.5f), new Vector2(26, 26), Accent);
        toggle.graphic = check;
        toggle.SetIsOnWithoutNotify(init);
        check.gameObject.SetActive(init);
        toggle.onValueChanged.AddListener(v => { onChanged(v); check.gameObject.SetActive(v); });
    }

    void MakeButton(string name, Transform parent, Vector2 anchor, string label, UnityEngine.Events.UnityAction onClick)
    {
        var img = Img(name, parent, anchor, new Vector2(48, 48), BtnDark);
        var btn = img.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
        var c = btn.colors; c.highlightedColor = new Color(0.35f, 0.35f, 0.42f, 1f); c.pressedColor = new Color(0.15f, 0.15f, 0.2f, 1f); btn.colors = c;
        btn.onClick.AddListener(onClick);
        var t = Text("lbl", img.transform, new Vector2(0.5f, 0.5f), new Vector2(48, 48), 30, TextAlignmentOptions.Center, Cream, label);
        t.fontStyle = FontStyles.Bold;
    }

    Image Img(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return img;
    }

    TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 size, float fs, TextAlignmentOptions align, Color color, string t)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tt = go.AddComponent<TextMeshProUGUI>();
        tt.text = t; tt.fontSize = fs; tt.color = color; tt.alignment = align; tt.raycastTarget = false;
        var rt = tt.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return tt;
    }

    static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";
}
