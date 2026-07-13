using UnityEngine;

/// <summary>
/// Slime split_clone: yerinde duran, basınç plakasına basabilen tek kullanımlık beden.
/// clone_sacrifice ile yok edilir; süresi dolunca da kaybolur.
/// </summary>
public class SlimeClone : MonoBehaviour
{
    public float lifetime = 20f;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        if (t >= lifetime) Destroy(gameObject);
    }

    public void Sacrifice() => Destroy(gameObject);
}
