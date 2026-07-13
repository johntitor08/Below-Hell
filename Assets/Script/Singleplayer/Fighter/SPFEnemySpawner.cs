using UnityEngine;

/// <summary>
/// Continuously spawns Fighter enemies around the player so the kill-count game keeps going
/// (the scene otherwise ran out of enemies after the pre-placed ones died). Caps concurrent
/// enemies and ramps difficulty by shortening the spawn interval over time.
/// </summary>
public class SPFEnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject[] enemyPrefabs;
    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private float minInterval = 1f;
    [SerializeField] private int maxEnemies = 6;
    [SerializeField] private float spawnDistance = 14f;
    [SerializeField] private float difficultyRampSeconds = 60f;
    [SerializeField] private float levelMinX = -78f;
    [SerializeField] private float levelMaxX = 145f;

    private Transform player;
    private float timer;
    private float elapsed;

    private void Update()
    {
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p == null) return;      // player dead / not yet spawned
            player = p.transform;
        }

        elapsed += Time.deltaTime;
        timer -= Time.deltaTime;

        if (timer > 0f || enemyPrefabs == null || enemyPrefabs.Length == 0) return;

        int alive = Object.FindObjectsByType<SPFEnemyController>(FindObjectsSortMode.None).Length;
        if (alive >= maxEnemies) return;

        timer = CurrentInterval();
        SpawnOne();
    }

    private float CurrentInterval()
    {
        float t = Mathf.Clamp01(elapsed / Mathf.Max(1f, difficultyRampSeconds));
        return Mathf.Lerp(spawnInterval, minInterval, t);
    }

    private void SpawnOne()
    {
        float side = Random.value < 0.5f ? -1f : 1f;
        float x = Mathf.Clamp(player.position.x + side * spawnDistance, levelMinX, levelMaxX);
        var prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        var enemy = Instantiate(prefab, new Vector3(x, player.position.y, 0f), Quaternion.identity);
        enemy.SetActive(true);
    }
}
