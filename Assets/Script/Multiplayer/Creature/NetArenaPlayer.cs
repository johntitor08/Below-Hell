using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Online arena oyuncusu (NGO). Ortak savaş çekirdeğini ağ üzerinde sürer:
/// - creatureIndex NetworkVariable (owner yazar) → tüm istemcilerde aynı forma dönüşür
/// - hareket owner'da yerel; konum NetworkTransform ile senkron (remote'ta controller kapalı)
/// - HP sunucu-otoriter NetworkVariable; hasar RequestDamageServerRpc ile uygulanır
/// Not: yetenek hedeflemesi şimdilik istemci-taraflı (Damageable.TakeDamage → ServerRpc).
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class NetArenaPlayer : NetworkBehaviour
{
    public int hpMultiplier = 6;

    readonly NetworkVariable<int> creatureIndex =
        new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<int> netHp =
        new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    EssenceController essence;
    PlayerController2D controller;
    AbilitySystem ability;
    PlayerInput input;
    int maxHp = 1;

    public int Hp => netHp.Value;
    public int MaxHp => maxHp;
    public bool IsDown => netHp.Value <= 0;
    public Vector3 Spawn { get; set; }

    /// <summary>Sunucu: canı tazele (round başı).</summary>
    public void ServerResetHp() { if (IsServer) netHp.Value = maxHp; }

    /// <summary>Sunucu: doğuşa ışınla (NetworkTransform senkronlar).</summary>
    public void ServerTeleport(Vector3 pos)
    {
        if (!IsServer) return;
        transform.position = pos;
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    void Awake()
    {
        essence = GetComponent<EssenceController>();
        controller = GetComponent<PlayerController2D>();
        ability = GetComponent<AbilitySystem>();
        input = PlayerInput.GetOrDefault(gameObject);
        if (essence != null) essence.autoStartForm = false;   // formu ağ verir
    }

    public override void OnNetworkSpawn()
    {
        // macera-özel UI'ları kapat
        Strip("CreatureHUD"); Strip("RadialFormMenu"); Strip("PauseMenu");
        foreach (Transform c in transform)
            if (c.name.EndsWith("_Canvas")) Destroy(c.gameObject);

        creatureIndex.OnValueChanged += OnFormChanged;

        if (IsOwner)
        {
            // yerel oyuncunun seçtiği karakter (her istemcinin kendi ArenaConfig.P1'i)
            int idx = ResolveIndex(ArenaConfig.P1);
            creatureIndex.Value = idx;           // owner yazar → herkese yayılır
            ApplyForm(idx);
            input.mode = PlayerInput.Mode.UnityAxes;   // yerel oyuncu klavye
        }
        else
        {
            // uzak oyuncu: kontrolü kapat (konum NetworkTransform'dan gelir)
            if (controller != null) controller.enabled = false;
            if (ability != null) ability.enabled = false;
            if (creatureIndex.Value >= 0) ApplyForm(creatureIndex.Value);
        }
    }

    public override void OnNetworkDespawn()
    {
        creatureIndex.OnValueChanged -= OnFormChanged;
    }

    void OnFormChanged(int oldV, int newV)
    {
        if (newV >= 0) ApplyForm(newV);
    }

    void ApplyForm(int idx)
    {
        var all = CreatureDatabase.All;
        if (idx < 0 || idx >= all.Count) return;
        var def = all[idx];
        if (essence != null) essence.ForceForm(def.id);
        maxHp = Mathf.Max(1, def.hp * hpMultiplier);
        if (IsServer) netHp.Value = maxHp;
    }

    int ResolveIndex(string id)
    {
        var all = CreatureDatabase.All;
        for (int i = 0; i < all.Count; i++) if (all[i].id == id) return i;
        return 10; // kirpi fallback
    }

    void Strip(string typeName)
    {
        foreach (var mb in GetComponents<MonoBehaviour>())
            if (mb.GetType().Name == typeName) Destroy(mb);
    }

    /// <summary>İstemci "şu kadar hasar aldım" der; sunucu otoriter HP'yi düşürür.</summary>
    [ServerRpc(RequireOwnership = false)]
    public void RequestDamageServerRpc(int amount)
    {
        netHp.Value = Mathf.Max(0, netHp.Value - Mathf.Max(0, amount));
    }
}
