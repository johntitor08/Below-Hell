using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bolum durumu: dogus noktasi, dusme (void) kurtarma, kazanma ekrani, yeniden baslatma.
/// Cekirdek dongu: kesfet -> Oz topla -> donus -> yol ac -> cikisa ulas.
/// </summary>
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Player")]
    public Transform player;
    public Vector3 spawnPoint;
    public float voidY = -20f;          // bu Y'nin altina dusen oyuncu doguş noktasina doner

    [Header("Akis")]
    public string nextScene = "";          // sonraki bolum sahnesi (bos = oyun biter)
    public float nextLevelDelay = 1.2f;    // kazanma ekrani sonrasi sonraki bolume gecis

    public bool Completed { get; private set; }
    public bool GameFinished { get; private set; }

    Rigidbody2D playerRb;
    EssenceController playerEssence;
    float completeTimer;

    void Awake()
    {
        Instance = this;
        if (player == null)
        {
            var ec = FindAnyObjectByType<EssenceController>();
            if (ec != null) player = ec.transform;
        }
        if (player != null)
        {
            spawnPoint = player.position;
            playerRb = player.GetComponent<Rigidbody2D>();
            playerEssence = player.GetComponent<EssenceController>();
        }

        // devam noktasi: bu bolume girildi -> ilerlemeyi kaydet
        GameProgress.Save(gameObject.scene.name);
    }

    void Update()
    {
        if (player == null) return;

        // void'e dusme -> kurtar
        if (!Completed && player.position.y < voidY) Respawn();

        // bolum tamamlandi -> gecikmeli sonraki bolume gecis
        if (Completed && !GameFinished && completeTimer > 0f)
        {
            completeTimer -= Time.deltaTime;
            if (completeTimer <= 0f) LoadNext();
        }

        // R: yeniden basla
        if (Input.GetKeyDown(KeyCode.R)) Restart();
    }

    public void CompleteLevel()
    {
        if (Completed) return;
        Completed = true;

        // tasinan Oz'u kaydet, ilerlemeyi arttir
        int currentOz = playerEssence != null ? playerEssence.oz : 0;
        GameProgress.CompleteLevel(currentOz);

        GameFinished = string.IsNullOrEmpty(nextScene);   // sonraki bolum yoksa oyun bitti
        if (GameFinished) GameProgress.ClearSave();        // biten oyun devam edilemez
        completeTimer = nextLevelDelay;
        Debug.Log($"Bolum tamamlandi! Tasinan Oz={currentOz}, sonraki bolum={(GameFinished ? "YOK (oyun bitti)" : nextScene)}");
    }

    void LoadNext()
    {
        if (!string.IsNullOrEmpty(nextScene)) SceneManager.LoadScene(nextScene);
    }

    public void Respawn()
    {
        player.position = spawnPoint;
        if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
    }

    public void Restart()
    {
        if (GameFinished)
        {
            // oyun bitti -> ana menuye don
            GameProgress.Reset();
            Time.timeScale = 1f;
            SceneManager.LoadScene("CreatureMenu");
            return;
        }
        Completed = false;
        completeTimer = 0f;
        Respawn();
    }

    void OnGUI()
    {
        if (!Completed) return;
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 34,
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
        float w = 500, h = 120;
        var r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        GUI.Box(r, GUIContent.none);
        string msg = GameFinished
            ? "GAME COMPLETE!\n\n<size=16>R: main menu</size>"
            : "LEVEL COMPLETE\n\n<size=16>Loading next level...</size>";
        GUI.Label(r, msg, new GUIStyle(style) { richText = true });
    }
}
