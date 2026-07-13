using UnityEngine;
using TMPro;
using System.Collections;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine.UI;
using System.Collections.Generic;
using Unity.Services.Lobbies.Models;
using Unity.Services.Lobbies;

#if !UNITY_WEBGL

using Firebase.Database;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(LineRenderer))]

#else

using UnityEngine.Networking;

#endif

#if UNITY_ANDROID

using UnityEngine.EventSystems;
using static UnityEngine.EventSystems.EventTrigger;

#endif

public class MPPCharacterComponents : NetworkBehaviour
{
#if !UNITY_WEBGL

    private DatabaseReference databaseReference;

#endif

    private static readonly WaitForSeconds _waitForSeconds0_1 = new(0.1f);
    private ServicesManager servicesManager;
    private UserManager userManager;
    private MPPGameManager gameManager;
    private SetFirst setFirst;
    private InventorySystem inventorySystem;
    private float horizontal;
    [SerializeField] private float speed;
    [SerializeField] private float jumpingPower;
    private bool canJump;
    private bool isFacingRight = true;
    [SerializeField] private float wallSlidingSpeed;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform wallCheck;
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private LayerMask fistWallLayer;
    [SerializeField] private LayerMask trampolineLayer;
    [SerializeField] private LayerMask finishLayer;
    [SerializeField] private LayerMask waterLayer;
    [SerializeField] private LayerMask chestLayer;
    [SerializeField] private TMP_Text usernameText;
    [SerializeField] private Transform objectLaunchPoint;
    private readonly NetworkVariable<FixedString64Bytes> netNickname = new(writePerm: NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<int> netSkinIndex = new(-1, writePerm: NetworkVariableWritePermission.Owner);
    private readonly List<PlayerNameItem> playerNameItems = new();
    private bool isMapCompleted;
    private string winnerPlayerNickname;
    private LineRenderer lineRenderer;
    private GameObject emoji;
    private int mapIndex;
    private int mapBackground;
    private int mapMountain;
    private float elapsedTime;
    private readonly float launchSpeed = 10;
    private readonly float arrowWidth = 0.1f;
    private readonly float arrowMaxLength = 3;
    private bool isJumped = false;
    private bool isFell = true;
    private float emojiTime = 0;
    private int playerCount = 0;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        userManager = GameObject.Find("UserData").GetComponent<UserManager>();
        servicesManager = GameObject.Find("NetworkManager").GetComponent<ServicesManager>();
        gameManager = GameObject.Find("GameManager").GetComponent<MPPGameManager>();
        setFirst = GameObject.Find("GameManager").GetComponent<SetFirst>();
        inventorySystem = GameObject.Find("GameManager").GetComponent<InventorySystem>();
        gameManager.registrationDateText.text = "Registration Date: " + userManager.user.registrationDate.ToString().Split(' ')[0];
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.startWidth = arrowWidth;
        lineRenderer.endWidth = arrowWidth;

        // Each player's nickname and skin are networked and written by their owner,
        // so every client shows the correct identity on every character. Previously
        // names were matched to characters by arbitrary FindGameObjectsWithTag order
        // and skins used the local user's skin for every character.
        netNickname.OnValueChanged += (_, __) => ApplyNickname();
        netSkinIndex.OnValueChanged += (_, __) => ApplySkin();

        if (IsOwner)
        {
            netNickname.Value = userManager.user.username;
            netSkinIndex.Value = userManager.user.selectedCharacterSkin;
        }

        ApplyNickname();
        ApplySkin();

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

#if UNITY_WEBGL

        StartCoroutine(setFirst.GetFirstFromDatabase(userManager.user, userManager.IdToken));

#else

        databaseReference = FirebaseDatabase.DefaultInstance.RootReference;
        StartCoroutine(setFirst.GetFirstFromDatabase(databaseReference, userManager.user));

#endif

        gameManager.sendMessageButton.onClick.AddListener(SendMessage);

#if UNITY_ANDROID

        gameManager.canvasControl.SetActive(true);

        Entry onPointerDownLeft = new()
        {
            eventID = EventTriggerType.PointerDown
        };

        Entry onPointerDownRight = new()
        {
            eventID = EventTriggerType.PointerDown
        };

        Entry onPointerUp = new()
        {
            eventID = EventTriggerType.PointerUp
        };

        onPointerDownLeft.callback.AddListener((data) => { MoveLeft(); });
        onPointerDownRight.callback.AddListener((data) => { MoveRight(); });
        onPointerUp.callback.AddListener((data) => { StopMoving(); });
        gameManager.moveLeftButton.triggers.Add(onPointerDownLeft);
        gameManager.moveLeftButton.triggers.Add(onPointerUp);
        gameManager.moveRightButton.triggers.Add(onPointerDownRight);
        gameManager.moveRightButton.triggers.Add(onPointerUp);
        gameManager.moveUpButton.onClick.AddListener(MoveUp);

#endif

        foreach (GameObject player in players)
        {
            if (player != gameObject)
            {
                Physics2D.IgnoreCollision(GetComponent<Collider2D>(), player.GetComponent<Collider2D>());
            }
        }

        if (IsOwner)
        {
            usernameText.color = new Color32(250, 209, 17, 255);
            gameManager.setProfileImageButton.SetActive(true);
            SetDefaultMapPropertiesServerRpc();
            StartCoroutine(gameManager.GetFriendsFromDatabase());

            if (string.IsNullOrEmpty(userManager.user.tribe))
            {
                gameManager.tribeNameText.gameObject.SetActive(false);
                Vector2 genderText = gameManager.genderText.transform.localPosition;
                genderText.y -= 75;
                gameManager.genderText.transform.localPosition = genderText;
            }
        }
        else
        {
            usernameText.color = Color.white;
            gameManager.setProfileImageButton.SetActive(false);
        }
    }

