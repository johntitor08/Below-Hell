using UnityEngine;

/// <summary>
/// Gizli gecit/esya: normalde gorunmez, yarasa ekolokasyonu (echolocation_reveal)
/// menzile girince sureli olarak gorunur yapar.
/// </summary>
public class HiddenObject : MonoBehaviour
{
    public bool startHidden = true;
    SpriteRenderer[] renderers;
    float revealTimer;

    void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        if (startHidden) SetVisible(false);
    }

    public void Reveal(float duration)
    {
        revealTimer = Mathf.Max(revealTimer, duration);
        SetVisible(true);
    }

    public bool IsRevealed => revealTimer > 0f || !startHidden;

    void Update()
    {
        if (revealTimer > 0f)
        {
            revealTimer -= Time.deltaTime;
            if (revealTimer <= 0f) SetVisible(false);
        }
    }

    void SetVisible(bool v)
    {
        foreach (var r in renderers) if (r != null) r.enabled = v;
    }
}
