using UnityEngine;

/// <summary>
/// NetArena giriş noktası. İki yolu köprüler:
/// - Relay akışı (ana oyun MP menüsü → MPCLobby): persistent ServicesManager vardır →
///   IP tabanlı NetLobby overlay'ini kapat ve relay verisiyle StartNetwork() çağır
///   (MPPGameManager'ın yaptığı gibi, oyuncu bu sahnede spawn olur).
/// - Standalone akışı (ServicesManager yok): NetLobby'yi bırak (IP ile host/join).
/// </summary>
public class CreatureNetBootstrap : MonoBehaviour
{
    void Start()
    {
        var sm = ServicesManager.Instance;
        if (sm == null) return;   // standalone: NetLobby IP akışı devrede

        // relay akışı: IP lobisini kapat, lobide kurulan relay verisiyle ağı başlat
        var netLobby = FindFirstObjectByType<NetLobby>(FindObjectsInactive.Include);
        if (netLobby != null) netLobby.gameObject.SetActive(false);

        sm.StartNetwork();
    }
}
