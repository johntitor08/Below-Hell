using UnityEngine;

/// <summary>Boss mermisi: düz gider, oyuncuya değince hasar verir, süre/temasta yok olur.</summary>
public class BossProjectile : MonoBehaviour
{
    public Vector2 velocity;
    public int damage = 2;
    public float lifetime = 4f;
    float t;

    void Update()
    {
        transform.position += (Vector3)(velocity * Time.deltaTime);
        t += Time.deltaTime;
        if (t >= lifetime) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var ec = other.GetComponentInParent<EssenceController>();
        if (ec != null)
        {
            ec.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
