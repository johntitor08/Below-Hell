using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Boss: oyuncuyu kovalar, temas hasari verir, periyodik mermi atar. Can %50 altinda hizlanir.
/// Damageable ile hasar alir (deactivateOnDeath=false); can bitince bolumu bitirir (zafer).
/// Ust-orta can bari kurar. Tum savas formlarini (kirpi/akrep/ejderha/parry) sinar.
/// </summary>
[RequireComponent(typeof(Damageable))]
[RequireComponent(typeof(Rigidbody2D))]
public class BossController : MonoBehaviour
{
    public float moveSpeed = 2.2f;
    public float detectRange = 20f;
    public int contactDamage = 2;
    public float contactCooldown = 1f;
    public float fireInterval = 2.2f;
    public float projectileSpeed = 6f;
    public int projectileDamage = 2;
    public string bossName = "BEAR — Boss";

    Damageable hp;
    Rigidbody2D rb;
    Transform player;
    EssenceController playerEssence;
    float cd, fireCd;
    bool dead;

    Image hpFill;
    TMP_Text nameText;
    static Sprite _sprite;

    void Awake()
    {
        hp = GetComponent<Damageable>();
        hp.deactivateOnDeath = false;
        rb = GetComponent<Rigidbody2D>();
        playerEssence = FindAnyObjectByType<EssenceController>();
        if (playerEssence != null) player = playerEssence.transform;
        BuildBar();
    }

    static Sprite Sprite1x1()
    {
        if (_sprite != null) return _sprite;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px); tex.Apply();
        _sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return _sprite;
    }

    void Update()
    {
        if (dead) return;
        if (hp.hp <= 0) { Die(); return; }

        // faz: dusuk canda hizlan
        float speedMult = hp.hp < hp.maxHp * 0.5f ? 1.6f : 1f;

        if (cd > 0f) cd -= Time.deltaTime;
        if (fireCd > 0f) fireCd -= Time.deltaTime;

        if (player == null) return;
        float dist = Vector2.Distance(transform.position, player.position);
        if (dist > detectRange) return;

        // kovala
        int dir = player.position.x > transform.position.x ? 1 : -1;
        rb.linearVelocity = new Vector2(dir * moveSpeed * speedMult, rb.linearVelocity.y);
        var s = transform.localScale; s.x = Mathf.Abs(s.x) * dir; transform.localScale = s;

        // mermi at
        if (fireCd <= 0f) { Fire(); fireCd = fireInterval / speedMult; }

        // can bari guncelle
        if (hpFill != null) hpFill.fillAmount = (float)hp.hp / hp.maxHp;
    }

    void Fire()
    {
        var go = new GameObject("BossProjectile");
        go.transform.position = transform.position + Vector3.up * 0.3f;
        go.transform.localScale = Vector3.one * 0.4f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite1x1(); sr.color = new Color(1f, 0.5f, 0.2f); sr.sortingOrder = 9;
        var cc = go.AddComponent<CircleCollider2D>(); cc.isTrigger = true; cc.radius = 0.5f;
        var pr = go.AddComponent<BossProjectile>();
        Vector2 toPlayer = ((Vector2)(player.position - transform.position)).normalized;
        pr.velocity = toPlayer * projectileSpeed;
        pr.damage = projectileDamage;
    }

    void OnCollisionStay2D(Collision2D c)
    {
        if (dead || cd > 0f) return;
        var ec = c.collider.GetComponentInParent<EssenceController>();
        if (ec != null) { ec.TakeDamage(contactDamage); cd = contactCooldown; }
    }

    void Die()
    {
        dead = true;
        rb.linearVelocity = Vector2.zero;
        if (nameText != null) nameText.text = bossName + "  —  DEFEATED!";
        // zafer: bolumu bitir
        if (LevelManager.Instance != null) LevelManager.Instance.CompleteLevel();
        // canvas'i biraz sonra kaldir, bossu gizle
        var sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.enabled = false;
        Destroy(gameObject, 0.2f);
    }

    void BuildBar()
    {
        var canvasGO = new GameObject("BossBar_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 150;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var bg = MakeImg("BarBG", canvasGO.transform, new Vector2(0.5f, 0.93f), new Vector2(900, 34), new Color(0.1f, 0.03f, 0.04f, 0.85f));
        hpFill = MakeImg("BarFill", canvasGO.transform, new Vector2(0.5f, 0.93f), new Vector2(900, 34), new Color(0.8f, 0.15f, 0.15f));
        hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal; hpFill.fillOrigin = 0; hpFill.fillAmount = 1f;

        var nGo = new GameObject("BossName", typeof(RectTransform));
        nGo.transform.SetParent(canvasGO.transform, false);
        nameText = nGo.AddComponent<TextMeshProUGUI>();
        nameText.text = bossName; nameText.fontSize = 24; nameText.color = new Color(0.95f, 0.85f, 0.8f);
        nameText.alignment = TextAlignmentOptions.Center; nameText.fontStyle = FontStyles.Bold; nameText.raycastTarget = false;
        var rt = nameText.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.965f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(900, 34);
    }

    Image MakeImg(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = Sprite1x1(); img.color = color;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size;
        return img;
    }
}
