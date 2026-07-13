using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Online arena HUD'u — NetArenaManager NetworkVariable'larını + oyuncuların netHp'sini okur.
/// Tüm istemcilerde çalışır (yalnızca gösterim). Can barları, skor, round mesajı.
/// </summary>
public class NetArenaHUD : MonoBehaviour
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

    Image hp1, hp2;
    TMP_Text name1, name2, score1, score2, center;

    NetArenaManager manager;
    readonly List<NetArenaPlayer> players = new List<NetArenaPlayer>();

    void Start() { BuildUI(); }

    void Update()
    {
        if (manager == null) manager = FindAnyObjectByType<NetArenaManager>();

        players.Clear();
        foreach (var p in FindObjectsByType<NetArenaPlayer>(FindObjectsSortMode.None)) players.Add(p);
        players.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));

        if (players.Count >= 1) UpdateBar(players[0], hp1, name1);
        if (players.Count >= 2) UpdateBar(players[1], hp2, name2);

        if (manager == null) { center.text = "Connecting..."; return; }

        int p1w = manager.P1Wins.Value, p2w = manager.P2Wins.Value;
        score1.text = Dots(p1w, manager.winsNeeded);
        score2.text = Dots(p2w, manager.winsNeeded);

        switch (manager.RoundState.Value)
        {
            case 0: center.text = "<size=30>Waiting for opponent...</size>"; break;
            case 1: center.text = ""; break;
            case 2:
                int w = manager.LastWinner.Value;
                center.text = w == 0 ? "Draw!" : $"Player {w} wins the round!";
                break;
            case 3:
                int win = p1w >= manager.winsNeeded ? 1 : 2;
                center.text = $"PLAYER {win} WINS!\n<size=22>R: rematch · Esc: menu</size>";
                if (Input.GetKeyDown(KeyCode.R) && manager.IsSpawned) manager.RestartMatchServerRpc();
                // Esc→menü (ağ kapatma dahil) artık ArenaPause overlay'inde.
                break;
        }
    }

    void UpdateBar(NetArenaPlayer p, Image fill, TMP_Text nameText)
    {
        if (fill != null && p.MaxHp > 0) fill.fillAmount = (float)p.Hp / p.MaxHp;
        var ec = p.GetComponent<EssenceController>();
        var cur = ec != null ? ec.Current : null;
        if (nameText != null && cur != null) nameText.text = (p.IsOwner ? "YOU · " : "") + cur.name;
    }

    string Dots(int wins, int need) => new string('●', Mathf.Clamp(wins, 0, need)) + new string('○', Mathf.Max(0, need - wins));

    void BuildUI()
    {
        var canvasGO = new GameObject("NetArena_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);

        name1 = Text(canvasGO.transform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 34), 26, new Color(0.6f, 0.9f, 1f), TextAlignmentOptions.Left, "P1");
        Img(canvasGO.transform, new Vector2(0, 1), new Vector2(40, -66), new Vector2(500, 26), new Color(0.1f, 0.03f, 0.04f, 0.9f), new Vector2(0, 1));
        hp1 = Img(canvasGO.transform, new Vector2(0, 1), new Vector2(40, -66), new Vector2(500, 26), new Color(0.85f, 0.25f, 0.28f), new Vector2(0, 1));
        hp1.type = Image.Type.Filled; hp1.fillMethod = Image.FillMethod.Horizontal; hp1.fillOrigin = 0;
        score1 = Text(canvasGO.transform, new Vector2(0, 1), new Vector2(40, -96), new Vector2(400, 30), 24, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.Left, "");

        name2 = Text(canvasGO.transform, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(400, 34), 26, new Color(1f, 0.7f, 0.6f), TextAlignmentOptions.Right, "P2");
        Img(canvasGO.transform, new Vector2(1, 1), new Vector2(-40, -66), new Vector2(500, 26), new Color(0.1f, 0.03f, 0.04f, 0.9f), new Vector2(1, 1));
        hp2 = Img(canvasGO.transform, new Vector2(1, 1), new Vector2(-40, -66), new Vector2(500, 26), new Color(0.85f, 0.25f, 0.28f), new Vector2(1, 1));
        hp2.type = Image.Type.Filled; hp2.fillMethod = Image.FillMethod.Horizontal; hp2.fillOrigin = 1;
        score2 = Text(canvasGO.transform, new Vector2(1, 1), new Vector2(-40, -96), new Vector2(400, 30), 24, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.Right, "");

        center = Text(canvasGO.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 140), 44, Color.white, TextAlignmentOptions.Center, "");
        center.fontStyle = FontStyles.Bold; center.richText = true;
    }

    Image Img(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Vector2 pivot)
    {
        var go = new GameObject("bar", typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = UI(); img.color = color;
        var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
        return img;
    }

    TMP_Text Text(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float fs, Color color, TextAlignmentOptions align, string t)
    {
        var go = new GameObject("txt", typeof(RectTransform)); go.transform.SetParent(parent, false);
        var tt = go.AddComponent<TextMeshProUGUI>(); tt.text = t; tt.fontSize = fs; tt.color = color; tt.alignment = align; tt.raycastTarget = false; tt.richText = true; tt.enableWordWrapping = false;
        var rt = tt.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(anchor.x, anchor.y); rt.anchoredPosition = pos; rt.sizeDelta = size;
        return tt;
    }
}
