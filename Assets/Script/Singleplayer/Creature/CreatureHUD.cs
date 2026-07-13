using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gercek uGUI HUD: form portresi + adi/kademesi, can bari, Oz gostergesi, yetenekler.
/// Canvas'i runtime kurar; EssenceController/AbilitySystem durumunu okur.
/// EssenceController.drawDebugHud=false yapip bunu sahneye ekle (ya da oyuncuya).
/// </summary>
public class CreatureHUD : MonoBehaviour
{
    public EssenceController essence;
    public AbilitySystem ability;

    static Sprite _uiSprite;
    Image portrait, hpFill, ozFill;
    TMP_Text nameText, hpText, ozText, abilityText, statusText;

    void Awake()
    {
        if (essence == null) essence = FindAnyObjectByType<EssenceController>();
        if (essence != null && ability == null) ability = essence.GetComponent<AbilitySystem>();
        Build();
    }

    static Sprite UISprite()
    {
        if (_uiSprite != null) return _uiSprite;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px); tex.Apply();
        _uiSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return _uiSprite;
    }

    RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    Image MakeImage(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var rt = MakeRect(name, parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UISprite(); img.color = color;
        return img;
    }

    TMP_Text MakeText(string name, Transform parent, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
    {
        var rt = MakeRect(name, parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize; t.color = color; t.alignment = align;
        t.enableWordWrapping = false; t.raycastTarget = false;
        return t;
    }

    void Build()
    {
        var canvasGO = new GameObject("CreatureHUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // panel (sol ust)
        var panel = MakeImage("Panel", canvasGO.transform, new Vector2(24, -24), new Vector2(440, 150), new Color(0.08f, 0.07f, 0.10f, 0.72f));

        // portre cercevesi + resmi
        MakeImage("PortraitBG", panel.transform, new Vector2(12, -12), new Vector2(84, 84), new Color(0.2f, 0.2f, 0.24f, 1f));
        portrait = MakeImage("Portrait", panel.transform, new Vector2(16, -16), new Vector2(76, 76), Color.white);
        portrait.preserveAspect = true;

        // form adi + kademe
        nameText = MakeText("Name", panel.transform, new Vector2(108, -10), new Vector2(320, 30), 24f, new Color(0.95f, 0.92f, 0.85f), TextAlignmentOptions.Left);
        nameText.fontStyle = FontStyles.Bold;

        // can bari
        MakeText("HpLabel", panel.transform, new Vector2(108, -46), new Vector2(40, 22), 16f, new Color(0.8f, 0.5f, 0.5f), TextAlignmentOptions.Left).text = "HP";
        MakeImage("HpBG", panel.transform, new Vector2(150, -46), new Vector2(230, 20), new Color(0.15f, 0.05f, 0.06f, 1f));
        hpFill = MakeImage("HpFill", panel.transform, new Vector2(150, -46), new Vector2(230, 20), new Color(0.85f, 0.25f, 0.28f));
        hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal; hpFill.fillOrigin = 0;
        hpText = MakeText("HpText", panel.transform, new Vector2(150, -46), new Vector2(230, 20), 14f, Color.white, TextAlignmentOptions.Center);

        // Oz bari
        MakeText("OzLabel", panel.transform, new Vector2(108, -74), new Vector2(40, 22), 16f, new Color(0.4f, 0.8f, 0.9f), TextAlignmentOptions.Left).text = "ESS";
        MakeImage("OzBG", panel.transform, new Vector2(150, -74), new Vector2(230, 20), new Color(0.05f, 0.12f, 0.15f, 1f));
        ozFill = MakeImage("OzFill", panel.transform, new Vector2(150, -74), new Vector2(230, 20), new Color(0.3f, 0.85f, 1f));
        ozFill.type = Image.Type.Filled; ozFill.fillMethod = Image.FillMethod.Horizontal; ozFill.fillOrigin = 0;
        ozText = MakeText("OzText", panel.transform, new Vector2(150, -74), new Vector2(230, 20), 14f, Color.white, TextAlignmentOptions.Center);

        // yetenek + durum
        abilityText = MakeText("Ability", panel.transform, new Vector2(108, -100), new Vector2(320, 22), 15f, new Color(0.75f, 0.75f, 0.8f), TextAlignmentOptions.Left);
        statusText = MakeText("Status", panel.transform, new Vector2(12, -122), new Vector2(420, 22), 14f, new Color(0.6f, 0.85f, 0.6f), TextAlignmentOptions.Left);
    }

    void Update()
    {
        if (essence == null) return;
        var c = essence.Current;
        if (c == null) return;

        nameText.text = $"{c.name}  <size=16><color=#9a9>Tier {c.tier}</color></size>";

        float hp01 = essence.MaxHp > 0 ? (float)essence.CurrentHp / essence.MaxHp : 0f;
        hpFill.fillAmount = hp01;
        hpFill.color = Color.Lerp(new Color(0.85f, 0.25f, 0.28f), new Color(0.35f, 0.8f, 0.4f), hp01); // az=kirmizi, dolu=yesil
        hpText.text = $"{essence.CurrentHp} / {essence.MaxHp}";

        float oz01 = essence.ozCap > 0 ? (float)essence.oz / essence.ozCap : 0f;
        ozFill.fillAmount = oz01;
        ozText.text = $"{essence.oz} / {essence.ozCap}";

        if (c.abilities != null) abilityText.text = string.Join("  •  ", c.abilities);

        if (essence.spriteRenderer != null && essence.spriteRenderer.sprite != null)
            portrait.sprite = essence.spriteRenderer.sprite;

        // aktif durumlar
        if (ability != null)
        {
            string s = "";
            if (ability.IsStealthed) s += "[Stealth] ";
            if (ability.IsBurrowed) s += "[Burrow] ";
            if (ability.IsParrying) s += "[Parry] ";
            if (ability.Rolling) s += "[Rolling] ";
            statusText.text = s;
        }
    }
}
