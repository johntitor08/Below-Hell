#if !UNITY_WEBGL

using Firebase.Database;

#else

using Newtonsoft.Json.Linq;
using UnityEngine.Networking;

#endif

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// MPP ve MPSV GameManager'larında birebir kopya olan sosyal katman:
// profil arama, arkadaş listesini çekme ve arkadaş ekleme/çıkarma.
// GameManager'lar IFriendsHost imzalarını koruyup bu servise delege eder.
public interface IFriendsHost
{
    IEnumerator CheckPlayerUsernameFromDatabase(string playerNickname);
    IEnumerator GetFriendsFromDatabase();
    IEnumerator AddFriendToDatabase(string playerNickname);
    IEnumerator RemoveFriendFromDatabase(string playerNickname);
}

public class FriendsService
{
    private const string DbUrl = "https://below-hell-f2f0f-default-rtdb.firebaseio.com";

    private readonly UserManager userManager;
    private readonly ProfileItem profileItemPrefab;
    private readonly Transform profileItemContentObject;
    private readonly FriendItem friendItemPrefab;
    private readonly Transform friendItemContentObject;

#if !UNITY_WEBGL

    private readonly DatabaseReference databaseReference;

#endif

    public FriendsService(UserManager userManager, ProfileItem profileItemPrefab, Transform profileItemContentObject, FriendItem friendItemPrefab, Transform friendItemContentObject)
    {
        this.userManager = userManager;
        this.profileItemPrefab = profileItemPrefab;
        this.profileItemContentObject = profileItemContentObject;
        this.friendItemPrefab = friendItemPrefab;
        this.friendItemContentObject = friendItemContentObject;

#if !UNITY_WEBGL

        databaseReference = FirebaseDatabase.DefaultInstance.RootReference;

#endif
    }

    private static string NormalizeNickname(string nickname) =>
        (char.ToUpper(nickname[0]) + nickname.Substring(1).ToLower()).Trim();

    private void CreateProfileItem(string nickname, int first, string gender, string registrationDate, bool isOnline, string tribe, string profileImageBase64)
    {
        ProfileItem newProfileItem = Object.Instantiate(profileItemPrefab, profileItemContentObject);
        newProfileItem.profileName.text = nickname;
        newProfileItem.profileFirst.text = "First: " + first;
        newProfileItem.profileGender.text = "Gender: " + gender;
        newProfileItem.profileRegistrationDate.text = "Registration Date: " + registrationDate;
        newProfileItem.profileIsOnline.text = isOnline ? "Player is online" : "Player is offline";

        if (!string.IsNullOrEmpty(tribe))
        {
            newProfileItem.profileTribe.text = "Tribe: " + tribe;
        }
        else
        {
            newProfileItem.profileTribe.gameObject.SetActive(false);
            Vector2 pos = newProfileItem.profileGender.transform.localPosition;
            pos.y -= 75;
            newProfileItem.profileGender.transform.localPosition = pos;
        }

        if (!string.IsNullOrEmpty(profileImageBase64))
        {
            byte[] imageBytes = System.Convert.FromBase64String(profileImageBase64);
            Texture2D texture = new(2, 2);
            texture.LoadImage(imageBytes);
            newProfileItem.profileImage.texture = texture;
        }
    }

    private void CreateFriendItem(string nickname)
    {
        FriendItem item = Object.Instantiate(friendItemPrefab, friendItemContentObject);
        item.playerNameText.text = nickname;
    }

    private void RemoveFriendItem(string nickname)
    {
        foreach (FriendItem fi in friendItemContentObject.GetComponentsInChildren<FriendItem>())
        {
            if (fi.transform.GetChild(0).GetComponentInChildren<TMP_Text>().text == nickname)
            {
                Object.Destroy(fi.gameObject);
                break;
            }
        }
    }

#if !UNITY_WEBGL

