using UnityEngine;

/// <summary>
/// Su bolgesi. Icine giren oyuncu yuzme moduna gecer (PlayerController2D.InWater).
/// Aksolotl/yilan-baligi/ahtapot yetenekleri bunu okur.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class WaterZone : MonoBehaviour
{
    void Reset()
    {
        var c = GetComponent<Collider2D>();
        if (c) c.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other) { SetWater(other, true); }
    void OnTriggerExit2D(Collider2D other) { SetWater(other, false); }

    void SetWater(Collider2D other, bool value)
    {
        var pc = other.GetComponentInParent<PlayerController2D>();
        if (pc != null) pc.InWater = value;
    }
}
