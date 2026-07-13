using System.Collections;
using UnityEngine;

/// <summary>
/// Tek kare cutout sprite'lar icin prosedurel animasyon (Slay the Spire tarzi).
/// SpriteRenderer olan objeye ekle. Disaridan cagir:
///   PlayAttack(hedefYonu), PlayHit(), PlayDeath()
/// Idle bob otomatik calisir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CreatureAnimator : MonoBehaviour
{
    [Header("Idle (otomatik)")]
    public float idleBobAmount = 0.06f;   // yukari-asagi mesafe (world unit)
    public float idleBobSpeed = 1.6f;     // salinimlar/saniye
    public float idleTiltDeg = 1.5f;      // hafif sag-sol egilme

    [Header("Attack")]
    public float lungeDistance = 0.9f;
    public float lungeOutTime = 0.08f;    // ileri atilma (hizli)
    public float lungeBackTime = 0.25f;   // geri donus (yumusak)
    public float windupTime = 0.12f;      // geri cekilme
    public float windupDistance = 0.25f;

    [Header("Hit")]
    public float hitShake = 0.12f;
    public float hitTime = 0.25f;
    public Color hitFlashColor = new Color(1f, 0.25f, 0.2f);

    [Header("Death")]
    public float deathTime = 0.7f;
    public float deathSinkDistance = 0.4f;

    SpriteRenderer sr;
    Vector3 basePos;
    Color baseColor;
    float idlePhase;
    bool busy;      // attack/hit/death sirasinda idle'i durdur
    bool dead;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        basePos = transform.localPosition;
        baseColor = sr.color;
        idlePhase = Random.value * Mathf.PI * 2f; // her yaratik farkli fazda bobalasin
    }

    void Update()
    {
        if (busy || dead) return;
        float t = Time.time * idleBobSpeed * Mathf.PI * 2f + idlePhase;
        transform.localPosition = basePos + Vector3.up * Mathf.Sin(t) * idleBobAmount;
        transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.5f) * idleTiltDeg);
    }

    /// <param name="dir">Hedefe dogru birim yon, or. (target.position - transform.position).normalized</param>
    public void PlayAttack(Vector2 dir, System.Action onImpact = null)
    {
        if (dead) return;
        StopAllCoroutines();
        StartCoroutine(AttackRoutine(dir.normalized, onImpact));
    }

    public void PlayHit()
    {
        if (dead) return;
        StopAllCoroutines();
        StartCoroutine(HitRoutine());
    }

    public void PlayDeath(System.Action onDone = null)
    {
        if (dead) return;
        dead = true;
        StopAllCoroutines();
        StartCoroutine(DeathRoutine(onDone));
    }

    IEnumerator AttackRoutine(Vector3 dir, System.Action onImpact)
    {
        busy = true;
        // 1) windup: geri cekil
        yield return Move(basePos, basePos - dir * windupDistance, windupTime, EaseOutQuad);
        // 2) lunge: ileri atil
        yield return Move(basePos - dir * windupDistance, basePos + dir * lungeDistance, lungeOutTime, EaseInQuad);
        onImpact?.Invoke(); // hasar/ses/particle burada tetikle
        // 3) geri don
        yield return Move(basePos + dir * lungeDistance, basePos, lungeBackTime, EaseOutQuad);
        transform.localPosition = basePos;
        busy = false;
    }

    IEnumerator HitRoutine()
    {
        busy = true;
        sr.color = hitFlashColor;
        float t = 0;
        while (t < hitTime)
        {
            t += Time.deltaTime;
            float damp = 1f - t / hitTime;
            transform.localPosition = basePos + (Vector3)(Random.insideUnitCircle * hitShake * damp);
            sr.color = Color.Lerp(baseColor, hitFlashColor, damp);
            yield return null;
        }
        transform.localPosition = basePos;
        sr.color = baseColor;
        busy = false;
    }

    IEnumerator DeathRoutine(System.Action onDone)
    {
        busy = true;
        float t = 0;
        Vector3 start = transform.localPosition;
        while (t < deathTime)
        {
            t += Time.deltaTime;
            float k = t / deathTime;
            transform.localPosition = start + Vector3.down * deathSinkDistance * k;
            transform.localRotation = Quaternion.Euler(0, 0, -12f * k);
            sr.color = new Color(baseColor.r * (1 - k * 0.5f), baseColor.g * (1 - k * 0.7f),
                                 baseColor.b * (1 - k * 0.7f), 1 - k);
            yield return null;
        }
        onDone?.Invoke();
        gameObject.SetActive(false);
    }

    IEnumerator Move(Vector3 from, Vector3 to, float dur, System.Func<float, float> ease)
    {
        float t = 0;
        while (t < dur)
        {
            t += Time.deltaTime;
            transform.localPosition = Vector3.LerpUnclamped(from, to, ease(Mathf.Clamp01(t / dur)));
            yield return null;
        }
        transform.localPosition = to;
    }

    static float EaseInQuad(float x) => x * x;
    static float EaseOutQuad(float x) => 1 - (1 - x) * (1 - x);
}