    public IEnumerator CheckPlayerUsername(string playerNickname)
    {
        var task = databaseReference.Child("Users").GetValueAsync();
        yield return new WaitUntil(() => task.IsCompleted);

        if (task.Exception != null)
        {
            var inner = task.Exception.InnerException ?? task.Exception;
            Debug.LogError("Failed to check player username: " + inner.Message);
            yield break;
        }

        DataSnapshot usersSnapshot = task.Result;
        if (usersSnapshot == null || !usersSnapshot.HasChildren) yield break;

        string normalizedNickname = NormalizeNickname(playerNickname);

        foreach (var userSnapshot in usersSnapshot.Children)
        {
            DataSnapshot usernameSnapshot = userSnapshot.Child("username");
            if (!usernameSnapshot.Exists || usernameSnapshot.Value.ToString() != normalizedNickname) continue;

            CreateProfileItem(
                normalizedNickname,
                int.Parse(userSnapshot.Child("first").Value.ToString()),
                userSnapshot.Child("gender").Value.ToString(),
                userSnapshot.Child("registrationDate").Value.ToString().Split(' ')[0],
                bool.Parse(userSnapshot.Child("isOnline").Value.ToString()),
                userSnapshot.Child("tribe").Value?.ToString(),
                userSnapshot.Child("profileImage").Value?.ToString());
        }
    }

    public IEnumerator GetFriends()
    {
        var task = databaseReference.Child("Users").Child(userManager.user.userID).Child("friends").GetValueAsync();
        yield return new WaitUntil(() => task.IsCompleted);

        if (task.Exception != null)
        {
            var inner = task.Exception.InnerException ?? task.Exception;
            Debug.LogError("Failed to get friends: " + inner.Message);
            yield break;
        }

        if (!task.Result.Exists) yield break;

        List<string> friends = new();

        foreach (var friendSnapshot in task.Result.Children)
        {
            string friendUsername = friendSnapshot.GetValue(true).ToString();
            friends.Add(friendUsername);
            CreateFriendItem(friendUsername);
        }

        userManager.user.friends = friends.ToArray();
    }

    public IEnumerator AddFriend(string playerNickname)
    {
        playerNickname = NormalizeNickname(playerNickname);
        if (playerNickname == userManager.user.username) yield break;

        var getUsersTask = databaseReference.Child("Users").GetValueAsync();
        yield return new WaitUntil(() => getUsersTask.IsCompleted);
        if (getUsersTask.Exception != null) yield break;

        bool userExists = false;

        foreach (var userSnapshot in getUsersTask.Result.Children)
        {
            DataSnapshot usernameSnapshot = userSnapshot.Child("username");

            if (usernameSnapshot.Exists && usernameSnapshot.Value.ToString() == playerNickname)
            {
                userExists = true;
                break;
            }
        }

        if (!userExists) yield break;

        var friendsRef = databaseReference.Child("Users").Child(userManager.user.userID).Child("friends");
        var getFriendsTask = friendsRef.GetValueAsync();
        yield return new WaitUntil(() => getFriendsTask.IsCompleted);
        if (getFriendsTask.Exception != null) yield break;

        List<string> currentFriends = new();

        if (getFriendsTask.Result.Exists)
            foreach (var fs in getFriendsTask.Result.Children) currentFriends.Add(fs.GetValue(true).ToString());

        if (currentFriends.Contains(playerNickname)) yield break;

        currentFriends.Add(playerNickname);
        userManager.user.friends = currentFriends.ToArray();
        var updateTask = friendsRef.SetValueAsync(currentFriends.ToArray());
        yield return new WaitUntil(() => updateTask.IsCompleted);

        if (updateTask.Exception == null)
        {
            CreateFriendItem(playerNickname);
        }
        else
        {
            var inner = updateTask.Exception.InnerException ?? updateTask.Exception;
            Debug.LogError("Failed to add friend: " + inner.Message);
        }
    }

    public IEnumerator RemoveFriend(string playerNickname)
    {
        var friendsRef = databaseReference.Child("Users").Child(userManager.user.userID).Child("friends");
        var getFriendsTask = friendsRef.GetValueAsync();
        yield return new WaitUntil(() => getFriendsTask.IsCompleted);
        if (getFriendsTask.Exception != null) yield break;

        List<string> currentFriends = new();

        if (getFriendsTask.Result.Exists)
            foreach (var fs in getFriendsTask.Result.Children) currentFriends.Add(fs.GetValue(true).ToString());

        if (!currentFriends.Contains(playerNickname)) yield break;

        currentFriends.Remove(playerNickname);
        userManager.user.friends = currentFriends.ToArray();
        var updateTask = friendsRef.SetValueAsync(currentFriends.ToArray());
        yield return new WaitUntil(() => updateTask.IsCompleted);

        if (updateTask.Exception == null)
        {
            RemoveFriendItem(playerNickname);
        }
        else
        {
            var inner = updateTask.Exception.InnerException ?? updateTask.Exception;
            Debug.LogError("Failed to remove friend: " + inner.Message);
        }
    }

#else

