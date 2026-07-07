using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class FallingObjects : MonoBehaviour
{
    public GameObject objectPrefab;
    private bool isTriggered = false;
    private float spawnTime = 0;
    private MPPGameManager gameManager;

    private void Start()
    {
        gameManager = GameObject.Find("GameManager").GetComponent<MPPGameManager>();
    }

    private void Update()
    {
        // Only the server spawns networked objects; they then replicate to every
        // client. Spawning them with a plain Instantiate (the previous behaviour)
        // created unspawned NetworkObjects that did not replicate and misbehaved
        // once a NetworkManager was running.
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

        spawnTime += Time.deltaTime;

        if (spawnTime > 0.1f && isTriggered && gameManager.maps[1].activeInHierarchy)
        {
            GameObject singleObject = Instantiate(objectPrefab, new Vector3(Random.Range(40f, 100f), 50), Quaternion.identity);
            NetworkObject netObj = singleObject.GetComponent<NetworkObject>();
            netObj.Spawn();
            StartCoroutine(DespawnAfter(netObj, 3f));
            spawnTime = 0;
        }
    }

    private IEnumerator DespawnAfter(NetworkObject netObj, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (netObj != null && netObj.IsSpawned)
            netObj.Despawn();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
            isTriggered = true;
    }
}
