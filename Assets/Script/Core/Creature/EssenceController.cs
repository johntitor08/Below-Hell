using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cekirdek donusum mekanigi (TASARIM.md > Oz ekonomisi).
/// - Oz topla, Oz harcayarak hayvana donus.
/// - Form olurse harcanan Oz kaybolur, bir onceki forma dusersin.
/// - Gonullu birakma Oz'un yarisini iade eder.
/// - Fallback form (sinek) her zaman bedava geri donus.
/// PlayerController2D + PlatformerAnimator ile ayni objede calisir; forma gore
/// moveSpeed / jumpForce / gravity / sprite / HP uygular.
/// </summary>
[RequireComponent(typeof(PlayerController2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class EssenceController : MonoBehaviour
{
    [Serializable]
    public struct FormSprite { public string id; public Sprite sprite; }

    [Header("Gorsel")]
    public SpriteRenderer spriteRenderer;      // Visual child'in SpriteRenderer'i
    public FormSprite[] formSprites;           // id -> sprite eslemesi (prefab'ta serialize)

    [Header("Essence Economy")]
    public int oz = 6;                         // eldeki Oz
    public int ozCap = 6;                      // tasima limiti (creatures.json'dan alinir)

    [Header("Prototip Hotkey (test)")]
    public bool debugHotkeys = true;
    public bool drawDebugHud = true;           // gercek uGUI HUD varsa false yap
    public string form1 = "01-sinek";
    public string form2 = "06-kurbaga";
    public string form3 = "11-kirpi";

    // --- runtime durum ---
    PlayerController2D controller;
    PlatformerAnimator animator;
    Rigidbody2D rb;
    CapsuleCollider2D bodyCollider;
    Vector2 baseColliderSize;

    struct FormEntry { public CreatureDef def; public int costPaid; }
    readonly List<FormEntry> stack = new List<FormEntry>();
    bool nineLivesUsed;

    public CreatureDef Current => stack.Count > 0 ? stack[stack.Count - 1].def : null;
    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }

    Dictionary<string, Sprite> spriteLookup;

    void Awake()
    {
        controller = GetComponent<PlayerController2D>();
        animator = GetComponent<PlatformerAnimator>();
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CapsuleCollider2D>();
        if (bodyCollider != null) baseColliderSize = bodyCollider.size;

        spriteLookup = new Dictionary<string, Sprite>();
        if (formSprites != null)
            foreach (var fs in formSprites)
                if (fs.sprite != null) spriteLookup[fs.id] = fs.sprite;

        // Bolumler arasi ilerleme: tasima limiti + tasinan Oz
        ozCap = GameProgress.CurrentOzCap;
        oz = GameProgress.StartingOz;
    }

    [HideInInspector] public bool autoStartForm = true;   // Arena: kapatilir (formu Manager verir)

    void Start()
    {
        if (!autoStartForm) return;
        // Fallback (bedava) forma basla
        var fallback = CreatureDatabase.Get(CreatureDatabase.Rules.fallbackForm);
        if (fallback != null) PushForm(fallback, 0);
    }

    /// <summary>Arena: formu bedava ve sabit ayarla (dönüşüm yok).</summary>
    public void ForceForm(string id)
    {
        var def = CreatureDatabase.Get(id);
        if (def == null) return;
        stack.Clear();
        PushForm(def, 0);
    }

    /// <summary>id'ye gore form sprite'i (radyal menu ikonlari icin).</summary>
    public Sprite GetFormSprite(string id)
    {
        if (spriteLookup != null && spriteLookup.TryGetValue(id, out var s)) return s;
        return null;
    }

    /// <summary>Fallback form id (bedava geri donus). Radyal menu ucretsiz gostergesi icin.</summary>
    public string FallbackId
    {
        get { var fb = CreatureDatabase.Get(CreatureDatabase.Rules.fallbackForm); return fb != null ? fb.id : null; }
    }

    void Update()
    {
        if (!debugHotkeys) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) TryTransform(form1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) TryTransform(form2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) TryTransform(form3);
        if (Input.GetKeyDown(KeyCode.Q)) RevertVoluntary();
        if (Input.GetKeyDown(KeyCode.K)) TakeDamage(CurrentHp); // test: formu oldur
        if (Input.GetKeyDown(KeyCode.E)) AddOz(1);              // test: Oz topla
    }

    // ---------------- Oz / donusum API ----------------

    /// <summary>Oz topla (pickup'lar bunu cagirir). Cap'i asamaz.</summary>
    public void AddOz(int amount)
    {
        oz = Mathf.Clamp(oz + amount, 0, ozCap);
    }

    /// <summary>Yeterli Oz varsa forma donusur. Fallback form bedavadir.</summary>
    public bool TryTransform(string id)
    {
        var def = CreatureDatabase.Get(id);
        if (def == null) { Debug.LogWarning($"EssenceController: '{id}' formu bulunamadi."); return false; }
        if (Current != null && Current.id == def.id) return false; // zaten bu form

        bool isFallback = def.id == ResolveFallbackId();
        int cost = isFallback ? 0 : def.ozCost;
        if (oz < cost) return false;                 // yetersiz Oz

        oz -= cost;
        PushForm(def, cost);
        return true;
    }

    /// <summary>Gonullu form birak: maliyetin yarisini iade al, bir onceki forma don.</summary>
    public void RevertVoluntary()
    {
        if (stack.Count <= 1) return; // fallback'in altina inilmez
        var top = stack[stack.Count - 1];
        stack.RemoveAt(stack.Count - 1);
        int refund = Mathf.FloorToInt(top.costPaid * CreatureDatabase.Rules.voluntaryRevertRefund);
        AddOz(refund);
        ApplyForm(stack[stack.Count - 1].def);
    }

    /// <summary>Form olumu: harcanan Oz kaybolur (deathRefund kadari iade), bir onceki forma dusersin.</summary>
    public void FormDeath()
    {
        if (stack.Count > 1)
        {
            var dead = stack[stack.Count - 1];
            AddOz(Mathf.FloorToInt(dead.costPaid * CreatureDatabase.Rules.deathRefund));
            stack.RemoveAt(stack.Count - 1);
            ApplyForm(stack[stack.Count - 1].def); // ApplyForm HP'yi yeniler
        }
        else
        {
            // Fallback (sinek) bile oldu: yerinde diril (prototip). Gercekte checkpoint'e donus.
            ApplyForm(stack[stack.Count - 1].def);
        }
    }

    /// <summary>Can yenileme (aksolotl idle_regen). MaxHp'yi asamaz.</summary>
    public void Heal(int amount)
    {
        CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
    }

    public void TakeDamage(int amount)
    {
        // Kazilma (karinca aslani) sirasinda dokunulmaz
        var ability = GetComponent<AbilitySystem>();
        if (ability != null && ability.IsInvulnerable) return;

        CurrentHp -= amount;
        if (CreatureAudio.Instance != null) CreatureAudio.Instance.Hit();
        if (amount > 0) DamagePopup.Spawn(transform.position, amount, new Color(1f, 0.4f, 0.35f));
        if (CameraFollow2D.Active != null) CameraFollow2D.Active.Shake(0.18f, 0.22f);
        if (CurrentHp > 0) { animator?.PlayHit(); return; }

        // Kedi 9 can: olumcul hasarda bir kez 1 canla dirilir
        if (HasAbility(Current, "nine_lives_revive") && !nineLivesUsed)
        {
            nineLivesUsed = true;
            CurrentHp = 1;
            animator?.PlayHit();
            return;
        }

        CurrentHp = 0;
        if (stack.Count > 1)
        {
            FormDeath();                          // forma dus, oyun devam eder
        }
        else
        {
            // Fallback (sinek) bile oldu: checkpoint'e don, formu tazele (deaktive etme)
            animator?.PlayHit();
            if (LevelManager.Instance != null) LevelManager.Instance.Respawn();
            ApplyForm(stack[stack.Count - 1].def);
        }
    }

    // ---------------- ic isleyis ----------------

    void PushForm(CreatureDef def, int costPaid)
    {
        stack.Add(new FormEntry { def = def, costPaid = costPaid });
        nineLivesUsed = false;   // yeni forma girince diriliş şarjı tazelenir
        ApplyForm(def);
        VFX.Morph(transform.position);
        if (CreatureAudio.Instance != null) CreatureAudio.Instance.Morph();
    }

    void ApplyForm(CreatureDef def)
    {
        // Hareket / zamplama hissi
        controller.moveSpeed = def.moveSpeed;
        controller.jumpForce = def.flight ? 0f : 9f + def.jump * 1.4f;

        // Ucus: serbest 2D ucus (yercekimsiz), aksi halde normal platformer
        controller.flightMode = def.flight;
        rb.gravityScale = def.flight ? 0f : 3f;

        // Cift ziplama (kedi) + duvar tirmanma (orumcek)
        controller.doubleJumpEnabled = HasAbility(def, "double_jump");
        controller.climbEnabled = HasAbility(def, "wall_climb");

        // Dar gecit (sinek/ahtapot): kucuk collider ile dar deliklerden gecer
        if (bodyCollider != null)
            bodyCollider.size = HasAbility(def, "tiny_passages") || HasAbility(def, "squeeze_through_pipes")
                ? new Vector2(baseColliderSize.x * 0.35f, baseColliderSize.y * 0.35f)
                : baseColliderSize;

        // Can
        MaxHp = def.hp;
        CurrentHp = def.hp;

        // Sprite
        if (spriteRenderer != null && spriteLookup != null &&
            spriteLookup.TryGetValue(def.id, out var spr))
            spriteRenderer.sprite = spr;
    }

    public static bool HasAbility(CreatureDef def, string ability)
    {
        if (def?.abilities == null) return false;
        foreach (var a in def.abilities) if (a == ability) return true;
        return false;
    }

    string ResolveFallbackId()
    {
        var fb = CreatureDatabase.Get(CreatureDatabase.Rules.fallbackForm);
        return fb != null ? fb.id : null;
    }

    // ---------------- basit test HUD'u ----------------

    void OnGUI()
    {
        if (!drawDebugHud) return;
        var c = Current;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true };
        string abilities = c != null && c.abilities != null ? string.Join(", ", c.abilities) : "-";
        string txt =
            $"<b>Form:</b> {(c != null ? c.name : "-")}  (Tier {c?.tier}, cost {c?.ozCost})\n" +
            $"<b>Ess:</b> {oz}/{ozCap}    <b>HP:</b> {CurrentHp}/{MaxHp}\n" +
            $"<b>Ability:</b> {abilities}\n" +
            $"<b>Stack:</b> {StackString()}\n" +
            "1:fly  2:frog  3:hedgehog   Q:drop(refund)  K:kill  E:+Ess";
        GUI.Box(new Rect(10, 10, 560, 120), GUIContent.none);
        GUI.Label(new Rect(20, 16, 540, 110), txt, style);
    }

    string StackString()
    {
        if (stack.Count == 0) return "-";
        var parts = new string[stack.Count];
        for (int i = 0; i < stack.Count; i++) parts[i] = stack[i].def.name;
        return string.Join(" > ", parts);
    }
}
