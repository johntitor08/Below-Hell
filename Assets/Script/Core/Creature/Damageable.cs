using System.Collections;
using UnityEngine;

/// <summary>Basit hasar alabilir hedef (test dusmani / kirilabilir engel). Hasar popup + flash.</summary>
public class Damageable : MonoBehaviour
{
    public int maxHp = 10;
    public int hp;
    public bool deactivateOnDeath = true;   // boss gibi ozel olum icin false
    public bool showPopup = true;

    SpriteRenderer sr;
    Color baseColor;
    NetArenaPlayer net;   // online arena oyuncusundaysa hasar ağa yönlenir

    void Awake()
    {
        net = GetComponent<NetArenaPlayer>();
        if (hp <= 0) hp = maxHp;
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) { var vis = transform.Find("Visual"); if (vis != null) sr = vis.GetComponent<SpriteRenderer>(); }
        if (sr != null) baseColor = sr.color;
    }

    /// <summary>Hasar uygular; online ise sunucuya (RequestDamageServerRpc) yönlendirir. Kalan can doner.</summary>
    public int TakeDamage(int amount)
    {
        if (amount > 0 && showPopup)
            DamagePopup.Spawn(transform.position, amount, new Color(1f, 0.85f, 0.3f));
        if (sr != null && isActiveAndEnabled) { StopAllCoroutines(); StartCoroutine(Flash()); }

        // --- Online: sunucu-otoriter HP ---
        if (net != null)
        {
            if (amount > 0) net.RequestDamageServerRpc(amount);
            hp = net.Hp; maxHp = net.MaxHp;
            return hp;
        }

        // --- Yerel ---
        hp = Mathf.Max(0, hp - amount);
        if (hp == 0 && deactivateOnDeath) gameObject.SetActive(false);
        return hp;
    }

    IEnumerator Flash()
    {
        if (sr == null) yield break;
        sr.color = Color.white;
        for (float f = 0; f < 0.12f; f += Time.deltaTime)
        {
            sr.color = Color.Lerp(Color.white, baseColor, f / 0.12f);
            yield return null;
        }
        sr.color = baseColor;
    }
}
