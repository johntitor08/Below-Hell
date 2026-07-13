using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class MPSPlayerComponents : NetworkBehaviour
{
    private UserManager userManager;
    private ServicesManager servicesManager;
    [SerializeField] private MPSShootingSystem shootingSystem;
    private SpriteRenderer spriteRenderer;
    private SpriteRenderer spriteRendererIcon;
    private MPSGameManager gameManager;
    [SerializeField] private TMP_Text usernameText;
    private readonly NetworkVariable<FixedString64Bytes> netNickname = new(writePerm: NetworkVariableWritePermission.Owner);
    private readonly List<PlayerNameItem> playerNameItems = new();
    public int maxHealth = 30;
    private int currentHealth;
    private readonly ShooterPowerupTimers powerups = new();
    private readonly InvisibilityFade fade = new();
    private bool invisibleState = false;
    private int playerCount = 0;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        userManager = UserManager.Instance;
        servicesManager = GameObject.Find("NetworkManager").GetComponent<ServicesManager>();
        spriteRendererIcon = transform.Find("MinimapIcon").GetComponent<SpriteRenderer>();
        gameManager = GameObject.Find("GameManager").GetComponent<MPSGameManager>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        currentHealth = maxHealth;

        // Each player's nickname is networked and written by its owner, so every
        // client shows the correct name per character. Previously names were matched
        // to characters via OwnerClientId as a lobby index, which is unreliable.
        netNickname.OnValueChanged += (_, __) => ApplyNickname();

        if (IsOwner)
            netNickname.Value = userManager.user.username;

        ApplyNickname();

        if (IsOwner)
        {
            usernameText.color = new Color32(255, 221, 0, 255);
            transform.position = new Vector3(Random.Range(0, 100), Random.Range(-25, 50));
        }
        else
        {
            usernameText.color = Color.white;
        }
    }

    private void ApplyNickname()
    {
        string nickname = netNickname.Value.ToString();
        if (string.IsNullOrEmpty(nickname)) return;

        if (usernameText != null) usernameText.text = nickname;

        Canvas nameCanvas = GetComponentInChildren<Canvas>();
        Transform nameTransform = nameCanvas != null ? nameCanvas.transform.Find("PlayerName") : null;
        if (nameTransform != null && nameTransform.TryGetComponent(out TMP_Text nameText))
            nameText.text = nickname;
    }

    private void Update()
    {
        if (IsOwner)
        {
            if (powerups.IsInvisible && !invisibleState)
            {
                invisibleState = true;
                BeInvisibleServerRpc();
            }
            else if (!powerups.IsInvisible && invisibleState)
            {
                invisibleState = false;
                BeVisibleServerRpc();
            }

            shootingSystem.fireFrequency = powerups.CurrentFireInterval;
            shootingSystem.isBiggerBullet = powerups.IsBiggerBullet;

            if (Input.GetKey(KeyCode.Tab))
            {
                gameManager.panelPlayerList.SetActive(true);
            }
            else
            {
                gameManager.panelPlayerList.SetActive(false);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                gameManager.panelOptions.SetActive(!gameManager.panelOptions.activeInHierarchy);
            }

            usernameText.text = userManager.user.username;
            UpdatePlayerList();
            powerups.Tick(Time.deltaTime);
        }
    }

    [Rpc(SendTo.Server)]
    public void TakeDamageServerRpc(int damage)
    {
        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            NetworkObject.Despawn();
        }

        UpdateHealthClientRpc(currentHealth);
    }

    [ClientRpc]
    private void UpdateHealthClientRpc(int health)
    {
        currentHealth = health;
    }

    [ClientRpc]
    private void TakeDamageClientRpc(int damageAmount)
    {
        currentHealth -= damageAmount;

        if (currentHealth <= 0)
        {
            if (IsOwner)
            {
                gameManager.panelPlayerDied.SetActive(true);
            }

            if (IsServer)
            {
                Destroy(gameObject);
            }
        }

        spriteRenderer.color -= new Color32(0, 5, 5, 0);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void BeInvisibleServerRpc()
    {
        BeInvisibleClientRpc();
    }

    [ClientRpc]
    private void BeInvisibleClientRpc()
    {
        float alpha = fade.FadeOutAlpha(Time.deltaTime);
        InvisibilityFade.ApplyAlpha(spriteRenderer, alpha);
        InvisibilityFade.ApplyAlpha(spriteRendererIcon, alpha);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void BeVisibleServerRpc()
    {
        BeVisibleClientRpc();
    }

    [ClientRpc]
    private void BeVisibleClientRpc()
    {
        float alpha = fade.FadeInAlpha(Time.deltaTime);
        InvisibilityFade.ApplyAlpha(spriteRenderer, alpha);
        InvisibilityFade.ApplyAlpha(spriteRendererIcon, alpha);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (IsOwner)
        {
            if (powerups.TryConsume(collision, out bool invisibilityJustStarted))
            {
                if (invisibilityJustStarted)
                {
                    fade.BeginFadeOut();
                }

                return;
            }

            if (collision.gameObject.CompareTag("Health"))
            {
                currentHealth += 1;
                spriteRenderer.color += new Color32(0, 5, 5, 0);
                spriteRendererIcon.color += new Color32(0, 5, 5, 0);
                Destroy(collision.gameObject);
            }
        }
    }

    private void UpdatePlayerList()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject player in players)
        {
            if (string.IsNullOrEmpty(player.GetComponentInChildren<Canvas>().transform.Find("PlayerName").GetComponent<TMP_Text>().text))
            {
                return;
            }
        }

        if (playerCount == players.Length)
        {
            return;
        }

        playerCount = players.Length;

        foreach (PlayerNameItem playerNameItem in playerNameItems)
        {
            Destroy(playerNameItem.gameObject);
        }

        playerNameItems.Clear();

        foreach (GameObject player in players)
        {
            PlayerNameItem newPlayerTextItem = Instantiate(gameManager.playerNameItemPrefab, gameManager.playerNameItemContentObject);
            newPlayerTextItem.SetPlayerNickname(player.GetComponentInChildren<Canvas>().transform.Find("PlayerName").GetComponent<TMP_Text>().text);
            playerNameItems.Add(newPlayerTextItem);
        }
    }
}