    private string FriendsUrl => DbUrl + "/Users/" + userManager.user.userID + "/friends.json?auth=" + userManager.IdToken;

    private static UnityWebRequest PutJson(string url, string body)
    {
        UnityWebRequest req = new(url, "PUT")
        {
            uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body)),
            downloadHandler = new DownloadHandlerBuffer()
        };
        req.SetRequestHeader("Content-Type", "application/json");
        return req;
    }

    public IEnumerator CheckPlayerUsername(string playerNickname)
    {
        string normalizedNickname = NormalizeNickname(playerNickname);
        string url = DbUrl + "/Users.json?auth=" + userManager.IdToken;
        using UnityWebRequest req = UnityWebRequest.Get(url);
        yield return req.SendWebRequest();
        if (req.result != UnityWebRequest.Result.Success) yield break;

        JObject usersJson = JObject.Parse(req.downloadHandler.text);

        foreach (var userEntry in usersJson)
        {
            JToken userData = userEntry.Value;
            if (userData["username"]?.ToString() != normalizedNickname) continue;

            CreateProfileItem(
                normalizedNickname,
                int.Parse(userData["first"]?.ToString() ?? "0"),
                userData["gender"]?.ToString() ?? "",
                userData["registrationDate"]?.ToString().Split(' ')[0] ?? "",
                bool.Parse(userData["isOnline"]?.ToString() ?? "false"),
                userData["tribe"]?.ToString(),
                userData["profileImage"]?.ToString());
        }
    }

    public IEnumerator GetFriends()
    {
        using UnityWebRequest req = UnityWebRequest.Get(FriendsUrl);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Failed to get friends: " + req.error);
            yield break;
        }

        string jsonResponse = req.downloadHandler.text;
        if (jsonResponse == "null") yield break;

        foreach (var friend in JArray.Parse(jsonResponse))
        {
            CreateFriendItem(friend.ToString());
        }
    }

    public IEnumerator AddFriend(string playerNickname)
    {
        playerNickname = NormalizeNickname(playerNickname);
        if (playerNickname == userManager.user.username) yield break;

        using UnityWebRequest getReq = UnityWebRequest.Get(FriendsUrl);
        yield return getReq.SendWebRequest();
        if (getReq.result != UnityWebRequest.Result.Success) yield break;

        List<string> currentFriends = new();
        string jsonResponse = getReq.downloadHandler.text;

        if (jsonResponse != "null")
            foreach (var f in JArray.Parse(jsonResponse)) currentFriends.Add(f.ToString());

        if (currentFriends.Contains(playerNickname)) yield break;

        currentFriends.Add(playerNickname);
        userManager.user.friends = currentFriends.ToArray();
        using UnityWebRequest putReq = PutJson(FriendsUrl, Newtonsoft.Json.JsonConvert.SerializeObject(currentFriends));
        yield return putReq.SendWebRequest();

        if (putReq.result == UnityWebRequest.Result.Success)
        {
            CreateFriendItem(playerNickname);
        }
        else
        {
            Debug.LogError("Failed to add friend: " + putReq.error);
        }
    }

    public IEnumerator RemoveFriend(string playerNickname)
    {
        using UnityWebRequest getReq = UnityWebRequest.Get(FriendsUrl);
        yield return getReq.SendWebRequest();
        if (getReq.result != UnityWebRequest.Result.Success) yield break;

        string jsonResponse = getReq.downloadHandler.text;
        if (jsonResponse == "null") yield break;

        List<string> currentFriends = new();
        foreach (var f in JArray.Parse(jsonResponse)) currentFriends.Add(f.ToString());

        if (!currentFriends.Contains(playerNickname)) yield break;

        currentFriends.Remove(playerNickname);
        userManager.user.friends = currentFriends.ToArray();
        using UnityWebRequest putReq = PutJson(FriendsUrl, Newtonsoft.Json.JsonConvert.SerializeObject(currentFriends));
        yield return putReq.SendWebRequest();

        if (putReq.result == UnityWebRequest.Result.Success)
        {
            RemoveFriendItem(playerNickname);
        }
        else
        {
            Debug.LogError("Failed to remove friend: " + putReq.error);
        }
    }

#endif
}
