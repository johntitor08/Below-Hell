using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MPPGameManager : MonoBehaviour, IFriendsHost
{
    private ServicesManager servicesManager;
    private FriendsService friends;
    private UserManager userManager;
    public GameObject profilePanel;
    public GameObject inventoryPanel;
    public GameObject friendListPanel;
    public GameObject shopPanel;
    public GameObject chestInventoryPanel;
    public TMP_Text usernameText;
    public TMP_Text coinText;
    public TMP_Text firstText;
    public TMP_Text genderText;
    public TMP_Text tribeNameText;
    public TMP_Text registrationDateText;
    public TMP_Text playerCompletedText;
    public GameObject setProfileImageButton;
    public GameObject panelPlayerList;
    public GameObject panelOptions;
    public GameObject panelPlayerCompleted;
    public GameObject canvasChat;
    public GameObject canvasControl;
    public TMP_InputField messageInputField;
    public GameObject messagePrefab;
    public Transform messageContentObject;
    public GameObject[] maps;
    public Texture2D[] backgrounds;
    public Texture2D[] mountains;
    public PlayerNameItem playerNameItemPrefab;
    public Transform playerNameItemContentObject;
    public bool isOnInputChatField = false;
    public string nameOfInventoryItemToUse;
    public Button sendMessageButton;
    public EventTrigger moveLeftButton;
    public EventTrigger moveRightButton;
    public Button moveUpButton;
    public ProfileItem profileItemPrefab;
    public Transform profileItemContentObject;
    public ChestInventoryItem chestInventoryItemPrefab;
    public Transform chestInventoryItemContentObject;
    public GameObject rocketPrefab;
    public GameObject nukePrefab;
    public Texture2D rocketTexture;
    public Texture2D nukeTexture;
    public FriendItem friendItemPrefab;
    public Transform friendItemContentObject;
    public ObjectDatabase slimesDatabase;
    public ObjectAnimationDatabase slimesJumpDatabase;
    public ObjectAnimationDatabase slimesFallDatabase;
    public GameObject[] emojis;
    public int mapIndex;
    public int mapBackground;
    public int mapMountain;
    public float elapsedTime;
    public bool isMapCompleted;
    public bool isNewMapLoaded;
    public string winnerPlayerNickname;

    private void Start()
    {
        servicesManager = GameObject.Find("NetworkManager").GetComponent<ServicesManager>();
        userManager = UserManager.Instance;
        friends = new FriendsService(userManager, profileItemPrefab, profileItemContentObject, friendItemPrefab, friendItemContentObject);
        inventoryPanel.SetActive(false);
        profilePanel.SetActive(false);
        shopPanel.SetActive(false);
        friendListPanel.SetActive(false);
        chestInventoryPanel.SetActive(false);
        panelOptions.SetActive(false);
        canvasChat.SetActive(true);
        panelPlayerCompleted.SetActive(false);
        canvasControl.SetActive(false);
        // Apply the relay data built in the lobby and start networking here, so the
        // player spawns in this scene where GameManager and the camera exist.
        servicesManager.StartNetwork();
    }

    public IEnumerator CheckPlayerUsernameFromDatabase(string playerNickname) => friends.CheckPlayerUsername(playerNickname);

    public IEnumerator GetFriendsFromDatabase() => friends.GetFriends();

    public IEnumerator AddFriendToDatabase(string playerNickname) => friends.AddFriend(playerNickname);

    public IEnumerator RemoveFriendFromDatabase(string playerNickname) => friends.RemoveFriend(playerNickname);

    public void OnSelectInputChatField() { isOnInputChatField = true; }

    public void OnDeselectInputChatField() { isOnInputChatField = false; }

    public void ReturnToGame() { panelOptions.SetActive(false); }

    public void LeaveRoom()
    {
        panelOptions.SetActive(false);
        NetworkManager.Singleton.Shutdown();
        SceneManager.LoadScene("GameOptions");
    }
}
