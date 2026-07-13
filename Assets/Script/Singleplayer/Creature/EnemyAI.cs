using UnityEngine;

/// <summary>
/// Basit dusman AI: devriye gezer, oyuncuyu menzilde algilar (kamuflaj varsa algilamaz),
/// kovalar ve temas menzilinde saldirir. Oyuncunun parry'si saldiriyi yansitir.
/// Damageable ile birlikte calisir; oyuncu yetenekleriyle oldurulur.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Damageable))]
public class EnemyAI : MonoBehaviour
{
    [Header("Hareket")]
    public float moveSpeed = 2.5f;
    public float patrolDistance = 3f;

    [Header("Algilama / Saldiri")]
    public float detectRange = 6f;
    public float attackRange = 1.2f;
    public int contactDamage = 3;
    public float attackCooldown = 1f;

    Rigidbody2D rb;
    Damageable hp;
    Transform player;
    EssenceController playerEssence;
    AbilitySystem playerAbility;

    Vector2 home;
    int dir = 1;
    float cd;
    float stunTimer, blindTimer;

    public bool DetectingPlayer { get; private set; }
    public bool IsStunned => stunTimer > 0f;
    public bool IsBlinded => blindTimer > 0f;

    float slowTimer, slowFactor = 1f;

    /// <summary>Sersemletme (ayi roar_stun): hareket/saldiri durur.</summary>
    public void Stun(float duration) { stunTimer = Mathf.Max(stunTimer, duration); }
    /// <summary>Korlestirme (ahtapot ink_blind): oyuncuyu algilayamaz.</summary>
    public void Blind(float duration) { blindTimer = Mathf.Max(blindTimer, duration); }
    /// <summary>Yavaslatma (orumcek web_trap / karinca pit_trap).</summary>
    public void Slow(float factor, float duration) { slowFactor = factor; slowTimer = Mathf.Max(slowTimer, duration); }

    float SpeedMult => slowTimer > 0f ? slowFactor : 1f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        hp = GetComponent<Damageable>();
        home = transform.position;

        playerEssence = FindAnyObjectByType<EssenceController>();
        if (playerEssence != null)
        {
            player = playerEssence.transform;
            playerAbility = playerEssence.GetComponent<AbilitySystem>();
        }
    }

    void Update()
    {
        if (hp == null || !hp.isActiveAndEnabled) return;
        if (cd > 0f) cd -= Time.deltaTime;
        if (blindTimer > 0f) blindTimer -= Time.deltaTime;
        if (slowTimer > 0f) slowTimer -= Time.deltaTime;

        // sersemlemis: hicbir sey yapma
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            DetectingPlayer = false;
            return;
        }

        DetectingPlayer = player != null
            && Vector2.Distance(transform.position, player.position) < detectRange
            && !IsBlinded                                               // korlestirilmis = algilamaz
            && !(playerAbility != null && playerAbility.IsStealthed);   // kamuflaj = algilanmaz

        if (DetectingPlayer)
        {
            float dx = player.position.x - transform.position.x;
            dir = dx > 0 ? 1 : -1;
            float dist = Vector2.Distance(transform.position, player.position);
            if (dist <= attackRange)
            {
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                if (cd <= 0f) { Attack(); cd = attackCooldown; }
            }
            else rb.linearVelocity = new Vector2(dir * moveSpeed * SpeedMult, rb.linearVelocity.y);
        }
        else
        {
            // devriye: home cevresinde gidip gel
            if (transform.position.x > home.x + patrolDistance) dir = -1;
            else if (transform.position.x < home.x - patrolDistance) dir = 1;
            rb.linearVelocity = new Vector2(dir * moveSpeed * 0.6f * SpeedMult, rb.linearVelocity.y);
        }

        // yon cevir
        var s = transform.localScale; s.x = Mathf.Abs(s.x) * dir; transform.localScale = s;
    }

    /// <summary>Saldiri: parry aktifse dusmana yansir, degilse oyuncu hasar alir.</summary>
    public void Attack()
    {
        int reflected = playerAbility != null ? playerAbility.TryReflect(contactDamage) : 0;
        if (reflected > 0)
            hp.TakeDamage(reflected);            // parry: saldiri yansidi
        else if (playerEssence != null)
            playerEssence.TakeDamage(contactDamage);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;    Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
