using UnityEngine;
using TMPro;

/// <summary>Yukselip solan dunya-uzayi hasar sayisi (savaş cilası).</summary>
public class DamagePopup : MonoBehaviour
{
    public static void Spawn(Vector3 pos, int amount, Color color)
    {
        var go = new GameObject("DamagePopup");
        go.transform.position = pos + new Vector3(Random.Range(-0.2f, 0.2f), 0.4f, 0);
        go.transform.localScale = Vector3.one * 0.25f;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = amount.ToString();
        tmp.fontSize = 14;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sortingOrder = 100;
        go.AddComponent<DamagePopup>();
    }

    float t;
    Vector3 vel = new Vector3(0, 1.6f, 0);
    TextMeshPro tmp;
    const float life = 0.75f;

    void Awake() { tmp = GetComponent<TextMeshPro>(); }

    void Update()
    {
        t += Time.deltaTime;
        transform.position += vel * Time.deltaTime;
        vel *= 0.9f;
        float k = t / life;
        transform.localScale = Vector3.one * (0.25f + Mathf.Sin(Mathf.Clamp01(k * 3f) * Mathf.PI) * 0.1f);
        if (tmp != null) { var c = tmp.color; c.a = 1f - k; tmp.color = c; }
        if (t >= life) Destroy(gameObject);
    }
}
