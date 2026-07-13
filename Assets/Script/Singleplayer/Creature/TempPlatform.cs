using UnityEngine;

/// <summary>Geçici platform (örümcek web_bridge). Sürе sonunda kaybolur.</summary>
public class TempPlatform : MonoBehaviour
{
    public float lifetime = 5f;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        if (t >= lifetime) Destroy(gameObject);
    }
}
