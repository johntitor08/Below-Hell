using UnityEngine;

/// <summary>
/// Oyuncunun ayagi altinda yariseffaf oval golge; zemine raycast eder,
/// yukseklige gore kuculuр ve solar (README §5 ucuz cila).
/// </summary>
public class FootShadow : MonoBehaviour
{
    public LayerMask groundLayer;
    public float maxDrop = 6f;          // bu yukseklikte golge kaybolur
    public Vector2 baseSize = new Vector2(1.1f, 0.35f);
    public float yPad = 0.02f;

    SpriteRenderer sr;

    static Sprite circleSprite;

    void Awake()
    {
        var go = new GameObject("FootShadow");
        go.transform.SetParent(transform);
        sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetCircleSprite();
        sr.color = new Color(0f, 0f, 0f, 0.35f);
        sr.sortingOrder = -1;
    }

    /// <summary>Prosedurel yumusak daire (builtin sprite'a bagimli degil).</summary>
    static Sprite GetCircleSprite()
    {
        if (circleSprite != null) return circleSprite;
        const int size = 48; float r = size * 0.5f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01(1f - d);           // merkeze dogru opak
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return circleSprite;
    }

    void LateUpdate()
    {
        Vector2 origin = transform.position;
        var hit = Physics2D.Raycast(origin, Vector2.down, maxDrop, groundLayer);
        if (hit.collider == null) { sr.enabled = false; return; }

        sr.enabled = true;
        float t = Mathf.Clamp01(hit.distance / maxDrop);     // yukseklik orani
        float scale = Mathf.Lerp(1f, 0.35f, t);
        sr.transform.position = new Vector3(hit.point.x, hit.point.y + yPad, transform.position.z + 0.01f);
        sr.transform.localScale = new Vector3(baseSize.x * scale, baseSize.y * scale, 1f);
        var c = sr.color; c.a = Mathf.Lerp(0.35f, 0.05f, t); sr.color = c;
    }
}
