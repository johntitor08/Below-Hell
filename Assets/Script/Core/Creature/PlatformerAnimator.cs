using System.Collections;
using UnityEngine;

/// <summary>
/// Tek kare sprite icin prosedurel platformer animasyonu (squash-stretch).
/// Sprite'i CHILD objeye koy (visual), bu script parent'ta veya sprite objesinde calisir:
/// spriteTransform alanina gorseli tasiyani ata. Sprite SAGA bakar uretildi;
/// sola giderken otomatik flip yapilir.
/// PlayerController2D otomatik besler; kendi kontrolcunden de Feed/OnJump/OnLand cagirabilirsin.
/// </summary>
public class PlatformerAnimator : MonoBehaviour
{
    [Header("Referans")]
    public Transform spriteTransform;      // gorseli tasiyan child (bos birakirsan ilk SpriteRenderer bulunur)

    [Header("Yurume")]
    public float walkBobAmount = 0.05f;    // adim zilplamasi yuksekligi
    public float walkBobRate = 10f;        // hiza carpilan salinim frekansi
    public float walkTiltDeg = 4f;         // kosarken one egilme

    [Header("Squash & Stretch")]
    public float jumpStretch = 1.18f;      // ziplarken uzama (y)
    public float landSquash = 0.75f;       // inerken basilma (y)
    public float squashRecover = 12f;      // normale donus hizi

    [Header("Havada")]
    public float airTiltPerVel = 1.2f;     // dusey hiza gore burun yukari/asagi

    [Header("Saldiri")]
    public float attackLunge = 0.5f;
    public float attackTime = 0.22f;

    [Header("Hasar / Olum")]
    public Color hitFlashColor = new Color(1f, 0.25f, 0.2f);
    public float hitTime = 0.2f;
    public float deathTime = 0.8f;

    SpriteRenderer sr;
    Vector3 baseScale, spriteBasePos;
    Color baseColor;
    Vector2 vel; bool grounded = true;
    float bobPhase; Vector3 targetScale;
    bool busy, dead; int facing = 1;

    void Awake()
    {
        if (!spriteTransform) sr = GetComponentInChildren<SpriteRenderer>();
        else sr = spriteTransform.GetComponent<SpriteRenderer>();
        if (!spriteTransform && sr) spriteTransform = sr.transform;
        baseScale = spriteTransform.localScale;
        targetScale = baseScale;
        spriteBasePos = spriteTransform.localPosition;
        baseColor = sr ? sr.color : Color.white;
    }

    /// <summary>Her frame hiz ve zemin durumunu ver (PlayerController2D bunu otomatik yapar).</summary>
    public void Feed(Vector2 velocity, bool isGrounded) { vel = velocity; grounded = isGrounded; }

    public void OnJump()
    {
        if (dead) return;
        targetScale = new Vector3(baseScale.x / jumpStretch, baseScale.y * jumpStretch, baseScale.z);
    }

    public void OnLand(float impactVel)
    {
        if (dead) return;
        float k = Mathf.Clamp01(Mathf.Abs(impactVel) / 15f);       // sert inis = derin squash
        float squash = Mathf.Lerp(1f, landSquash, Mathf.Max(k, 0.4f));
        targetScale = new Vector3(baseScale.x / squash, baseScale.y * squash, baseScale.z);
    }

    public void PlayAttack()
    {
        if (dead || busy) return;
        StartCoroutine(AttackRoutine());
    }

    public void PlayHit()
    {
        if (dead) return;
        StopCoroutine(nameof(HitRoutine));
        StartCoroutine(nameof(HitRoutine));
    }

    public void PlayDeath(System.Action onDone = null)
    {
        if (dead) return;
        dead = true;
        StopAllCoroutines();
        StartCoroutine(DeathRoutine(onDone));
    }

    void LateUpdate()
    {
        if (dead) return;

        // yon cevirme (sprite saga bakar uretildi)
        if (Mathf.Abs(vel.x) > 0.05f) facing = vel.x > 0 ? 1 : -1;

        float speed01 = Mathf.Clamp01(Mathf.Abs(vel.x) / 7f);
        float tilt = 0f;
        Vector3 pos = spriteBasePos;

        if (grounded)
        {
            // yurume: adim bob + one egilme
            bobPhase += Time.deltaTime * walkBobRate * speed01 * Mathf.PI * 2f;
            pos += Vector3.up * Mathf.Abs(Mathf.Sin(bobPhase)) * walkBobAmount * speed01;
            tilt = -walkTiltDeg * speed01 * facing;
        }
        else
        {
            // havada: dusey hiza gore burun egimi
            tilt = Mathf.Clamp(vel.y * airTiltPerVel, -12f, 12f) * facing;
        }

        if (!busy)
        {
            spriteTransform.localPosition = pos;
            spriteTransform.localRotation = Quaternion.Euler(0, 0, tilt);
        }

        // squash-stretch yumusak geri donus
        targetScale = Vector3.Lerp(targetScale, baseScale, Time.deltaTime * squashRecover);
        var s = targetScale; s.x = Mathf.Abs(s.x) * facing;
        spriteTransform.localScale = s;
    }

    IEnumerator AttackRoutine()
    {
        busy = true;
        Vector3 start = spriteTransform.localPosition;
        Vector3 lunge = start + Vector3.right * attackLunge * facing;
        float half = attackTime * 0.35f;
        for (float t = 0; t < half; t += Time.deltaTime)
        { spriteTransform.localPosition = Vector3.Lerp(start, lunge, (t / half) * (t / half)); yield return null; }
        for (float t = 0; t < attackTime - half; t += Time.deltaTime)
        { float k = t / (attackTime - half); spriteTransform.localPosition = Vector3.Lerp(lunge, start, 1 - (1 - k) * (1 - k)); yield return null; }
        spriteTransform.localPosition = start;
        busy = false;
    }

    IEnumerator HitRoutine()
    {
        for (float t = 0; t < hitTime; t += Time.deltaTime)
        {
            if (sr) sr.color = Color.Lerp(baseColor, hitFlashColor, 1 - t / hitTime);
            yield return null;
        }
        if (sr) sr.color = baseColor;
    }

    IEnumerator DeathRoutine(System.Action onDone)
    {
        Vector3 start = spriteTransform.localPosition;
        for (float t = 0; t < deathTime; t += Time.deltaTime)
        {
            float k = t / deathTime;
            spriteTransform.localRotation = Quaternion.Euler(0, 0, 90f * k * facing);
            spriteTransform.localPosition = start + Vector3.down * 0.3f * k;
            if (sr) sr.color = new Color(baseColor.r, baseColor.g * (1 - k * 0.6f), baseColor.b * (1 - k * 0.6f), 1 - k);
            yield return null;
        }
        onDone?.Invoke();
        gameObject.SetActive(false);
    }
}