    private void Update()
    {
        if (!gameManager.isOnInputChatField && IsOwner)
        {
#if !UNITY_ANDROID

            horizontal = Input.GetAxisRaw("Horizontal");

#endif

            if (IsGrounded())
            {
                canJump = true;

                if (!isFell && rb.linearVelocity.y == 0 && gameObject.name.Contains("Slime"))
                {
                    StartCoroutine(SlimeFallAnimation());
                    isFell = true;
                }
            }
            else if (IsWalled())
            {
                if ((horizontal < 0 && transform.localScale.x > 0) || (horizontal > 0 && transform.localScale.x < 0))
                {
                    canJump = true;
                }
                else
                {
                    canJump = false;
                }
            }
            else if (IsTrampolined())
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpingPower * 2);

                if (!isFell && gameObject.name.Contains("Slime"))
                {
                    StartCoroutine(SlimeFallAnimation());
                    isFell = true;
                }

                canJump = true;
            }
            else if (IsFistWalled())
            {
                canJump = false;
            }
            else if (IsWatered())
            {
                canJump = true;
            }
            else if (IsFinished() && !isMapCompleted && elapsedTime > 10 && !gameManager.panelPlayerCompleted.activeInHierarchy)
            {
                if (playerCount > 1)
                {
                    userManager.user.first++;

#if UNITY_WEBGL

                    StartCoroutine(setFirst.SaveFirstToDatabase(userManager.user, userManager.IdToken));

#else

                    StartCoroutine(setFirst.SaveFirstToDatabase(databaseReference, userManager.user));

#endif
                }

                float finishedTime = Mathf.Round(elapsedTime * 100) / 100;
                elapsedTime = 0;
                PlayerCompletedServerRpc(userManager.user.username, finishedTime);
                isMapCompleted = true;
            }

            if (IsChested())
            {
                if (userManager.user.coin < 12 && gameManager.maps[2].activeInHierarchy)
                {
                    return;
                }

                gameManager.chestInventoryPanel.SetActive(true);
                Collider2D chest = Physics2D.OverlapCircle(wallCheck.position, 0.1f, chestLayer);
                chest.GetComponent<Animator>().SetBool("isOpened", true);
            }
            else
            {
                gameManager.chestInventoryPanel.SetActive(false);
                GameObject[] chests = GameObject.FindGameObjectsWithTag("Chest");

                foreach (GameObject chest in chests)
                {
                    if (Vector2.Distance(transform.position, chest.transform.position) > 0.1f)
                    {
                        chest.GetComponent<Animator>().SetBool("isOpened", false);
                    }
                }
            }

            if (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                if (canJump)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpingPower);

                    if ((!isJumped || IsWatered()) && gameObject.name.Contains("Slime"))
                    {
                        StartCoroutine(SlimeJumpAnimation());
                        isJumped = true;
                    }

