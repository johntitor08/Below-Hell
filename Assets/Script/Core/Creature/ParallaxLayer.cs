using UnityEngine;

/// <summary>
/// Kamera hareketine gore kayan parallax arka plan katmani (README §5).
/// factor 0 = sabit (uzak), 1 = kamerayla birlikte (yakin). Uzak katmanlar kucuk factor alir.
/// </summary>
public class ParallaxLayer : MonoBehaviour
{
    [Range(0f, 1f)] public float factor = 0.3f;
    public Transform cam;

    Vector3 lastCamPos;
    Vector3 startPos;

    void Start()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        startPos = transform.position;
        if (cam != null) lastCamPos = cam.position;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 delta = cam.position - lastCamPos;
        transform.position += new Vector3(delta.x * factor, delta.y * factor, 0f);
        lastCamPos = cam.position;
    }
}
