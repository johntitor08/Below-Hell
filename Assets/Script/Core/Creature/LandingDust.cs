using UnityEngine;

/// <summary>
/// Inisde toz patlamasi (README §5). PlayerController2D'nin zemine inis anini yakalar,
/// dusey hiza gore siddetli bir ParticleSystem burst atar. Runtime'da kendi PS'ini kurar.
/// </summary>
[RequireComponent(typeof(PlayerController2D))]
public class LandingDust : MonoBehaviour
{
    PlayerController2D controller;
    Rigidbody2D rb;
    ParticleSystem ps;
    bool wasGrounded;

    void Awake()
    {
        controller = GetComponent<PlayerController2D>();
        rb = GetComponent<Rigidbody2D>();

        var go = new GameObject("LandingDust");
        go.transform.SetParent(transform);
        go.transform.localPosition = new Vector3(0f, -0.9f, 0f);
        ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.4f;
        main.startSpeed = 2.2f;
        main.startSize = 0.18f;
        main.startColor = new Color(0.8f, 0.75f, 0.6f, 0.8f);
        main.gravityModifier = 0.3f;
        main.playOnAwake = false;
        main.maxParticles = 40;
        var emission = ps.emission; emission.enabled = false;   // sadece manuel burst
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.35f;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.material = new Material(Shader.Find("Sprites/Default"));
        r.sortingOrder = 4;
    }

    void Update()
    {
        bool grounded = controller.IsGrounded;
        if (grounded && !wasGrounded)
        {
            float impact = Mathf.Abs(rb.linearVelocity.y);
            int count = Mathf.Clamp(Mathf.RoundToInt(impact * 1.5f), 4, 30);
            ps.Emit(count);
        }
        wasGrounded = grounded;
    }
}
