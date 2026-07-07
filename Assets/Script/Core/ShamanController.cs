using UnityEngine;

#if !UNITY_WEBGL

using Firebase.Database;

#endif

using TMPro;
using Unity.Netcode;
using UnityEngine.UI;
using System.Collections.Generic;
using Unity.Services.Lobbies.Models;
using Unity.Services.Lobbies;

public class ShamanController : MonoBehaviour
{
#if !UNITY_WEBGL

    private DatabaseReference databaseReference;

#endif

    private ServicesManager servicesManager;
    private UserManager userManager;
    private MPSVGameManager gameManager;
    private SetFirst setFirst;
    private GameObject cannonball;
    private readonly float movementSpeed = 15;
    private int selectedMaterialIndex = 0;
    private float placementAngle = 0f;
    private float placeCooldownTimer = 0f;
    private GameObject previewObject;
    private readonly Dictionary<int, Queue<NetworkObject>> placedMaterials = new();
    private readonly List<Image> slotBackgrounds = new();
    private readonly List<Image> slotCooldowns = new();
    private readonly List<PlayerNameItem> playerNameItems = new();
    private int mapIndex;
    private int mapBackground;
    private int mapMountain;
    private int playerCount = 0;

    private void Start()
    {
        userManager = GameObject.Find("UserData").GetComponent<UserManager>();
        servicesManager = GameObject.Find("NetworkManager").GetComponent<ServicesManager>();
        gameManager = GameObject.Find("GameManager").GetComponent<MPSVGameManager>();
        setFirst = GameObject.Find("GameManager").GetComponent<SetFirst>();
        gameManager.registrationDateText.text = "Registration Date: " + userManager.user.registrationDate.ToString().Split(' ')[0];

#if UNITY_WEBGL

        StartCoroutine(setFirst.GetFirstFromDatabase(userManager.user, userManager.IdToken));

#else

        databaseReference = FirebaseDatabase.DefaultInstance.RootReference;
        StartCoroutine(setFirst.GetFirstFromDatabase(databaseReference, userManager.user));

#endif

        gameManager.sendMessageButton.onClick.AddListener(SendMessage);
        gameManager.setProfileImageButton.SetActive(true);
        SetLobbyMap();
        StartCoroutine(gameManager.GetFriendsFromDatabase());

        if (string.IsNullOrEmpty(userManager.user.tribe))
        {
            gameManager.tribeNameText.gameObject.SetActive(false);
            Vector2 genderText = gameManager.genderText.transform.localPosition;
            genderText.y -= 75;
            gameManager.genderText.transform.localPosition = genderText;
        }

        BuildHUD();
    }

    private void Update()
    {
        UpdateHUD();

        if (!gameManager.isOnInputChatField)
        {
            float verticalHareket = Input.GetAxis("Vertical") * movementSpeed * Time.deltaTime;
            transform.Translate(0, verticalHareket, 0, Space.World);
            float horizontalHareket = Input.GetAxis("Horizontal") * movementSpeed * Time.deltaTime;
            transform.Translate(horizontalHareket, 0, 0);

            HandleBuilding();

            transform.position = new Vector3(
                Mathf.Clamp(transform.position.x, 0, 150),
                Mathf.Clamp(transform.position.y, 0, 60),
                -10);

            gameManager.usernameText.text = userManager.user.username;
            gameManager.firstText.text = "First: " + userManager.user.first;
            gameManager.genderText.text = "Gender: " + userManager.user.gender;

            if (!string.IsNullOrEmpty(userManager.user.tribe))
                gameManager.tribeNameText.text = "Tribe: " + userManager.user.tribe;

            gameManager.panelPlayerList.SetActive(Input.GetKey(KeyCode.Tab));

            if (Input.GetKeyDown(KeyCode.P))
                gameManager.profilePanel.SetActive(!gameManager.profilePanel.activeInHierarchy);
            else if (Input.GetKeyDown(KeyCode.Escape))
                gameManager.panelOptions.SetActive(!gameManager.panelOptions.activeInHierarchy);
            else if (Input.GetKeyDown(KeyCode.C))
                gameManager.canvasChat.SetActive(!gameManager.canvasChat.activeInHierarchy);
            else if (Input.GetKeyDown(KeyCode.F))
                gameManager.friendListPanel.SetActive(!gameManager.friendListPanel.activeInHierarchy);

            if (servicesManager.joinedLobby?.Data != null &&
                servicesManager.joinedLobby.Data.ContainsKey("MapIndex") &&
                !string.IsNullOrEmpty(servicesManager.joinedLobby.Data["MapIndex"].Value) &&
                mapIndex.ToString() != servicesManager.joinedLobby.Data["MapIndex"].Value)
                GetLobbyMap();

            UpdatePlayerList();
        }
    }

