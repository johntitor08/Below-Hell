using UnityEngine;

/// <summary>Basit yumusak 2D kamera takibi (tekli oyuncu prototipi).</summary>
public class CameraFollow2D : MonoBehaviour
{
    public static CameraFollow2D Active;

    public Transform target;
    public Vector2 offset = new Vector2(0f, 1f);
    public float smoothTime = 0.18f;
    public float lookAhead = 1.2f;   // hareket yonune hafif bakis

    Vector3 vel;
    float shakeMag, shakeTime, shakeDur;

    void Awake() { Active = this; }

    void Start()
    {
        if (target == null)
        {
            var ec = FindAnyObjectByType<EssenceController>();
            if (ec != null) target = ec.transform;
        }
    }

    /// <summary>Kamera sarsintisi (vurus geri bildirimi).</summary>
    public void Shake(float magnitude = 0.15f, float duration = 0.2f)
    {
        shakeMag = Mathf.Max(shakeMag, magnitude);
        shakeDur = duration; shakeTime = duration;
    }

    void LateUpdate()
    {
        if (target == null) return;
        float ahead = 0f;
        var rb = target.GetComponent<Rigidbody2D>();
        if (rb != null) ahead = Mathf.Clamp(rb.linearVelocity.x, -6f, 6f) / 6f * lookAhead;

        Vector3 desired = new Vector3(target.position.x + offset.x + ahead,
                                      target.position.y + offset.y,
                                      transform.position.z);
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref vel, smoothTime);

        // sarsinti
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            float amt = shakeMag * (shakeTime / shakeDur);
            transform.position += new Vector3(Random.Range(-amt, amt), Random.Range(-amt, amt), 0);
            if (shakeTime <= 0f) shakeMag = 0f;
        }
    }
}
