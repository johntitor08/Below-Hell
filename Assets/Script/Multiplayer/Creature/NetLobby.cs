using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Online arena lobisi (NetArena sahnesinde overlay). Host ol / IP ile katıl (yerel/LAN test).
/// Bağlanınca overlay gizlenir. İnternet için sonra ServicesManager (relay) bağlanır.
/// </summary>
public class NetLobby : MonoBehaviour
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

    GameObject root;
    TMP_InputField ipField;
    TMP_Text status;

    void Start()
    {
        SettingsPanel.EnsureEventSystem();
        Build();
    }

    void Update()
    {
        var nm = NetworkManager.Singleton;
        bool connected = nm != null && (nm.IsListening);
        if (root.activeSelf == connected) root.SetActive(!connected);   // bağlanınca gizle
        if (!connected && status != null)
            status.text = "Host → you are the server. Join → host's IP (local: 127.0.0.1)";
    }

    void SetTransport()
    {
        var nm = NetworkManager.Singleton;
        var utp = nm.GetComponent<UnityTransport>();
        string ip = ipField != null && !string.IsNullOrWhiteSpace(ipField.text) ? ipField.text.Trim() : "127.0.0.1";
        if (utp != null) utp.SetConnectionData(ip, 7777);
    }

    void Host()
    {
        SetTransport();
        NetworkManager.Singleton.StartHost();
    }

    void Join()
    {
        SetTransport();
        NetworkManager.Singleton.StartClient();
    }

    void Build()
    {
        var canvasGO = new GameObject("NetLobby_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
        root = canvasGO;

        var dim = Img("Dim", canvasGO.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0, 0, 0, 0.7f));
        dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.offsetMin = Vector2.zero; dim.rectTransform.offsetMax = Vector2.zero;

        Text(canvasGO.transform, new Vector2(0.5f, 0.72f), new Vector2(1000, 60), 44, new Color(0.95f, 0.9f, 0.8f), "ONLINE ARENA").fontStyle = FontStyles.Bold;

        MakeButton("HOST", new Vector2(0.5f, 0.56f), new Color(0.25f, 0.5f, 0.35f), Host);

        // IP alanı (etiket + kutu)
        Text(canvasGO.transform, new Vector2(0.5f, 0.475f), new Vector2(360, 30), 20, new Color(0.7f, 0.7f, 0.75f), "Host IP");
        var fieldBg = Img("IPBg", canvasGO.transform, new Vector2(0.5f, 0.44f), new Vector2(360, 56), new Color(0.15f, 0.15f, 0.18f));
        ipField = fieldBg.gameObject.AddComponent<TMPro.TMP_InputField>();
        var area = Img("TextArea", fieldBg.transform, new Vector2(0.5f, 0.5f), new Vector2(340, 46), new Color(0, 0, 0, 0));
        area.gameObject.AddComponent<RectMask2D>();
        var txt = Text(area.transform, new Vector2(0.5f, 0.5f), new Vector2(320, 46), 26, Color.white, "");
        txt.alignment = TextAlignmentOptions.Center;
        ipField.textViewport = area.rectTransform;
        ipField.textComponent = txt;
        ipField.SetTextWithoutNotify("127.0.0.1");
        ipField.ForceLabelUpdate();

        MakeButton("JOIN", new Vector2(0.5f, 0.32f), new Color(0.3f, 0.35f, 0.5f), Join);
        MakeButton("MENU", new Vector2(0.5f, 0.20f), new Color(0.4f, 0.25f, 0.28f), () => {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
            SceneManager.LoadScene(menuScene);
        });

        status = Text(canvasGO.transform, new Vector2(0.5f, 0.10f), new Vector2(1400, 30), 22, new Color(0.7f, 0.7f, 0.75f), "");
    }

    void MakeButton(string label, Vector2 anchor, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var img = Img("Btn_" + label, root.transform, anchor, new Vector2(320, 74), color);
        var btn = img.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
        var colors = btn.colors; colors.highlightedColor = color * 1.3f; colors.pressedColor = color * 0.8f; btn.colors = colors;
        btn.onClick.AddListener(onClick);
        var t = Text(img.transform, new Vector2(0.5f, 0.5f), new Vector2(320, 74), 30, Color.white, label); t.fontStyle = FontStyles.Bold;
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
        var tt = go.AddComponent<TextMeshProUGUI>(); tt.text = t; tt.fontSize = fs; tt.color = color; tt.alignment = TextAlignmentOptions.Center; tt.raycastTarget = false;
        var rt = tt.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return tt;
    }
}
