using TMPro;
using UnityEngine;

public class FriendItem : MonoBehaviour
{
    public TMP_Text playerNameText;

    private IFriendsHost FindHost()
    {
        GameObject manager = GameObject.Find("GameManager");
        return manager != null ? manager.GetComponent<IFriendsHost>() : null;
    }

    public void OpenProfile()
    {
        IFriendsHost host = FindHost();

        if (host != null)
        {
            StartCoroutine(host.CheckPlayerUsernameFromDatabase(playerNameText.text));
        }
    }

    public void RemoveFriend()
    {
        IFriendsHost host = FindHost();

        if (host != null)
        {
            StartCoroutine(host.RemoveFriendFromDatabase(playerNameText.text));
        }
    }
}
