using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine.SceneManagement;

public class MPSGameManager : MonoBehaviour
{
    private const string RespawnMessageName = "MPS_RequestRespawn";
    private ServicesManager servicesManager;
    public GameObject panelPlayerList;
    public GameObject panelPlayerDied;
    public GameObject panelOptions;
    public PlayerNameItem playerNameItemPrefab;
    public Transform playerNameItemContentObject;

    private void Start()
    {
        servicesManager = GameObject.Find("NetworkManager").GetComponent<ServicesManager>();
        panelPlayerList.SetActive(false);
        panelPlayerDied.SetActive(false);
        panelOptions.SetActive(false);
        // Apply the relay data built in the lobby and start networking here, so the
        // player spawns in this scene where GameManager and the camera exist.
        servicesManager.StartNetwork();

        // Only the server spawns player objects, so it listens for respawn requests
        // from clients whose player object was despawned when they died.
        if (NetworkManager.Singleton.IsServer)
        {
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(
                RespawnMessageName, OnRespawnRequested);
        }
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer &&
            NetworkManager.Singleton.CustomMessagingManager != null)
        {
            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(RespawnMessageName);
        }
    }

    public void ReturnToGame()
    {
        panelOptions.SetActive(false);
    }

    public void Respawn()
    {
        panelPlayerDied.SetActive(false);

        // Spawn a fresh player object instead of restarting the whole network
        // connection (the old flow called Shutdown + StartHost in the game scene,
        // which had no relay data and threw). The server spawns directly; clients
        // ask the server via a named message because their own player object was
        // already despawned when they died.
        if (NetworkManager.Singleton.IsServer)
        {
            SpawnPlayer(NetworkManager.Singleton.LocalClientId);
        }
        else
        {
            using FastBufferWriter writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(
                RespawnMessageName, NetworkManager.ServerClientId, writer);
        }
    }

    private void OnRespawnRequested(ulong senderClientId, FastBufferReader reader)
    {
        SpawnPlayer(senderClientId);
    }

    // Server only. A freshly spawned player runs OnNetworkSpawn, which resets its
    // health and repositions it, so no extra reset is needed here.
    private void SpawnPlayer(ulong clientId)
    {
        GameObject playerPrefab = NetworkManager.Singleton.NetworkConfig.PlayerPrefab;
        GameObject player = Instantiate(playerPrefab);
        player.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId);
    }

    public void LeaveRoom()
    {
        panelOptions.SetActive(false);
        panelPlayerDied.SetActive(false);
        NetworkManager.Singleton.Shutdown();
        SceneManager.LoadScene("GameOptions");
    }
}
