using UnityEngine;

/// <summary>
/// Basınç plakası: üstünde oyuncu VEYA slime klonu varken bağlı kapıyı açar (deaktive eder).
/// Slime split_clone puzzle'ının hedefi.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PressurePlate : MonoBehaviour
{
    public GameObject door;      // basılınca kapanan (deaktive olan) engel
    int count;

    public bool IsPressed => count > 0;

    void Reset()
    {
        var c = GetComponent<Collider2D>();
        if (c) c.isTrigger = true;
    }

    bool Valid(Collider2D other) =>
        other.GetComponentInParent<EssenceController>() != null ||
        other.GetComponentInParent<SlimeClone>() != null;

    void OnTriggerEnter2D(Collider2D other) { if (Valid(other)) { count++; Refresh(); } }
    void OnTriggerExit2D(Collider2D other) { if (Valid(other)) { count = Mathf.Max(0, count - 1); Refresh(); } }

    void Refresh()
    {
        if (door != null) door.SetActive(!IsPressed);   // basılı = kapı açık (deaktif)
    }
}