                    canJump = false;
                }
                else if (rb.linearVelocity.y > 0)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
                }
            }

            gameManager.usernameText.text = char.ToUpper(userManager.user.username[0]) + userManager.user.username.Substring(1);
            gameManager.firstText.text = "First: " + userManager.user.first.ToString();
            gameManager.coinText.text = userManager.user.coin.ToString();
            gameManager.genderText.text = "Gender: " + userManager.user.gender.ToString();

            if (!string.IsNullOrEmpty(userManager.user.tribe))
            {
                gameManager.tribeNameText.text = "Tribe: " + userManager.user.tribe.ToString();
            }

            if (Input.GetKey(KeyCode.Tab))
            {
                gameManager.panelPlayerList.SetActive(true);
            }
            else
            {
                gameManager.panelPlayerList.SetActive(false);
            }

            if (Input.GetKeyDown(KeyCode.P))
            {
                if (gameManager.profilePanel.activeInHierarchy)
                    gameManager.profilePanel.SetActive(false);
                else
                    gameManager.profilePanel.SetActive(true);
            }
            else if (Input.GetKeyDown(KeyCode.I))
            {
                if (gameManager.inventoryPanel.activeInHierarchy)
                    gameManager.inventoryPanel.SetActive(false);
                else
                    gameManager.inventoryPanel.SetActive(true);
            }
            else if (Input.GetKeyDown(KeyCode.S))
            {
                if (gameManager.shopPanel.activeInHierarchy)
                    gameManager.shopPanel.SetActive(false);
                else
                    gameManager.shopPanel.SetActive(true);
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (gameManager.panelOptions.activeInHierarchy)
                    gameManager.panelOptions.SetActive(false);
                else
                    gameManager.panelOptions.SetActive(true);
            }
            else if (Input.GetKeyDown(KeyCode.C))
            {
                if (gameManager.canvasChat.activeInHierarchy)
                    gameManager.canvasChat.SetActive(false);
                else
                    gameManager.canvasChat.SetActive(true);
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                if (gameManager.maps[0].activeInHierarchy)
                    transform.position = new Vector2(-7, -3.5f);
                else if (gameManager.maps[1].activeInHierarchy)
                    transform.position = new Vector2(-8.5f, 72);
                else if (gameManager.maps[2].activeInHierarchy)
                    transform.position = new Vector2(-5, -1.4f);
                else if (gameManager.maps[3].activeInHierarchy)
                    transform.position = new Vector2(0, 0);
            }
            else if (Input.GetKeyDown(KeyCode.F))
            {
                if (gameManager.friendListPanel.activeInHierarchy)
                    gameManager.friendListPanel.SetActive(false);
                else
                    gameManager.friendListPanel.SetActive(true);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha1)) DisplayEmojiServerRpc(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) DisplayEmojiServerRpc(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) DisplayEmojiServerRpc(2);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) DisplayEmojiServerRpc(3);
            else if (Input.GetKeyDown(KeyCode.Alpha5)) DisplayEmojiServerRpc(4);
            else if (Input.GetKeyDown(KeyCode.Alpha6)) DisplayEmojiServerRpc(5);
            else if (Input.GetKeyDown(KeyCode.Alpha7)) DisplayEmojiServerRpc(6);
            else if (Input.GetKeyDown(KeyCode.Alpha8)) DisplayEmojiServerRpc(7);
            else if (Input.GetKeyDown(KeyCode.Alpha9)) DisplayEmojiServerRpc(8);
            else if (Input.GetKeyDown(KeyCode.Alpha0)) DisplayEmojiServerRpc(9);

            if (objectLaunchPoint.childCount > 0 && emojiTime > 3)
            {
                DestroyEmojiServerRpc();
            }

            if (gameManager.nameOfInventoryItemToUse == "Nuke" || gameManager.nameOfInventoryItemToUse == "Rocket")
            {
                lineRenderer.enabled = true;
                Vector3 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                DrawArrow(objectLaunchPoint.position, mousePosition);

                if (Input.GetMouseButtonDown(0))
                {
                    if (gameManager.nameOfInventoryItemToUse == "Rocket")
                        LaunchRocket(mousePosition);
                    else if (gameManager.nameOfInventoryItemToUse == "Nuke")
                        LaunchNuke(mousePosition);

                    gameManager.nameOfInventoryItemToUse = null;
                }
            }
            else
            {
                lineRenderer.enabled = false;
            }

            if (servicesManager.joinedLobby?.Data != null &&
                servicesManager.joinedLobby.Data.ContainsKey("MapIndex") &&
                !string.IsNullOrEmpty(servicesManager.joinedLobby.Data["MapIndex"].Value) &&
                mapIndex.ToString() != servicesManager.joinedLobby.Data["MapIndex"].Value)
            {
                GetLobbyMap();
            }

            WallSlide();
            Flip();
            UpdatePlayerList();
            elapsedTime += Time.deltaTime;
            emojiTime += Time.deltaTime;
        }
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(horizontal * speed, rb.linearVelocity.y);
    }

    private bool IsGrounded() => Physics2D.OverlapCircle(groundCheck.position, 0.2f, groundLayer);
    private bool IsWalled() => Physics2D.OverlapCircle(wallCheck.position, 0.2f, wallLayer);
    private bool IsTrampolined() => Physics2D.OverlapCircle(groundCheck.position, 0.2f, trampolineLayer);
    private bool IsFistWalled() => Physics2D.OverlapCircle(wallCheck.position, 0.2f, fistWallLayer);
    private bool IsFinished() => Physics2D.OverlapCircle(groundCheck.position, 0.1f, finishLayer);
    private bool IsWatered() => Physics2D.OverlapCircle(groundCheck.position, 0.1f, waterLayer);
    private bool IsChested() => Physics2D.OverlapCircle(wallCheck.position, 0.1f, chestLayer);

    private void ApplyNickname()
    {
        string nickname = netNickname.Value.ToString();
        if (string.IsNullOrEmpty(nickname)) return;
        usernameText.text = char.ToUpper(nickname[0]) + nickname.Substring(1);
    }

    private void ApplySkin()
    {
        if (!gameObject.name.Contains("Slime")) return;
        int skin = netSkinIndex.Value;
        if (skin < 0) return;
        Texture2D texture = gameManager.slimesDatabase.GetObject(skin).objectTexture;
        GetComponent<SpriteRenderer>().sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one / 2, 300);
    }

    private void WallSlide()
    {
        if (IsWalled() && horizontal != 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Clamp(rb.linearVelocity.y, -wallSlidingSpeed, float.MaxValue));
        }
    }

    private void Flip()
    {
        if (isFacingRight && horizontal < 0 || !isFacingRight && horizontal > 0)
        {
            isFacingRight = !isFacingRight;
            Vector3 localScale = transform.localScale;
            localScale.x *= -1;
            transform.localScale = localScale;
            Vector3 usernameTextLocalScale = usernameText.transform.localScale;
            usernameTextLocalScale.x *= -1;
            usernameText.transform.localScale = usernameTextLocalScale;
        }
    }

    private IEnumerator SlimeJumpAnimation()
    {
        if (netSkinIndex.Value < 0)
            yield break;

        ObjectAnimationBase slimeJumpAnimation = gameManager.slimesJumpDatabase.GetObject(netSkinIndex.Value);

        for (int i = 0; i < slimeJumpAnimation.objectAnimationTextures.Length; i++)
        {
            Texture2D characterTexture = slimeJumpAnimation.objectAnimationTextures[i];
            GetComponent<SpriteRenderer>().sprite = Sprite.Create(characterTexture, new Rect(0, 0, characterTexture.width, characterTexture.height), Vector2.one / 2, 300);
            yield return _waitForSeconds0_1;
        }

        isFell = false;
    }

    private IEnumerator SlimeFallAnimation()
    {
        if (netSkinIndex.Value < 0)
            yield break;

        ObjectAnimationBase slimeFallAnimation = gameManager.slimesFallDatabase.GetObject(netSkinIndex.Value);

        for (int i = 0; i < slimeFallAnimation.objectAnimationTextures.Length; i++)
        {
            Texture2D characterTexture = slimeFallAnimation.objectAnimationTextures[i];
            GetComponent<SpriteRenderer>().sprite = Sprite.Create(characterTexture, new Rect(0, 0, characterTexture.width, characterTexture.height), Vector2.one / 2, 300);
            yield return _waitForSeconds0_1;
        }

        isJumped = false;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void DisplayEmojiServerRpc(int emojiId) => DisplayEmojiClientRpc(emojiId);

    [ClientRpc]
    private void DisplayEmojiClientRpc(int emojiId)
    {
        if (objectLaunchPoint.childCount > 0)
        {
            for (int i = 0; i < objectLaunchPoint.childCount; i++)
                Destroy(objectLaunchPoint.GetChild(i).gameObject);
        }

        emoji = Instantiate(gameManager.emojis[emojiId], objectLaunchPoint);
        emoji.transform.SetParent(objectLaunchPoint.transform, true);
        emojiTime = 0;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void DestroyEmojiServerRpc() => DestroyEmojiClientRpc();

    [ClientRpc]
    private void DestroyEmojiClientRpc()
    {
        for (int i = 0; i < objectLaunchPoint.childCount; i++)
            Destroy(objectLaunchPoint.GetChild(i).gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (IsOwner)
        {
            if (collision.gameObject.name == "Spawner")
            {
                if (gameManager.maps[0].activeInHierarchy) transform.position = new Vector2(-7, -3.5f);
                else if (gameManager.maps[1].activeInHierarchy) transform.position = new Vector2(-8.5f, 72);
                else if (gameManager.maps[2].activeInHierarchy) transform.position = new Vector2(-5, -1.4f);
                else if (gameManager.maps[3].activeInHierarchy) transform.position = new Vector2(0, 0);
            }

            if (collision.gameObject.CompareTag("Barrier"))
            {
                if (gameManager.maps[1].activeInHierarchy) transform.position = new Vector2(-8.5f, 72);
                if (gameManager.maps[2].activeInHierarchy) transform.position = new Vector2(-5, -1.4f);
                if (gameManager.maps[3].activeInHierarchy) transform.position = new Vector2(0, 0);
            }

            if (collision.gameObject.CompareTag("Coin"))
            {
                userManager.user.coin++;
                Destroy(collision.gameObject);
            }

            if (collision.gameObject.CompareTag("Item"))
            {
                Texture2D itemImage = collision.gameObject.GetComponent<SpriteRenderer>().sprite.texture;
                string itemName = collision.gameObject.name;
                inventorySystem.AddItem(itemImage, itemName, 1);
                Destroy(collision.gameObject);
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsOwner)
        {
            if (collision.gameObject.CompareTag("Barrier"))
            {
                if (gameManager.maps[1].activeInHierarchy) transform.position = new Vector2(-8.5f, 72);
                if (gameManager.maps[2].activeInHierarchy) transform.position = new Vector2(-5, -1.4f);
                if (gameManager.maps[3].activeInHierarchy) transform.position = new Vector2(0, 0);
            }

            if (collision.gameObject.name == "CornerPoints" && rb.linearVelocity.y < 0)
            {
                rb.AddForce(rb.linearVelocity);
            }
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SetDefaultMapPropertiesServerRpc() => SetDefaultMapPropertiesClientRpc();

    [ClientRpc]
    private void SetDefaultMapPropertiesClientRpc()
    {
        if (IsServer && (IsOwner || isMapCompleted))
            SetLobbyMap();
        else
            GetLobbyMap();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void PlayerCompletedServerRpc(string username, float finishedTime) => PlayerCompletedClientRpc(username, finishedTime);

    [ClientRpc]
    private void PlayerCompletedClientRpc(string username, float finishedTime)
    {
        winnerPlayerNickname = username;
        isMapCompleted = true;
        StartCoroutine(PlayerCompleted(finishedTime));
    }

    private IEnumerator PlayerCompleted(float finishedTime)
    {
        gameManager.panelPlayerCompleted.SetActive(true);
        gameManager.playerCompletedText.text = winnerPlayerNickname + " completed the map in " + finishedTime + " seconds.";
        yield return new WaitForSeconds(2);
        gameManager.panelPlayerCompleted.SetActive(false);

        if (IsServer)
            SetDefaultMapPropertiesServerRpc();
    }

    private void SendMessage()
    {
        string message = gameManager.messageInputField.text;
        if (string.IsNullOrWhiteSpace(message)) return;
        gameManager.messageInputField.text = string.Empty;

        // Show our own message immediately (local echo) instead of waiting for the
        // server round-trip, then broadcast to everyone else.
        HandleChat(userManager.user.username, message, true);
        SendMessageServerRpc(userManager.user.username, message);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SendMessageServerRpc(string username, string message) => BroadcastMessageClientRpc(username, message);

    // Everyone except the sender (the owner already echoed it locally), so there is
    // no duplicate and the sender doesn't wait for the network round-trip.
    [Rpc(SendTo.NotOwner)]
    private void BroadcastMessageClientRpc(string username, string message) => HandleChat(username, message, false);

    private void HandleChat(string username, string message, bool isLocalSender)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > 120) return;

        if (message[0] == '/')
        {
            // A command only affects the player who typed it.
            if (!isLocalSender) return;

            if (message.StartsWith("/profile "))
                StartCoroutine(gameManager.CheckPlayerUsernameFromDatabase(message[9..]));
            else if (message.StartsWith("/friend "))
                StartCoroutine(gameManager.AddFriendToDatabase(message[8..]));

            return;
        }

        if (gameManager.messageContentObject.transform.childCount >= 25)
            Destroy(gameManager.messageContentObject.transform.GetChild(gameManager.messageContentObject.transform.childCount - 1).gameObject);

        string fullText = username + ": " + message;
        GameObject messageObject = Instantiate(gameManager.messagePrefab, gameManager.messageContentObject);
        messageObject.GetComponent<Message>().SetMessageText(fullText);
        messageObject.transform.localScale = gameManager.messageContentObject.transform.localScale;

        RectTransform rt = messageObject.GetComponent<RectTransform>();
        for (int i = 1; i < 8; i++)
        {
            if (fullText.Length > i * 15)
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, rt.sizeDelta.y + 25);
        }
    }

    private void UpdatePlayerList()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject player in players)
        {
            if (string.IsNullOrEmpty(player.GetComponentInChildren<Canvas>().transform.Find("PlayerName").GetComponent<TMP_Text>().text))
                return;
        }

        if (playerCount == players.Length)
            return;

        playerCount = players.Length;

        foreach (PlayerNameItem playerNameItem in playerNameItems)
            Destroy(playerNameItem.gameObject);

        playerNameItems.Clear();

        foreach (GameObject player in players)
        {
            PlayerNameItem newPlayerTextItem = Instantiate(gameManager.playerNameItemPrefab, gameManager.playerNameItemContentObject);
            newPlayerTextItem.SetPlayerNickname(player.GetComponentInChildren<Canvas>().transform.Find("PlayerName").GetComponent<TMP_Text>().text);
            playerNameItems.Add(newPlayerTextItem);
        }
    }

    private async void SetLobbyMap()
    {
        try
        {
            // Pick a different map than the one just finished so the same map is
            // not repeated back-to-back.
            int previousMapIndex = mapIndex;
            do
            {
                mapIndex = Random.Range(0, gameManager.maps.Length);
            }
            while (gameManager.maps.Length > 1 && mapIndex == previousMapIndex);

            mapBackground = Random.Range(0, gameManager.backgrounds.Length);
            mapMountain = Random.Range(mapBackground * 2, mapBackground * 2 + 2);

            servicesManager.hostLobby = await LobbyService.Instance.UpdateLobbyAsync(servicesManager.hostLobby.Id, new UpdateLobbyOptions
            {
                Data = new Dictionary<string, DataObject>
                {
                    { "MapIndex", new DataObject(DataObject.VisibilityOptions.Public, mapIndex.ToString()) },
                    { "BackgroundIndex", new DataObject(DataObject.VisibilityOptions.Public, mapBackground.ToString()) },
                    { "MountainIndex", new DataObject(DataObject.VisibilityOptions.Public, mapMountain.ToString()) }
                }
            });

            servicesManager.joinedLobby = servicesManager.hostLobby;
            GetLobbyMap();
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError(e.Message);
        }
    }

    private void GetLobbyMap()
    {
        // A new map is loading, so this player can complete it again. Without this
        // reset isMapCompleted stayed true forever and no further map could be
        // finished after the first one.
        isMapCompleted = false;

        mapIndex = int.Parse(servicesManager.joinedLobby.Data["MapIndex"].Value);
        mapBackground = int.Parse(servicesManager.joinedLobby.Data["BackgroundIndex"].Value);
        mapMountain = int.Parse(servicesManager.joinedLobby.Data["MountainIndex"].Value);

        for (int i = 0; i < gameManager.maps.Length; i++)
            gameManager.maps[i].SetActive(i == mapIndex);

        GameObject.FindWithTag("Background").GetComponent<RawImage>().texture = gameManager.backgrounds[mapBackground];
        GameObject.FindWithTag("Mountain").GetComponent<RawImage>().texture = gameManager.mountains[mapMountain];

        for (int i = 0; i < gameManager.chestInventoryItemContentObject.childCount; i++)
            Destroy(gameManager.chestInventoryItemContentObject.GetChild(i).gameObject);

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject player in players)
        {
            if (gameManager.maps[0].activeInHierarchy) player.transform.position = new Vector2(-7, -3.5f);
            else if (gameManager.maps[1].activeInHierarchy) player.transform.position = new Vector2(-8.5f, 72);
            else if (gameManager.maps[2].activeInHierarchy) player.transform.position = new Vector2(-5, -1.4f);
            else if (gameManager.maps[3].activeInHierarchy) player.transform.position = new Vector2(0, 0);
        }

        if (gameManager.maps[2].activeInHierarchy)
        {
            ChestInventoryItem newChestInventoryItem = Instantiate(gameManager.chestInventoryItemPrefab, gameManager.chestInventoryItemContentObject);
            newChestInventoryItem.SetItem(gameManager.rocketTexture, "Rocket", 1);
        }
        else if (gameManager.maps[3].activeInHierarchy)
        {
            ChestInventoryItem newChestInventoryItem = Instantiate(gameManager.chestInventoryItemPrefab, gameManager.chestInventoryItemContentObject);
            newChestInventoryItem.SetItem(gameManager.nukeTexture, "Nuke", 1);
        }
    }

    private void LaunchRocket(Vector3 mousePosition)
    {
        LaunchProjectileServerRpc(false, objectLaunchPoint.position, mousePosition);
    }

    private void LaunchNuke(Vector3 mousePosition)
    {
        LaunchProjectileServerRpc(true, objectLaunchPoint.position, mousePosition);
    }

    // The server owns projectiles so they replicate to all clients and their
    // server-gated collision/explosion logic runs. Previously these were spawned
    // with a plain Instantiate on the launching client, so they neither replicated
    // nor (on a client) ran their OnCollisionEnter2D destruction. The launch angle
    // and velocity are recomputed on the server from the passed world positions so
    // the trajectory matches what the launching player aimed at.
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void LaunchProjectileServerRpc(bool isNuke, Vector3 launchPosition, Vector3 targetPosition)
    {
        GameObject prefab = isNuke ? gameManager.nukePrefab : gameManager.rocketPrefab;
        Vector3 direction = targetPosition - launchPosition;
        float launchAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0f, 0f, launchAngle);

        GameObject projectile = Instantiate(prefab, launchPosition, rotation);
        projectile.GetComponent<NetworkObject>().Spawn();

        Rigidbody2D rb = projectile.GetComponent<Rigidbody2D>();
        float launchX = launchSpeed * Mathf.Cos(launchAngle * Mathf.Deg2Rad);
        rb.linearVelocity = new Vector2(launchX, launchSpeed);
    }

    private void DrawArrow(Vector3 startPoint, Vector3 endPoint)
    {
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, startPoint);
        lineRenderer.SetPosition(1, endPoint);
        float lineLength = Vector3.Distance(startPoint, endPoint);

        if (lineLength > arrowMaxLength)
        {
            float ratio = arrowMaxLength / lineLength;
            Vector3 newPosition = Vector3.Lerp(startPoint, endPoint, ratio);
            lineRenderer.SetPosition(1, newPosition);
        }
    }

#if UNITY_ANDROID

    private void MoveLeft() { horizontal = -1; }
    private void MoveRight() { horizontal = 1; }
    private void StopMoving() { horizontal = 0; }

    private void MoveUp()
    {
        if (canJump)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpingPower);

            if ((!isJumped || IsWatered()) && gameObject.name.Contains("Slime"))
            {
                StartCoroutine(SlimeJumpAnimation());
                isJumped = true;
            }

            canJump = false;
        }

        if (rb.linearVelocity.y > 0)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
    }

#endif

}
