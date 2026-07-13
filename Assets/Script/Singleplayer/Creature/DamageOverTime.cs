using UnityEngine;

/// <summary>Zehir vb. sureli hasar (akrep poison_sting_dot). Damageable ustune eklenir.</summary>
[RequireComponent(typeof(Damageable))]
public class DamageOverTime : MonoBehaviour
{
    Damageable target;
    int dps;
    float remaining, interval, tick;

    void Awake() { target = GetComponent<Damageable>(); }

    public void Apply(int dps, float duration, float interval = 0.5f)
    {
        this.dps = Mathf.Max(this.dps, dps);   // ust uste binerse en gucluyu tut
        remaining = Mathf.Max(remaining, duration);
        this.interval = interval;
    }

    void Update()
    {
        if (target == null) { Destroy(this); return; }
        if (remaining <= 0f) return;

        remaining -= Time.deltaTime;
        tick -= Time.deltaTime;
        if (tick <= 0f)
        {
            target.TakeDamage(dps);
            tick = interval;
        }
    }
}
