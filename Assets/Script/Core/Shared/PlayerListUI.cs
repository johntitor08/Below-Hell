using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Tab ile açılan oyuncu listesi: "Player" tag'li nesnelerin adlarını
// toplayıp liste öğelerini yeniler. MPS, MPP ve MPSV karakter
// bileşenlerindeki birebir kopyaların ortak hali.
public class PlayerListUI
{
    private readonly PlayerNameItem itemPrefab;
    private readonly Transform contentObject;
    private readonly List<PlayerNameItem> items = new();

    public int PlayerCount { get; private set; }

    public PlayerListUI(PlayerNameItem itemPrefab, Transform contentObject)
    {
        this.itemPrefab = itemPrefab;
        this.contentObject = contentObject;
    }

    public void Refresh()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject player in players)
        {
            if (string.IsNullOrEmpty(GetNameText(player).text)) return;
        }

        if (PlayerCount == players.Length) return;

        PlayerCount = players.Length;

        foreach (PlayerNameItem item in items)
        {
            Object.Destroy(item.gameObject);
        }

        items.Clear();

        foreach (GameObject player in players)
        {
            PlayerNameItem newItem = Object.Instantiate(itemPrefab, contentObject);
            newItem.SetPlayerNickname(GetNameText(player).text);
            items.Add(newItem);
        }
    }

    private static TMP_Text GetNameText(GameObject player) =>
        player.GetComponentInChildren<Canvas>().transform.Find("PlayerName").GetComponent<TMP_Text>();
}
