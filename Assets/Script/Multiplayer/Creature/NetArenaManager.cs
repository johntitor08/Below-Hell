using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Online arena round/maç yönetimi (sunucu-otoriter). netHp'leri izler, KO tespit eder,
/// skor tutar, best-of-3. Skorlar/durum NetworkVariable ile istemcilere yansır.
/// Sahnede NetworkObject'li bir GameObject üzerinde (scene object → StartHost'ta spawn olur).
/// </summary>
public class NetArenaManager : NetworkBehaviour
{
    public int winsNeeded = 2;
    public float resolveDelay = 2f;
    public Vector3 spawnLeft = new Vector3(-6, -2.5f, 0);
    public Vector3 spawnRight = new Vector3(6, -2.5f, 0);

    // 0=oyuncu bekleniyor, 1=dövüş, 2=round çözülüyor, 3=maç bitti
    public readonly NetworkVariable<int> RoundState = new NetworkVariable<int>(0);
    public readonly NetworkVariable<int> P1Wins = new NetworkVariable<int>(0);
    public readonly NetworkVariable<int> P2Wins = new NetworkVariable<int>(0);
    public readonly NetworkVariable<int> LastWinner = new NetworkVariable<int>(0); // 0 yok, 1/2

    readonly List<NetArenaPlayer> players = new List<NetArenaPlayer>();
    float resolveTimer;

    void Update()
    {
        if (!IsServer) return;

        RefreshPlayers();
        if (players.Count < 2) { RoundState.Value = 0; return; }

        switch (RoundState.Value)
        {
            case 0:
                StartRound();
                break;

            case 1:
                bool d0 = players[0].IsDown, d1 = players[1].IsDown;
                if (d0 || d1)
                {
                    int winner = d0 && d1 ? 0 : (d0 ? 2 : 1);
                    LastWinner.Value = winner;
                    if (winner == 1) P1Wins.Value++;
                    else if (winner == 2) P2Wins.Value++;

                    if (P1Wins.Value >= winsNeeded || P2Wins.Value >= winsNeeded)
                        RoundState.Value = 3;                    // maç bitti
                    else { RoundState.Value = 2; resolveTimer = resolveDelay; }
                }
                break;

            case 2:
                resolveTimer -= Time.deltaTime;
                if (resolveTimer <= 0f) StartRound();
                break;

            case 3:
                // maç bitti — bekle (istemci R ile yeniden başlatır / ayrılır)
                break;
        }
    }

    void RefreshPlayers()
    {
        players.Clear();
        foreach (var p in FindObjectsByType<NetArenaPlayer>(FindObjectsSortMode.None))
            players.Add(p);
        players.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
        if (players.Count >= 2)
        {
            players[0].Spawn = spawnLeft;
            players[1].Spawn = spawnRight;
        }
    }

    void StartRound()
    {
        foreach (var p in players)
        {
            p.ServerResetHp();
            p.ServerTeleport(p.Spawn);
        }
        RoundState.Value = 1;
    }

    /// <summary>İstemci maç sonrası yeniden başlatma ister (skorları sıfırla).</summary>
    [ServerRpc(RequireOwnership = false)]
    public void RestartMatchServerRpc()
    {
        P1Wins.Value = 0; P2Wins.Value = 0; LastWinner.Value = 0;
        RoundState.Value = 0;
    }
}
