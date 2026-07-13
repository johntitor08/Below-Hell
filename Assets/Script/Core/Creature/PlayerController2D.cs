using UnityEngine;

/// <summary>
/// Basit ama iyi hisli 2D platformer kontrolcusu.
/// Rigidbody2D (Dynamic, Freeze Rotation Z) + Collider2D gerektirir.
/// Coyote time, jump buffer ve degisken ziplama yuksekligi dahil.
/// PlatformerAnimator ayni objedeyse otomatik beslenir.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("Hareket")]
    public float moveSpeed = 7f;
    public float acceleration = 60f;
    public float deceleration = 80f;

    [Header("Jump")]
    public float jumpForce = 14f;
    public float coyoteTime = 0.1f;       // yerden dustukten sonra hala ziplayabilme
    public float jumpBufferTime = 0.1f;   // yere degmeden az once basilan ziplamayi sakla
    public float lowJumpMultiplier = 2.5f; // tusu erken birakinca kisa ziplama
    public float fallMultiplier = 2f;

    [Header("Zemin Kontrolu")]
    public LayerMask groundLayer;
    public Vector2 groundCheckOffset = new Vector2(0, -0.5f);
    public Vector2 groundCheckSize = new Vector2(0.6f, 0.1f);

    [Header("Ucus")]
    public bool flightMode = false;        // ucan formlar (EssenceController ayarlar): serbest 2D ucus

    [Header("Double Jump")]
    public bool doubleJumpEnabled = false; // kedi: havada ikinci ziplama
    public int extraJumps = 1;

    [Header("Yuzme / Tirmanma")]
    public float swimGravity = 0.4f;       // su icinde yercekimi
    public bool climbEnabled = false;      // orumcek: wall_climb
    public float climbSpeed = 4f;

    Rigidbody2D rb;
    PlatformerAnimator anim;
    PlayerInput input;
    float coyoteCounter, jumpBufferCounter;
    bool wasGrounded;
    int extraJumpsUsed;

    bool _inWater;
    float cachedGravity;

    public bool IsGrounded { get; private set; }
    public bool IsClimbing { get; private set; }
    public int Facing { get; private set; } = 1;   // yeteneklerin yon icin okudugu deger

    /// <summary>WaterZone ayarlar. Girince yercekimi duser (buoyancy), cikinca eski haline doner.</summary>
    public bool InWater
    {
        get => _inWater;
        set
        {
            if (value == _inWater) return;
            _inWater = value;
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (value) { cachedGravity = rb.gravityScale; rb.gravityScale = swimGravity; }
            else rb.gravityScale = cachedGravity;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<PlatformerAnimator>();
        input = PlayerInput.GetOrDefault(gameObject);
    }

    void Update()
    {
        float x = input.Horizontal;
        if (Mathf.Abs(x) > 0.01f) Facing = x > 0 ? 1 : -1;

        // --- Ucus modu: serbest 2D hareket, yercekimsiz ---
        if (flightMode)
        {
            float fy = input.Vertical;
            Vector2 fTarget = new Vector2(x, fy) * moveSpeed;
            Vector2 fv = rb.linearVelocity;
            fv.x = Mathf.MoveTowards(fv.x, fTarget.x, acceleration * Time.deltaTime);
            fv.y = Mathf.MoveTowards(fv.y, fTarget.y, acceleration * Time.deltaTime);
            rb.linearVelocity = fv;
            IsGrounded = false;
            anim?.Feed(fv, false);
            if (input.AttackDown) anim?.PlayAttack();
            return;
        }

        // --- Yuzme modu: su icinde dikey kontrol + buoyancy ---
        if (InWater)
        {
            float sy = input.Vertical;
            Vector2 sv = rb.linearVelocity;
            sv.x = Mathf.MoveTowards(sv.x, x * moveSpeed, acceleration * Time.deltaTime);
            float targetY = Mathf.Abs(sy) > 0.01f ? sy * moveSpeed * 0.8f : 0.6f; // input yoksa hafif yuzeye
            sv.y = Mathf.MoveTowards(sv.y, targetY, acceleration * 0.6f * Time.deltaTime);
            if (input.JumpDown) sv.y = jumpForce * 0.7f; // sudan sicrama
            rb.linearVelocity = sv;
            IsGrounded = false;
            anim?.Feed(sv, false);
            if (input.AttackDown) anim?.PlayAttack();
            return;
        }

        // --- Tirmanma modu: orumcek, duvara yaslanip dikey input ---
        IsClimbing = false;
        if (climbEnabled)
        {
            bool touchWall = Physics2D.OverlapBox((Vector2)transform.position + new Vector2(Facing * 0.5f, 0f),
                                                  new Vector2(0.3f, 1.4f), 0, groundLayer);
            float cy = input.Vertical;
            if (touchWall && (Mathf.Abs(cy) > 0.01f || input.ClimbHeld))
            {
                IsClimbing = true;
                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(x * moveSpeed * 0.5f, cy * climbSpeed);
                anim?.Feed(rb.linearVelocity, false);
                if (input.JumpDown) { rb.gravityScale = 3f; rb.linearVelocity = new Vector2(-Facing * moveSpeed, jumpForce); }
                return;
            }
            else rb.gravityScale = 3f;
        }

        // zemin kontrolu
        IsGrounded = Physics2D.OverlapBox((Vector2)transform.position + groundCheckOffset,
                                          groundCheckSize, 0, groundLayer);
        if (IsGrounded) extraJumpsUsed = 0;
        coyoteCounter = IsGrounded ? coyoteTime : coyoteCounter - Time.deltaTime;
        jumpBufferCounter = input.JumpDown ? jumpBufferTime
                                                        : jumpBufferCounter - Time.deltaTime;

        // ziplama (yerden / coyote)
        if (jumpBufferCounter > 0 && coyoteCounter > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferCounter = 0; coyoteCounter = 0;
            anim?.OnJump();
            if (CreatureAudio.Instance != null) CreatureAudio.Instance.Jump();
        }
        // cift ziplama (havada, ikinci ziplama)
        else if (doubleJumpEnabled && input.JumpDown &&
                 !IsGrounded && coyoteCounter <= 0 && extraJumpsUsed < extraJumps)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            extraJumpsUsed++;
            anim?.OnJump();
            if (CreatureAudio.Instance != null) CreatureAudio.Instance.Jump();
        }

        // yere inis
        if (IsGrounded && !wasGrounded)
        {
            anim?.OnLand(rb.linearVelocity.y);
            if (CreatureAudio.Instance != null) CreatureAudio.Instance.Land();
        }
        wasGrounded = IsGrounded;

        // yatay hiz (ivmeli)
        float target = x * moveSpeed;
        float rate = Mathf.Abs(target) > 0.01f ? acceleration : deceleration;
        float newX = Mathf.MoveTowards(rb.linearVelocity.x, target, rate * Time.deltaTime);
        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);

        // degisken ziplama / hizli dusus
        if (rb.linearVelocity.y < 0)
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1) * Time.deltaTime;
        else if (rb.linearVelocity.y > 0 && !input.JumpHeld)
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1) * Time.deltaTime;

        anim?.Feed(rb.linearVelocity, IsGrounded);

        if (input.AttackDown) anim?.PlayAttack();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position + (Vector3)groundCheckOffset, groundCheckSize);
    }
}
