using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Radyal dönüşüm menüsü: Tab basılı tut → 20 form çarkı (ikon + Öz maliyeti),
/// fare yönüyle seç, bırak → o forma dönüş. Karşılanamayan formlar soluk.
/// Açıkken zaman yavaşlar (bullet-time). Player prefab'inda.
/// </summary>
public class RadialFormMenu : MonoBehaviour
{
    public KeyCode openKey = KeyCode.Tab;
    public float radius = 340f;
    public float deadzone = 70f;
    public float slowTime = 0.2f;

    EssenceController essence;
    GameObject root;
    TMP_Text centerText;

    class Item { public string id; public CreatureDef def; public Image portrait; public Image ring; public RectTransform rt; public TMP_Text cost; }
    readonly List<Item> items = new List<Item>();

    int selected = -1;
    bool open;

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

    void Awake()
    {
        essence = GetComponent<EssenceController>();
        Build();
        root.SetActive(false);
    }

    void Start()
    {
        // Form icons come from EssenceController.spriteLookup, which is built in its Awake.
        // Awake order between components on the same object is undefined, so (re)assign the
        // portraits here in Start (after all Awakes) — otherwise they render as blank squares.
        if (essence == null) return;
        foreach (var it in items)
            if (it.portrait != null)
                it.portrait.sprite = essence.GetFormSprite(it.id);
    }

    void Build()
    {
        var canvasGO = new GameObject("Radial_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 250;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        root = canvasGO;

        // karartma
        var dim = MakeImage("Dim", canvasGO.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0, 0, 0, 0.55f));
        dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = Vector2.zero; dim.rectTransform.offsetMax = Vector2.zero;

        // merkez cember + yazi
        var hub = MakeImage("Hub", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(150, 150), new Color(0.1f, 0.09f, 0.12f, 0.9f));
        centerText = MakeText("Center", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(300, 90), 26, Color.white);

        var all = CreatureDatabase.All;
        int n = all.Count;
        for (int i = 0; i < n; i++)
        {
            var def = all[i];
            float a = (90f - i * (360f / n)) * Mathf.Deg2Rad;
            Vector2 pos = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;

            var ring = MakeImage($"Ring_{i}", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(96, 96), new Color(0.15f, 0.15f, 0.2f, 0.9f));
            ring.rectTransform.anchoredPosition = pos;

            var portrait = MakeImage($"P_{i}", ring.transform, new Vector2(0.5f, 0.5f), new Vector2(78, 78), Color.white);
            portrait.preserveAspect = true;
            portrait.sprite = essence != null ? essence.GetFormSprite(def.id) : null;

            var cost = MakeText($"C_{i}", ring.transform, new Vector2(0.5f, 0f), new Vector2(96, 26), 18, new Color(0.4f, 0.85f, 1f));
            cost.text = def.ozCost.ToString();
            cost.fontStyle = FontStyles.Bold;

            items.Add(new Item { id = def.id, def = def, portrait = portrait, ring = ring, rt = ring.rectTransform, cost = cost });
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(openKey)) OpenMenu();
        if (open)
        {
            UpdateSelection();
            if (Input.GetKeyUp(openKey)) CloseMenu(true);
        }
    }

    void OpenMenu()
    {
        open = true;
        root.SetActive(true);
        Time.timeScale = slowTime;
        RefreshAffordability();
    }

    void CloseMenu(bool confirm)
    {
        open = false;
        root.SetActive(false);
        Time.timeScale = 1f;
        if (confirm && selected >= 0 && essence != null)
            essence.TryTransform(items[selected].id);
        selected = -1;
    }

    void RefreshAffordability()
    {
        if (essence == null) return;
        string fb = essence.FallbackId;
        var cur = essence.Current;
        foreach (var it in items)
        {
            // ikon: EssenceController Awake'i kesin calistiktan sonra ata (Awake sira yarisi)
            if (it.portrait.sprite == null)
            {
                var spr = essence.GetFormSprite(it.id);
                if (spr != null) it.portrait.sprite = spr;
            }
            bool free = it.id == fb;
            bool isCur = cur != null && cur.id == it.id;
            bool afford = free || isCur || essence.oz >= it.def.ozCost;
            float a = afford ? 1f : 0.35f;
            var pc = it.portrait.color; pc.a = a; it.portrait.color = pc;
            it.cost.text = free ? "0" : it.def.ozCost.ToString();
            it.cost.color = afford ? new Color(0.4f, 0.85f, 1f) : new Color(0.6f, 0.4f, 0.4f);
        }
    }

    void UpdateSelection()
    {
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 d = (Vector2)Input.mousePosition - center;

        int prev = selected;
        if (d.magnitude < deadzone) selected = -1;
        else
        {
            float phi = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            int n = items.Count;
            float best = 999; int bi = -1;
            for (int i = 0; i < n; i++)
            {
                float ai = 90f - i * (360f / n);
                float diff = Mathf.Abs(Mathf.DeltaAngle(phi, ai));
                if (diff < best) { best = diff; bi = i; }
            }
            selected = bi;
        }

        if (selected != prev)
        {
            for (int i = 0; i < items.Count; i++)
            {
                bool sel = i == selected;
                items[i].rt.localScale = Vector3.one * (sel ? 1.25f : 1f);
                var rc = items[i].ring.color; rc = sel ? new Color(0.3f, 0.5f, 0.4f, 0.95f) : new Color(0.15f, 0.15f, 0.2f, 0.9f);
                items[i].ring.color = rc;
            }
            if (selected >= 0)
            {
                var def = items[selected].def;
                bool free = items[selected].id == essence.FallbackId;
                centerText.text = $"{def.name}\n<size=18><color=#6cf>{(free ? 0 : def.ozCost)} Ess</color></size>";
            }
            else centerText.text = "<size=20>Select form</size>";
        }
    }

    Image MakeImage(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return img;
    }

    TMP_Text MakeText(string name, Transform parent, Vector2 anchor, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize; t.color = color; t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false; t.richText = true;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return t;
    }
}
