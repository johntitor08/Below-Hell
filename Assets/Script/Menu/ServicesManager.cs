using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ServicesManager : MonoBehaviour
{
    public static ServicesManager Instance { get; private set; }
    private UserManager userManager;
    [SerializeField] private TMP_InputField createRoomInputField;
    [SerializeField] private TMP_InputField joinRoomInputField;
    [SerializeField] private RoomItem roomItemPrefab;
    private List<RoomItem> roomItemsList = new List<RoomItem>();
    [SerializeField] private Transform roomListContentObject;
    public bool isHost;
    public Lobby hostLobby;
    public Lobby joinedLobby;
    private float heartbeatTimer;
    private float lobbyUpdateTimer;
    private float listLobbiesTimer;
    private string gameMode;
    // Relay data is built in the lobby but applied to the transport in the game
    // scene, right before StartHost/StartClient -- so networking (and therefore
    // player spawning) happens in the game scene where the player scripts expect
    // GameManager etc. to exist.
    private RelayServerData relayServerData;
    [SerializeField] Canvas lobbyPanel;
    [SerializeField] Canvas transitionPanel;

    private void Awake()
    {
        if (Instance is null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

        }

    }

    private async void Start()
    {
        userManager = GameObject.Find("UserData").GetComponent<UserManager>();
        await InitializeUnityAuthentication();
        SetupEvents();
        NetworkManager.Singleton.OnClientConnectedCallback += ClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += ClientDisconnected;
        lobbyPanel.gameObject.SetActive(true);
        transitionPanel.gameObject.SetActive(false);

        if (SceneManager.GetActiveScene().name == "MPSLobby")
        {
            gameMode = "Shooter";

        }
        else if (SceneManager.GetActiveScene().name == "MPPLobby")
        {
            gameMode = "Platformer";

        }
        else if (SceneManager.GetActiveScene().name == "MPSVLobby")
        {
            gameMode = "Survivor";

        }
        else if (SceneManager.GetActiveScene().name == "MPCLobby")
        {
            gameMode = "Creature";

        }

    }

    private async Task InitializeUnityAuthentication()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            InitializationOptions initializationOptions = new();
            initializationOptions.SetProfile(userManager.user.username);
            await UnityServices.InitializeAsync(initializationOptions);
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

        }

    }

    private void Update()
    {
        HandleLobbyHeartbeat();
        HandleLobbyPollForUpdates();
        HandlePeriodicListLobbies();

    }

    private async void HandleLobbyHeartbeat()
    {
        if (hostLobby != null)
        {
            heartbeatTimer -= Time.deltaTime;

            if (heartbeatTimer < 0)
            {
                heartbeatTimer = 15;

                try
                {
                    await LobbyService.Instance.SendHeartbeatPingAsync(hostLobby.Id);

                }
                catch (LobbyServiceException e)
                {
                    if (e.Reason == LobbyExceptionReason.LobbyNotFound)
                    {
                        hostLobby = null;
                        joinedLobby = null;

                    }
                    else
                        Debug.LogError(e.Message);

                }

            }

        }

    }

    private async void HandleLobbyPollForUpdates()
    {
        if (joinedLobby != null)
        {
            lobbyUpdateTimer -= Time.deltaTime;

            if (lobbyUpdateTimer < 0)
            {
                lobbyUpdateTimer = 5;

                try
                {
                    Lobby lobby = await LobbyService.Instance.GetLobbyAsync(joinedLobby.Id);
                    joinedLobby = lobby;

                }
                catch (LobbyServiceException e)
                {
                    if (e.Reason == LobbyExceptionReason.LobbyNotFound)
                    {
                        hostLobby = null;
                        joinedLobby = null;

                    }
                    else
                        Debug.LogError(e.Message);

                }

            }

        }

    }

    private void HandlePeriodicListLobbies()
    {
        if (joinedLobby == null && AuthenticationService.Instance.IsSignedIn && SceneManager.GetActiveScene().name.Contains("Lobby"))
        {
            listLobbiesTimer -= Time.deltaTime;

            if (listLobbiesTimer < 0)
            {
                listLobbiesTimer = 3;
                ListLobbies();

            }

        }

    }

    public async void CreateLobby()
    {
        try
        {
            string lobbyName = createRoomInputField.text.Trim();
            int maxPlayers = 4;

            if (gameMode == "Survivor")
            {
                maxPlayers = 5;

            }

            if (gameMode == "Creature")
            {
                maxPlayers = 2;

            }

            if (lobbyName.Length < 3 || lobbyName.Length > 25)
            {
                return;

            }

            lobbyPanel.gameObject.SetActive(false);
            transitionPanel.gameObject.SetActive(true);

            CreateLobbyOptions createLobbyOptions = new CreateLobbyOptions()
            {
                IsPrivate = false,
                Player = GetPlayer(),
                Data = new Dictionary<string, DataObject>
                {
                    {
                        "GameMode", new DataObject(DataObject.VisibilityOptions.Public, gameMode, DataObject.IndexOptions.S1)

                    },
                    {
                        "MapIndex", new DataObject(DataObject.VisibilityOptions.Public, "", DataObject.IndexOptions.S2)

                    },
                    {
                        "BackgroundIndex", new DataObject(DataObject.VisibilityOptions.Public, "", DataObject.IndexOptions.S3)

                    },
                    {
                        "MountainIndex", new DataObject(DataObject.VisibilityOptions.Public, "", DataObject.IndexOptions.S4)

                    },

                }

            };

            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, maxPlayers, createLobbyOptions);
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(3);
            string relayJoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            await LobbyService.Instance.UpdateLobbyAsync(lobby.Id, new UpdateLobbyOptions
            {
                Data = new Dictionary<string, DataObject>
                {
                    {
                        "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Member, relayJoinCode)

                    }

                }

            });

            // wss on all platforms: WebGL clients can only connect over WebSockets,
            // so a desktop host must accept wss too for cross-play. Build the relay
            // data from the allocation's wss endpoint (isSecure alone only enables
            // DTLS on UDP, which is NOT WebSocket) and apply it in the game scene.
            relayServerData = AllocationUtils.ToRelayServerData(allocation, "wss");
            hostLobby = lobby;
            joinedLobby = lobby;
            StartHost();

        }
        catch (LobbyServiceException ex)
        {
            Debug.LogError(ex.Message);
            lobbyPanel.gameObject.SetActive(true);
            transitionPanel.gameObject.SetActive(false);

        }

    }

    private async void ListLobbies()
    {
        QueryLobbiesOptions queryLobbiesOptions = new()
        {
            Count = 25,

            Filters = new List<QueryFilter>
            {
                new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT),
                new QueryFilter(QueryFilter.FieldOptions.S1, gameMode, QueryFilter.OpOptions.EQ)

            },

            Order = new List<QueryOrder>
            {
                new QueryOrder(false, QueryOrder.FieldOptions.Created)

            }

        };

        QueryResponse queryResponse = await LobbyService.Instance.QueryLobbiesAsync(queryLobbiesOptions);

        foreach (RoomItem roomItem in roomItemsList)
        {
            Destroy(roomItem.gameObject);

        }

        roomItemsList.Clear();

        foreach (Lobby lobby in queryResponse.Results)
        {
            RoomItem newRoomItem = Instantiate(roomItemPrefab, roomListContentObject);
            roomItemsList.Add(newRoomItem);
            newRoomItem.SetLobby(lobby);

        }

    }

    public async void QuickJoinLobby()
    {
        try
        {
            lobbyPanel.gameObject.SetActive(false);
            transitionPanel.gameObject.SetActive(true);

            QuickJoinLobbyOptions options = new QuickJoinLobbyOptions()
            {
                Player = GetPlayer()

            };

            Lobby lobby = await LobbyService.Instance.QuickJoinLobbyAsync(options);
            string relayJoinCode = lobby.Data["RelayJoinCode"].Value;
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayJoinCode);

            // wss on all platforms so WebGL and desktop clients can share a host.
            // Applied to the transport in the game scene, just before StartClient.
            relayServerData = AllocationUtils.ToRelayServerData(joinAllocation, "wss");
            joinedLobby = lobby;
            StartClient();

        }
        catch (LobbyServiceException e)
        {
            Debug.LogError($"Lobby Service Exception: {e.Message}");
            lobbyPanel.gameObject.SetActive(true);
            transitionPanel.gameObject.SetActive(false);

        }

    }

    public async void JoinLobbyByCode()
    {
        try
        {
            if (joinRoomInputField.text.Length < 3 || joinRoomInputField.text.Length > 25)
            {
                return;

            }

            lobbyPanel.gameObject.SetActive(false);
            transitionPanel.gameObject.SetActive(true);

            JoinLobbyByCodeOptions joinLobbyByCodeOptions = new()
            {
                Player = GetPlayer()

            };

            string lobbyCode = joinRoomInputField.text;
            Lobby lobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode, joinLobbyByCodeOptions);
            string relayJoinCode = lobby.Data["RelayJoinCode"].Value;
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayJoinCode);

            // wss on all platforms so WebGL and desktop clients can share a host.
            // Applied to the transport in the game scene, just before StartClient.
            relayServerData = AllocationUtils.ToRelayServerData(joinAllocation, "wss");
            joinedLobby = lobby;
            StartClient();

        }
        catch (LobbyServiceException e)
        {
            Debug.LogError(e.Message);
            lobbyPanel.gameObject.SetActive(true);
            transitionPanel.gameObject.SetActive(false);

        }

    }

    public async void JoinLobbyById(string lobbyId)
    {
        try
        {
            lobbyPanel.gameObject.SetActive(false);
            transitionPanel.gameObject.SetActive(true);

            JoinLobbyByIdOptions joinLobbyByIdOptions = new JoinLobbyByIdOptions()
            {
                Player = GetPlayer()

            };

            Lobby lobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId, joinLobbyByIdOptions);
            string relayJoinCode = lobby.Data["RelayJoinCode"].Value;
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayJoinCode);

            // wss on all platforms so WebGL and desktop clients can share a host.
            // Applied to the transport in the game scene, just before StartClient.
            relayServerData = AllocationUtils.ToRelayServerData(joinAllocation, "wss");
            joinedLobby = lobby;
            StartClient();

        }
        catch (LobbyServiceException e)
        {
            Debug.LogError(e.Message);
            lobbyPanel.gameObject.SetActive(true);
            transitionPanel.gameObject.SetActive(false);

        }

    }

    private async void DeleteLobby()
    {
        if (joinedLobby == null) return;
        string lobbyId = joinedLobby.Id;
        joinedLobby = null;

        try
        {
            await LobbyService.Instance.DeleteLobbyAsync(lobbyId);

        }
        catch (LobbyServiceException e)
        {
            if (e.Reason != LobbyExceptionReason.LobbyNotFound)
                Debug.LogError(e.Message);

        }

    }

    private async void LeaveLobby()
    {
        if (joinedLobby == null) return;

        try
        {
            bool wasHost = joinedLobby.Players.Count > 0 &&
                           AuthenticationService.Instance.PlayerId == joinedLobby.Players[0].Id;

            string lobbyId = joinedLobby.Id;
            await LobbyService.Instance.RemovePlayerAsync(lobbyId, AuthenticationService.Instance.PlayerId);

            if (wasHost)
            {
                MigrateLobbyHost();

            }
            else
            {
                joinedLobby = null;

            }

        }
        catch (LobbyServiceException e)
        {
            if (e.Reason == LobbyExceptionReason.LobbyNotFound)
                joinedLobby = null;
            else
                Debug.LogError(e.Message);

        }

    }

    private async void MigrateLobbyHost()
    {
        if (joinedLobby == null || joinedLobby.Players.Count <= 1)
        {
            DeleteLobby();
            return;

        }

        try
        {
            hostLobby = await LobbyService.Instance.UpdateLobbyAsync(hostLobby.Id, new UpdateLobbyOptions()
            {
                HostId = joinedLobby.Players[1].Id

            });

        }
        catch (LobbyServiceException e)
        {
            if (e.Reason != LobbyExceptionReason.LobbyNotFound)
                Debug.LogError(e.Message);

        }

        joinedLobby = null;

    }

    private void PrintPlayers(Lobby lobby)
    {
        foreach (Player player in lobby.Players)
        {
            //Debug.Log(player.Id + " " + player.Data["PlayerName"].Value);

        }

    }

    public Player GetPlayer()
    {
        string displayName = userManager.user.username.Length > 0
            ? char.ToUpper(userManager.user.username[0]) + userManager.user.username.Substring(1)
            : userManager.user.username;

        return new Player
        {
            Data = new Dictionary<string, PlayerDataObject>
            {
                {
                    "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, displayName)

                }

            }

        };

    }

    private void ClientConnected(ulong id)
    {

    }

    private void ClientDisconnected(ulong id)
    {
        // Server side: a remote player left. NGO is supposed to despawn their objects,
        // but over Relay that doesn't always happen, leaving a frozen "ghost" on every
        // screen. Explicitly despawn everything they still own.
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer &&
            id != NetworkManager.Singleton.LocalClientId)
        {
            DespawnClientObjects(id);
            return;
        }

        // Our own disconnection: leave the lobby.
        if (joinedLobby == null) return;
        if (NetworkManager.Singleton != null && id != NetworkManager.Singleton.LocalClientId) return;

        LeaveLobby();
    }

    private void DespawnClientObjects(ulong clientId)
    {
        if (NetworkManager.Singleton.SpawnManager == null) return;

        List<NetworkObject> owned = new List<NetworkObject>();
        foreach (var pair in NetworkManager.Singleton.SpawnManager.SpawnedObjects)
        {
            if (pair.Value != null && pair.Value.OwnerClientId == clientId)
                owned.Add(pair.Value);
        }

        foreach (NetworkObject networkObject in owned)
        {
            if (networkObject != null && networkObject.IsSpawned)
                networkObject.Despawn();
        }
    }

    private void SetupEvents()
    {
        AuthenticationService.Instance.SignedIn += () => {

            //Debug.Log($"PlayerID: {AuthenticationService.Instance.PlayerId}");
            //Debug.Log($"Access Token: {AuthenticationService.Instance.AccessToken}");

        };

        AuthenticationService.Instance.SignInFailed += (err) => {

            //Debug.LogError(err);

        };

        AuthenticationService.Instance.SignedOut += () => {

            //Debug.Log("Player signed out.");

        };

    }

    private void StartHost()
    {
        isHost = true;
        SceneManager.LoadScene(GetGameSceneName());
    }

    private void StartClient()
    {
        isHost = false;
        SceneManager.LoadScene(GetGameSceneName());
    }

    // Called by the game-scene managers once the game scene is loaded. Applies the
    // relay data built in the lobby (which does not survive as transport state
    // across the scene load) and then starts networking, so players spawn in the
    // game scene where their scripts expect GameManager and the camera to exist.
    public void StartNetwork()
    {
        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.UseWebSockets = true;
        transport.SetRelayServerData(relayServerData);

        if (isHost) NetworkManager.Singleton.StartHost();
        else NetworkManager.Singleton.StartClient();
    }

    private string GetGameSceneName()
    {
        string activeScene = SceneManager.GetActiveScene().name;

        if (activeScene == "MPSLobby") return "MPSGame";
        if (activeScene == "MPPLobby") return "MPPGame";
        if (activeScene == "MPSVLobby") return "MPSVGame";
        if (activeScene == "MPCLobby") return "NetArena";

        return null;
    }

    public void Back()
    {
        SceneManager.LoadScene("GameOptions");

    }

}
