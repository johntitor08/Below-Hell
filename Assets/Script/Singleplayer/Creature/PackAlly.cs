using UnityEngine;

/// <summary>
/// Kurt sürü çağrısı (summon_pack_10s): en yakin Damageable'a kosar, temasta hasar verir,
/// omru dolunca kaybolur. Basit AI — Faz 2 dusman AI'i ile ayni hareket cekirdegini paylasir.
/// </summary>
public class PackAlly : MonoBehaviour
{
    public int damage = 5;
    public float speed = 7f;
    public float lifetime = 10f;
    public float hitCooldown = 0.6f;

    float age, cd;

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime) { Destroy(gameObject); return; }
        if (cd > 0f) cd -= Time.deltaTime;

        var target = FindNearestTarget();
        if (target == null) return;

        Vector3 dir = (target.transform.position - transform.position);
        float dist = dir.magnitude;
        transform.position += dir.normalized * speed * Time.deltaTime;

        // yon cevir
        if (Mathf.Abs(dir.x) > 0.01f)
        {
            var s = transform.localScale; s.x = Mathf.Abs(s.x) * (dir.x > 0 ? 1 : -1);
            transform.localScale = s;
        }

        if (dist < 0.8f && cd <= 0f)
        {
            target.TakeDamage(damage);
            cd = hitCooldown;
        }
    }

    Damageable FindNearestTarget()
    {
        var all = FindObjectsByType<Damageable>(FindObjectsSortMode.None);
        Damageable best = null; float bestD = float.MaxValue;
        foreach (var d in all)
        {
            if (!d.isActiveAndEnabled) continue;
            float dd = (d.transform.position - transform.position).sqrMagnitude;
            if (dd < bestD) { bestD = dd; best = d; }
        }
        return best;
    }
}
