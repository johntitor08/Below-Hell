using System.Collections;
using UnityEngine;

/// <summary>
/// Mevcut formun yetenegini girdiye baglar. Yetenekler EssenceController.Current.abilities'e
/// gore secilir. Birincil aktif yetenek: Fire2 / F. Kamuflaj toggle: C.
///   Kurbaga: tongue_grapple        Kirpi: thorn_armor (pasif) + roll_form (Fire2 basili)
///   P.Devesi: parry_reflect        Akrep: poison_sting_dot
///   Ejderha: fire_breath_aoe       Kurt: summon_pack_10s
///   Kus: dive_attack               Yarasa: echolocation_reveal
///   Bukalemun: camouflage_stealth  Kedi: double_jump (PlayerController2D'de)
///   Ucanlar: free_flight (PlayerController2D'de)
/// </summary>
[RequireComponent(typeof(EssenceController))]
[RequireComponent(typeof(PlayerController2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class AbilitySystem : MonoBehaviour
{
    [Header("Dil Kancasi (Kurbaga)")]
    public LayerMask grappleLayer;
    public float grappleRange = 8f;
    public float grapplePull = 22f;
    public LineRenderer tongue;

    [Header("Yuvarlanma (Kirpi)")]
    public float rollSpeedMult = 1.8f;

    [Header("Parry (P.Devesi)")]
    public float parryWindow = 0.3f;
    public float parryReflectMult = 1.5f;

    [Header("Zehir (Akrep)")]
    public float poisonDuration = 3f;
    public float poisonRange = 1.2f;

    [Header("Alev Nefesi (Ejderha)")]
    public float fireRange = 4.5f;
    public float fireHeight = 2.5f;

    [Header("Dalis (Kus)")]
    public float diveSpeed = 22f;

    [Header("Ekolokasyon (Yarasa)")]
    public float echoRange = 7f;

    [Header("Elektrik Alani (Yilan Baligi)")]
    public float electricRadius = 3.5f;

    [Header("Kukreme / Murekkep / Boynuz (Ayi/Ahtapot/Geyik)")]
    public float roarRadius = 5f;
    public float roarStun = 2f;
    public float inkRadius = 5f;
    public float inkBlind = 3f;
    public float chargeSpeed = 16f;
    public float chargeKnockback = 12f;
    public float pullRange = 5f;

    EssenceController essence;
    PlayerController2D controller;
    Rigidbody2D rb;
    PlatformerAnimator anim;
    PlayerInput input;

    public bool ThornsActive { get; private set; }
    public bool Rolling { get; private set; }
    public bool IsParrying { get; private set; }
    public bool IsStealthed { get; private set; }
    public bool IsBurrowed { get; private set; }
    public bool IsInvulnerable => IsBurrowed;   // kazilma sirasinda dokunulmaz
    bool diving, charging;
    float tongueTimer, regenTimer, chargeTimer;

    Carryable carried;        // kartal tasidigi nesne
    SlimeClone clone;         // slime aktif klonu

    void Awake()
    {
        essence = GetComponent<EssenceController>();
        controller = GetComponent<PlayerController2D>();
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<PlatformerAnimator>();
        input = PlayerInput.GetOrDefault(gameObject);
        if (tongue) tongue.enabled = false;
    }

    void Update()
    {
        var def = essence.Current;
        if (def == null) return;

        // Kirpi: pasif diken + Fire2 basili yuvarlanma
        ThornsActive = Has(def, "thorn_armor_contact_damage");
        if (Has(def, "roll_form"))
        {
            Rolling = input.AbilityHeld;
            controller.moveSpeed = def.moveSpeed * (Rolling ? rollSpeedMult : 1f);
        }
        else Rolling = false;

        // Kamuflaj toggle (bukalemun)
        if (Has(def, "camouflage_stealth") && input.SpecialDown)
            SetStealth(!IsStealthed);
        if (!Has(def, "camouflage_stealth") && IsStealthed)
            SetStealth(false); // form degisince gizlilik biter

        // Su alti hizi (yilan baligi): suda moveSpeed 9
        if (Has(def, "underwater_speed_9") && controller.InWater)
            controller.moveSpeed = 9f;

        // Duran süre can yenileme (aksolotl): hareketsizken tikleyerek iyilesir
        if (Has(def, "idle_regen"))
        {
            if (rb.linearVelocity.sqrMagnitude < 0.05f)
            {
                regenTimer += Time.deltaTime;
                if (regenTimer >= 1f) { essence.Heal(1); regenTimer = 0f; }
            }
            else regenTimer = 0f;
        }

        // Birincil aktif yetenek (kirpi haric; onda Fire2 = yuvarlanma)
        if (!Has(def, "roll_form") && input.AbilityDown)
            UsePrimary(def);

        // Ikincil yetenek (G): web_trap / pit_trap / clone_sacrifice
        if (input.SecondaryDown) UseSecondary(def);

        // Tasinan nesneyi oyuncuyla birlikte tut
        if (carried != null) carried.transform.position = transform.position + Vector3.up * 0.6f;

        if (charging)
        {
            chargeTimer -= Time.deltaTime;
            if (chargeTimer <= 0f) charging = false;
        }

        if (tongue && tongue.enabled)
        {
            tongueTimer -= Time.deltaTime;
            if (tongueTimer <= 0f) tongue.enabled = false;
        }
    }

    void UsePrimary(CreatureDef def)
    {
        if (CreatureAudio.Instance != null) CreatureAudio.Instance.Ability();
        if (Has(def, "tongue_grapple")) Grapple();
        else if (Has(def, "parry_reflect")) StartParry();
        else if (Has(def, "poison_sting_dot")) PoisonSting();
        else if (Has(def, "fire_breath_aoe")) FireBreath();
        else if (Has(def, "summon_pack_10s")) SummonPack();
        else if (Has(def, "dive_attack_height_scaled")) Dive();
        else if (Has(def, "echolocation_reveal")) Echolocate();
        else if (Has(def, "electric_field_aoe_water")) ElectricField();
        else if (Has(def, "roar_stun")) Roar();
        else if (Has(def, "ink_blind")) InkBlind();
        else if (Has(def, "antler_charge_break_walls")) AntlerCharge();
        else if (Has(def, "tongue_pull_items")) PullItems();
        else if (Has(def, "web_bridge")) SpawnWebBridge();
        else if (Has(def, "burrow")) ToggleBurrow();
        else if (Has(def, "grab_carry_drop")) GrabOrDrop();
        else if (Has(def, "split_clone")) SpawnClone();
    }

    void UseSecondary(CreatureDef def)
    {
        if (Has(def, "web_trap")) SpawnSlowField(1.5f);
        else if (Has(def, "pit_trap")) SpawnSlowField(0f);
        else if (Has(def, "clone_sacrifice")) SacrificeClone();
    }

    // ---- Örümcek: web köprüsü ----
    public GameObject SpawnWebBridge()
    {
        var go = new GameObject("WebBridge");
        go.layer = LayerMaskToLayer(grappleLayer);
        go.transform.position = transform.position + new Vector3(controller.Facing * 1.5f, -0.2f, 0);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.color = new Color(0.9f, 0.9f, 1f, 0.7f); sr.sortingOrder = 2;
        var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(2.5f, 0.3f);
        go.AddComponent<TempPlatform>();
        return go;
    }

    // ---- Örümcek/Karınca: yavaşlatma alanı ----
    public GameObject SpawnSlowField(float forward)
    {
        var go = new GameObject("SlowField");
        go.transform.position = transform.position + new Vector3(controller.Facing * forward, 0, 0);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.color = new Color(0.6f, 0.9f, 0.6f, 0.35f); sr.sortingOrder = 2;
        var bc = go.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = new Vector2(2.5f, 1.5f);
        go.AddComponent<SlowField>();
        return go;
    }

    // ---- Karınca aslanı: kazılma (dokunulmaz + gizli) ----
    public void ToggleBurrow()
    {
        IsBurrowed = !IsBurrowed;
        if (essence.spriteRenderer != null)
        {
            var c = essence.spriteRenderer.color; c.a = IsBurrowed ? 0.3f : 1f; essence.spriteRenderer.color = c;
        }
    }

    // ---- Kartal: kap / bırak ----
    public bool GrabOrDrop()
    {
        if (carried != null)   // bırak (ileri fırlat)
        {
            var crb = carried.GetComponent<Rigidbody2D>();
            if (crb != null) { crb.bodyType = RigidbodyType2D.Dynamic; crb.linearVelocity = new Vector2(controller.Facing * 8f, 4f); }
            carried.IsCarried = false; carried = null;
            return false;
        }
        // en yakın Carryable'ı kap
        Carryable best = null; float bestD = 3f;
        foreach (var c in FindObjectsByType<Carryable>(FindObjectsSortMode.None))
        {
            float d = (c.transform.position - transform.position).magnitude;
            if (d < bestD) { bestD = d; best = c; }
        }
        if (best == null) return false;
        carried = best; carried.IsCarried = true;
        var rb2 = carried.GetComponent<Rigidbody2D>();
        if (rb2 != null) rb2.bodyType = RigidbodyType2D.Kinematic;
        return true;
    }

    // ---- Slime: klon oluştur / feda et ----
    public SlimeClone SpawnClone()
    {
        if (clone != null) return clone;   // tek klon
        var go = new GameObject("SlimeClone");
        go.transform.position = transform.position + new Vector3(-controller.Facing * 1f, 0, 0);
        go.transform.localScale = Vector3.one * 0.8f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = essence.spriteRenderer != null ? essence.spriteRenderer.sprite : null;
        sr.color = new Color(0.6f, 1f, 0.7f, 0.85f); sr.sortingOrder = 8;
        var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.9f, 0.9f);
        var rb2 = go.AddComponent<Rigidbody2D>(); rb2.freezeRotation = true; rb2.gravityScale = 3;
        clone = go.AddComponent<SlimeClone>();
        return clone;
    }

    public void SacrificeClone()
    {
        if (clone != null) { clone.Sacrifice(); clone = null; }
    }

    static int LayerMaskToLayer(LayerMask mask)
    {
        int v = mask.value; int i = 0;
        while (v > 1) { v >>= 1; i++; }
        return i;   // grappleLayer tek layer (Ground) icin dogru
    }

    /// <summary>Suda cevredeki her Damageable'a elektrik hasari (yilan baligi).</summary>
    public int ElectricField()
    {
        if (!controller.InWater) return 0;
        VFX.Electric(transform.position);
        int dmg = essence.Current.damage, n = 0;
        foreach (var d in DamageablesInRadius(electricRadius)) { d.TakeDamage(dmg); n++; }
        return n;
    }

    /// <summary>Alan sersemletme + agir engelleri parcala (ayi).</summary>
    public int Roar()
    {
        VFX.Roar(transform.position);
        int n = 0;
        foreach (var e in EnemiesInRadius(roarRadius)) { e.Stun(roarStun); n++; }
        foreach (var d in DamageablesInRadius(roarRadius)) d.TakeDamage(essence.Current.damage); // smash
        anim?.PlayAttack();
        return n;
    }

    /// <summary>Alan korlestirme (ahtapot murekkep).</summary>
    public int InkBlind()
    {
        VFX.Ink(transform.position);
        int n = 0;
        foreach (var e in EnemiesInRadius(inkRadius)) { e.Blind(inkBlind); n++; }
        return n;
    }

    /// <summary>Ileri sarj: duvar kirar, dusman firlatir+sersemletir (geyik).</summary>
    public void AntlerCharge()
    {
        charging = true; chargeTimer = 0.4f;
        rb.linearVelocity = new Vector2(controller.Facing * chargeSpeed, rb.linearVelocity.y);
        anim?.PlayAttack();
    }

    /// <summary>Menzildeki Oz pickup'larini kendine ceker (bukalemun dil).</summary>
    public int PullItems()
    {
        int n = 0;
        var picks = FindObjectsByType<EssencePickup>(FindObjectsSortMode.None);
        foreach (var p in picks)
            if ((p.transform.position - transform.position).magnitude <= pullRange)
            { p.transform.position = transform.position; n++; }   // temasta otomatik toplanir
        return n;
    }

    // ---------------- Yetenekler ----------------

    /// <summary>Yukari-ileri kanca; zemine deger ve oyuncuyu ceker.</summary>
    public bool Grapple()
    {
        Vector2 origin = rb.position;
        Vector2 dir = new Vector2(controller.Facing, 1f).normalized;
        var hit = Physics2D.Raycast(origin, dir, grappleRange, grappleLayer);
        if (hit.collider == null) return false;
        rb.linearVelocity = (hit.point - origin).normalized * grapplePull;
        if (tongue)
        {
            tongue.enabled = true; tongue.positionCount = 2;
            tongue.SetPosition(0, origin); tongue.SetPosition(1, hit.point);
            tongueTimer = 0.15f;
        }
        return true;
    }

    /// <summary>Zamanlamali parry penceresi acar.</summary>
    public void StartParry()
    {
        StopCoroutine(nameof(ParryRoutine));
        StartCoroutine(nameof(ParryRoutine));
    }

    IEnumerator ParryRoutine()
    {
        IsParrying = true;
        yield return new WaitForSeconds(parryWindow);
        IsParrying = false;
    }

    /// <summary>Gelen saldiri parry penceresindeyse yansitir. Yansitilan hasari dondurur (0 = parry yok).</summary>
    public int TryReflect(int incoming)
    {
        if (!IsParrying) return 0;
        return Mathf.CeilToInt(incoming * parryReflectMult);
    }

    /// <summary>Onundeki Damageable'lara vurus + sureli zehir.</summary>
    public int PoisonSting()
    {
        VFX.Poison(transform.position + new Vector3(controller.Facing * 0.7f, 0.2f, 0));
        int dmg = essence.Current.damage;
        int hitCount = 0;
        foreach (var d in OverlapTargets(poisonRange, 1.2f))
        {
            d.TakeDamage(dmg);
            var dot = d.GetComponent<DamageOverTime>();
            if (dot == null) dot = d.gameObject.AddComponent<DamageOverTime>();
            dot.Apply(Mathf.Max(1, dmg / 2), poisonDuration);
            hitCount++;
        }
        anim?.PlayAttack();
        return hitCount;
    }

    /// <summary>Genis alan alev hasari (ejderha).</summary>
    public int FireBreath()
    {
        VFX.FireBreath(transform.position, controller.Facing);
        int dmg = essence.Current.damage;
        int hitCount = 0;
        foreach (var d in OverlapTargets(fireRange, fireHeight)) { d.TakeDamage(dmg); hitCount++; }
        anim?.PlayAttack();
        return hitCount;
    }

    /// <summary>2 hayalet kurt cagirir, 10 sn savasir.</summary>
    public int SummonPack(int count = 2)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("PackAlly");
            go.transform.position = transform.position + new Vector3((i == 0 ? -1 : 1) * 1.2f, 0.2f, 0);
            go.transform.localScale = Vector3.one * 0.7f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.6f, 0.6f, 0.75f); sr.sortingOrder = 9;
            var db = System.Type.GetType("PackAlly, Assembly-CSharp");
            var ally = go.AddComponent(db) as MonoBehaviour;
            db.GetField("damage").SetValue(ally, essence.Current.damage);
        }
        return count;
    }

    /// <summary>Havadayken hizli dalis; inisde hiza gore hasar.</summary>
    public void Dive()
    {
        if (controller.IsGrounded) return;
        diving = true;
        VFX.Dive(transform.position);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, -diveSpeed);
    }

    /// <summary>Menzildeki gizli objeleri sureli gorunur yapar (yarasa).</summary>
    public int Echolocate()
    {
        int revealed = 0;
        var hidden = FindObjectsByType<HiddenObject>(FindObjectsSortMode.None);
        foreach (var h in hidden)
            if ((h.transform.position - transform.position).magnitude <= echoRange)
            { h.Reveal(5f); revealed++; }
        return revealed;
    }

    void SetStealth(bool on)
    {
        IsStealthed = on;
        // gorsel ipucu: yariseffaf
        var sr = essence.spriteRenderer;
        if (sr != null)
        {
            var c = sr.color; c.a = on ? 0.4f : 1f; sr.color = c;
        }
    }

    // ---------------- yardimcilar ----------------

    static bool Has(CreatureDef def, string a) => EssenceController.HasAbility(def, a);

    Damageable[] OverlapTargets(float range, float height)
    {
        Vector2 center = rb.position + new Vector2(controller.Facing * range * 0.5f, 0f);
        var hits = Physics2D.OverlapBoxAll(center, new Vector2(range, height), 0f);
        var list = new System.Collections.Generic.List<Damageable>();
        foreach (var h in hits)
        {
            var d = h.GetComponentInParent<Damageable>();
            if (d != null && d.gameObject != gameObject && d.isActiveAndEnabled && !list.Contains(d)) list.Add(d);
        }
        return list.ToArray();
    }

    System.Collections.Generic.List<Damageable> DamageablesInRadius(float radius)
    {
        var list = new System.Collections.Generic.List<Damageable>();
        foreach (var d in FindObjectsByType<Damageable>(FindObjectsSortMode.None))
            if (d.gameObject != gameObject && d.isActiveAndEnabled && (d.transform.position - transform.position).magnitude <= radius)
                list.Add(d);
        return list;
    }

    System.Collections.Generic.List<EnemyAI> EnemiesInRadius(float radius)
    {
        var list = new System.Collections.Generic.List<EnemyAI>();
        foreach (var e in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
            if ((e.transform.position - transform.position).magnitude <= radius)
                list.Add(e);
        return list;
    }

    // Diken zirhi + dalis temas hasari
    void OnCollisionEnter2D(Collision2D c) { HandleContact(c.collider); }
    void OnCollisionStay2D(Collision2D c) { if (ThornsActive) HandleContact(c.collider); }

    void HandleContact(Collider2D other)
    {
        // Boynuz sarji: dusmani firlat+sersemlet, duvar kir
        if (charging)
        {
            var enemy = other.GetComponentInParent<EnemyAI>();
            if (enemy != null)
            {
                var erb = enemy.GetComponent<Rigidbody2D>();
                if (erb != null) erb.linearVelocity = new Vector2(controller.Facing * chargeKnockback, chargeKnockback * 0.5f);
                enemy.Stun(1.5f);
            }
        }

        var d = other.GetComponentInParent<Damageable>();
        if (d == null) return;
        if (ThornsActive) d.TakeDamage(essence.Current.damage);
        if (charging) d.TakeDamage(essence.Current.damage);   // sarj duvari/dusmani kirar
        if (diving)
        {
            int diveDmg = essence.Current.damage + Mathf.RoundToInt(Mathf.Abs(rb.linearVelocity.y) * 0.5f);
            d.TakeDamage(diveDmg);
            diving = false;
        }
    }
}
