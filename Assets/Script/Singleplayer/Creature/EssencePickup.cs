using UnityEngine;

/// <summary>
/// Toplanabilir Oz kaynagi. Trigger collider'a EssenceController giren oyuncu Oz kazanir.
/// Cap doluysa toplanmaz (oyuncu once harcamali).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class EssencePickup : MonoBehaviour
{
    public int amount = 1;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var essence = other.GetComponentInParent<EssenceController>();
        if (essence == null) return;
        if (essence.oz >= essence.ozCap) return;   // dolu: birak, dururken toplanabilsin
        essence.AddOz(amount);
        if (CreatureAudio.Instance != null) CreatureAudio.Instance.Pickup();
        gameObject.SetActive(false);
    }
}
