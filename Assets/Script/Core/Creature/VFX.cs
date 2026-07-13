using UnityEngine;

/// <summary>
/// Yetenek görsel efektleri (tek-atış parçacık patlamaları). Statik yardımcı.
/// AbilitySystem/EssenceController olaylarindan cagirilir. Runtime kurar, kendini yok eder.
/// </summary>
public static class VFX
{
    static Material _mat;
    static Texture2D _tex;

    static Texture2D CircleTex()
    {
        if (_tex != null) return _tex;
        int s = 32; _tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        float r = s * 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01(1f - d);
                _tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
        _tex.Apply();
        return _tex;
    }

    static Material Mat()
    {
        if (_mat == null)
        {
            _mat = new Material(Shader.Find("Sprites/Default"));
            _mat.mainTexture = CircleTex();
        }
        return _mat;
    }

    static ParticleSystem NewPS(Vector3 pos, Color color, float size, float life, float gravity)
    {
        var go = new GameObject("VFX");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = color; main.startSize = size; main.startLifetime = life;
        main.gravityModifier = gravity; main.playOnAwake = false; main.maxParticles = 300;
        var em = ps.emission; em.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.material = Mat(); r.sortingOrder = 20;
        Object.Destroy(go, life + 0.4f);
        return ps;
    }

    /// <summary>Küresel patlama.</summary>
    public static void Burst(Vector3 pos, Color color, int count, float speed, float size = 0.25f, float life = 0.6f, float gravity = 0f)
    {
        var ps = NewPS(pos, color, size, life, gravity);
        var main = ps.main; main.startSpeed = speed;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.15f;
        ps.Emit(count);
    }

    /// <summary>Yönlü koni (alev nefesi).</summary>
    public static void Cone(Vector3 pos, int facing, Color color, int count, float speed, float size, float life)
    {
        var ps = NewPS(pos, color, size, life, -0.05f);
        var main = ps.main; main.startSpeed = speed;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 22f; shape.radius = 0.15f;
        ps.transform.rotation = Quaternion.Euler(0, facing > 0 ? -90f : 90f, 0);
        ps.Emit(count);
    }

    /// <summary>Genişleyen halka (kükreme / şok dalgası).</summary>
    public static void Ring(Vector3 pos, Color color, float radiusSpeed, float size = 0.3f, float life = 0.5f)
    {
        var ps = NewPS(pos, color, size, life, 0f);
        var main = ps.main; main.startSpeed = radiusSpeed;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.2f; shape.arc = 360f;
        ps.Emit(48);
    }

    // --- Yeteneğe özel kısayollar ---
    public static void FireBreath(Vector3 pos, int facing) => Cone(pos + new Vector3(facing * 0.6f, 0.1f, 0), facing, new Color(1f, 0.55f, 0.15f), 60, 7f, 0.4f, 0.5f);
    public static void Poison(Vector3 pos) => Burst(pos, new Color(0.5f, 0.9f, 0.3f, 0.9f), 24, 1.6f, 0.35f, 0.8f, -0.1f);
    public static void Electric(Vector3 pos) => Burst(pos, new Color(0.5f, 0.9f, 1f), 40, 5f, 0.18f, 0.35f);
    public static void Morph(Vector3 pos) => Burst(pos, new Color(1f, 1f, 0.85f), 30, 3.5f, 0.28f, 0.45f);
    public static void Roar(Vector3 pos) => Ring(pos, new Color(1f, 0.85f, 0.5f), 6f, 0.35f, 0.5f);
    public static void Ink(Vector3 pos) => Burst(pos, new Color(0.25f, 0.1f, 0.35f, 0.95f), 35, 2.5f, 0.6f, 0.9f, -0.05f);
    public static void Dive(Vector3 pos) => Burst(pos, new Color(0.8f, 0.85f, 1f), 16, 2f, 0.2f, 0.4f);
}
