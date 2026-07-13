using UnityEngine;

/// <summary>Bolum cikisi. EssenceController tasiyan oyuncu trigger'a girince bolumu bitirir.</summary>
[RequireComponent(typeof(Collider2D))]
public class LevelExit : MonoBehaviour
{
    void Reset()
    {
        var c = GetComponent<Collider2D>();
        if (c) c.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<EssenceController>() == null) return;
        if (LevelManager.Instance != null) LevelManager.Instance.CompleteLevel();
    }
}
