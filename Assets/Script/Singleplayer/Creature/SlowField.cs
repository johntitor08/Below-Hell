using UnityEngine;

/// <summary>Yavaşlatma alanı (örümcek web_trap / karınca aslanı pit_trap). İçindeki düşmanı yavaşlatır.</summary>
[RequireComponent(typeof(Collider2D))]
public class SlowField : MonoBehaviour
{
    public float slowMult = 0.4f;
    public float lifetime = 5f;
    float t;

    void Reset()
    {
        var c = GetComponent<Collider2D>();
        if (c) c.isTrigger = true;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (t >= lifetime) Destroy(gameObject);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        var e = other.GetComponentInParent<EnemyAI>();
        if (e != null) e.Slow(slowMult, 0.2f);
    }
}