    // Shaman drag-and-drop building. Number keys pick a material. Press and hold
    // left mouse to summon a translucent preview, drag to choose the spawn point,
    // scroll to rotate, and release to place it. Right-click cancels. The Shaman is
    // the host (= server), so materials are spawned directly. Falls back to the
    // original single cannonball until shamanMaterials is configured.
    private void HandleBuilding()
    {
        placeCooldownTimer -= Time.deltaTime;

        ShamanMaterial[] materials = gameManager.shamanMaterials;

        if (materials == null || materials.Length == 0)
        {
            if (Input.GetMouseButtonDown(0) && placeCooldownTimer <= 0f)
            {
                Vector3 clickPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                clickPosition.z = 0;
                if (cannonball) Destroy(cannonball);
                cannonball = Instantiate(gameManager.cannonballPrefab, clickPosition, Quaternion.identity);
                cannonball.GetComponent<NetworkObject>().Spawn();
                placeCooldownTimer = 3f;
            }
            return;
        }

        if (previewObject == null)
        {
            for (int i = 0; i < materials.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    selectedMaterialIndex = i;
                    placementAngle = 0f;
                }
            }

            if (Input.GetMouseButtonDown(0))
                BeginPlacement(materials);
        }
        else
        {
            Vector3 position = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            position.z = 0;
            previewObject.transform.position = position;

            float scroll = Input.mouseScrollDelta.y;
            if (scroll != 0f)
                placementAngle += scroll * 15f;
            previewObject.transform.rotation = Quaternion.Euler(0f, 0f, placementAngle);

            if (Input.GetMouseButtonDown(1))
                CancelPlacement();
            else if (Input.GetMouseButtonUp(0))
                ConfirmPlacement(materials);
        }
    }

    private void BeginPlacement(ShamanMaterial[] materials)
    {
        if (placeCooldownTimer > 0f) return;

        selectedMaterialIndex = Mathf.Clamp(selectedMaterialIndex, 0, materials.Length - 1);
        ShamanMaterial material = materials[selectedMaterialIndex];
        if (material == null || material.prefab == null) return;

        Vector3 position = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        position.z = 0;

        // Local, non-networked ghost the shaman drags before committing.
        previewObject = Instantiate(material.prefab, position, Quaternion.Euler(0f, 0f, placementAngle));

        if (previewObject.TryGetComponent(out Rigidbody2D rb))
            rb.simulated = false;
        foreach (Collider2D col in previewObject.GetComponentsInChildren<Collider2D>())
            col.enabled = false;
        foreach (SpriteRenderer sr in previewObject.GetComponentsInChildren<SpriteRenderer>())
        {
            Color c = sr.color;
            c.a = 0.45f;
            sr.color = c;
        }
    }

    private void ConfirmPlacement(ShamanMaterial[] materials)
    {
        Vector3 position = previewObject.transform.position;
        Quaternion rotation = previewObject.transform.rotation;
        Destroy(previewObject);
        previewObject = null;

        ShamanMaterial material = materials[selectedMaterialIndex];
        GameObject placed = Instantiate(material.prefab, position, rotation);
        NetworkObject netObj = placed.GetComponent<NetworkObject>();
        netObj.Spawn();

        // Frozen materials (planks/boxes) become immovable so players can stand on
        // them; unfrozen ones (e.g. cannonball) keep their physics.
        if (material.freezeOnPlace && placed.TryGetComponent(out Rigidbody2D rb))
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        EnforceMaterialLimit(selectedMaterialIndex, netObj, material.maxActive);
        placeCooldownTimer = material.cooldown;
    }

    private void CancelPlacement()
    {
        if (previewObject != null) Destroy(previewObject);
        previewObject = null;
    }

    // Runtime-built material palette shown at the bottom of the screen: an icon per
    // material (from the prefab's sprite), a number key hint, a highlight on the
    // selected one, and a radial cooldown wipe.
    private void BuildHUD()
    {
        ShamanMaterial[] materials = gameManager.shamanMaterials;
        if (materials == null || materials.Length == 0) return;

        GameObject canvasGO = new GameObject("ShamanHUD");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        RectTransform row = new GameObject("Row", typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(canvasGO.transform, false);
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
        row.pivot = new Vector2(0.5f, 0f);
        row.anchoredPosition = new Vector2(0, 24);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        var fitter = row.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        for (int i = 0; i < materials.Length; i++)
        {
            RectTransform slot = new GameObject("Slot" + i, typeof(RectTransform)).GetComponent<RectTransform>();
            slot.SetParent(row, false);
            slot.sizeDelta = new Vector2(72, 72);
            var le = slot.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = 72;

            Image bg = slot.gameObject.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.5f);
            slotBackgrounds.Add(bg);

            SpriteRenderer sr = materials[i].prefab != null ? materials[i].prefab.GetComponent<SpriteRenderer>() : null;

            Image icon = NewHudImage("Icon", slot);
            if (sr != null) { icon.sprite = sr.sprite; icon.color = sr.color; }
            StretchRect(icon.rectTransform, 8);

            Image cooldown = NewHudImage("Cooldown", slot);
            cooldown.color = new Color(0f, 0f, 0f, 0.6f);
            if (sr != null) cooldown.sprite = sr.sprite;
            cooldown.type = Image.Type.Filled;
            cooldown.fillMethod = Image.FillMethod.Radial360;
            cooldown.fillOrigin = (int)Image.Origin360.Top;
            cooldown.fillAmount = 0f;
            StretchRect(cooldown.rectTransform, 8);
            slotCooldowns.Add(cooldown);

            Text num = new GameObject("Num", typeof(RectTransform)).AddComponent<Text>();
            num.transform.SetParent(slot, false);
            num.font = font;
            num.text = (i + 1).ToString();
            num.fontSize = 22;
            num.fontStyle = FontStyle.Bold;
            num.color = Color.white;
            num.alignment = TextAnchor.UpperLeft;
            num.raycastTarget = false;
            StretchRect(num.rectTransform, 4);
        }
    }

    private Image NewHudImage(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    private void StretchRect(RectTransform rt, float margin)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margin, margin);
        rt.offsetMax = new Vector2(-margin, -margin);
    }

    private void UpdateHUD()
    {
        if (slotBackgrounds.Count == 0) return;
        ShamanMaterial[] materials = gameManager.shamanMaterials;

        for (int i = 0; i < slotBackgrounds.Count; i++)
        {
            slotBackgrounds[i].color = (i == selectedMaterialIndex)
                ? new Color(1f, 0.85f, 0.2f, 0.65f)
                : new Color(0f, 0f, 0f, 0.5f);

            float cd = (materials != null && i < materials.Length) ? materials[i].cooldown : 0f;
            slotCooldowns[i].fillAmount = (i == selectedMaterialIndex && placeCooldownTimer > 0f && cd > 0f)
                ? Mathf.Clamp01(placeCooldownTimer / cd)
                : 0f;
        }
    }

    private void EnforceMaterialLimit(int index, NetworkObject netObj, int maxActive)
    {
        if (!placedMaterials.TryGetValue(index, out Queue<NetworkObject> queue))
        {
            queue = new Queue<NetworkObject>();
            placedMaterials[index] = queue;
        }

        queue.Enqueue(netObj);

        while (queue.Count > Mathf.Max(1, maxActive))
        {
            NetworkObject oldest = queue.Dequeue();
            if (oldest != null && oldest.IsSpawned)
                oldest.Despawn();
        }
    }

    private void SendMessage()
    {
        string text = gameManager.messageInputField.text;
        if (string.IsNullOrEmpty(text.Trim()) || text.Length >= 25) return;

        if (text[0] == '/')
        {
            if (text.StartsWith("/profile "))
                StartCoroutine(gameManager.CheckPlayerUsernameFromDatabase(text[9..]));
            else if (text.StartsWith("/friend "))
                StartCoroutine(gameManager.AddFriendToDatabase(text[8..]));
        }
        else
        {
            // The Shaman is the host (server) but has no player object, so broadcast
            // through any spawned player: the ClientRpc runs on every client including
            // this host, so no local display is needed. If nobody has spawned yet,
            // fall back to showing it locally.
            MPSVCharacterComponents anyPlayer = FindObjectOfType<MPSVCharacterComponents>();

            if (anyPlayer != null)
            {
                anyPlayer.ServerBroadcastChat(userManager.user.username, text);
            }
            else
            {
                if (gameManager.messageContentObject.transform.childCount >= 25)
                    Destroy(gameManager.messageContentObject.transform.GetChild(gameManager.messageContentObject.transform.childCount - 1).gameObject);

                GameObject message = Instantiate(gameManager.messagePrefab, gameManager.messageContentObject);
                message.GetComponent<Message>().SetMessageText(userManager.user.username + ": " + text);
                message.transform.localScale = gameManager.messageContentObject.transform.localScale;
            }
        }

        gameManager.messageInputField.text = string.Empty;
    }

    private void UpdatePlayerList()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject player in players)
        {
            if (string.IsNullOrEmpty(player.GetComponentInChildren<Canvas>().transform.Find("PlayerName").GetComponent<TMP_Text>().text))
                return;
        }

        if (playerCount == players.Length) return;
        playerCount = players.Length;
        foreach (PlayerNameItem item in playerNameItems) Destroy(item.gameObject);
        playerNameItems.Clear();

        foreach (GameObject player in players)
        {
            PlayerNameItem newItem = Instantiate(gameManager.playerNameItemPrefab, gameManager.playerNameItemContentObject);
            newItem.SetPlayerNickname(player.GetComponentInChildren<Canvas>().transform.Find("PlayerName").GetComponent<TMP_Text>().text);
            playerNameItems.Add(newItem);
        }
    }

    private async void SetLobbyMap()
    {
        try
        {
            mapIndex = Random.Range(0, gameManager.maps.Length);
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
        catch (LobbyServiceException e) { Debug.LogError(e.Message); }
    }

    private void GetLobbyMap()
    {
        mapIndex = int.Parse(servicesManager.joinedLobby.Data["MapIndex"].Value);
        mapBackground = int.Parse(servicesManager.joinedLobby.Data["BackgroundIndex"].Value);
        mapMountain = int.Parse(servicesManager.joinedLobby.Data["MountainIndex"].Value);

        for (int i = 0; i < gameManager.maps.Length; i++)
            gameManager.maps[i].SetActive(i == mapIndex);

        GameObject.FindWithTag("Background").GetComponent<RawImage>().texture = gameManager.backgrounds[mapBackground];
        GameObject.FindWithTag("Mountain").GetComponent<RawImage>().texture = gameManager.mountains[mapMountain];

        if (gameManager.maps[0].activeInHierarchy)
            transform.position = new Vector2(0, -0.9f);
    }
}
