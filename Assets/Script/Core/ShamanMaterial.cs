using UnityEngine;

// One buildable item the Survivor Shaman can place. Configure the list on
// MPSVGameManager.shamanMaterials in the Inspector. Each prefab must be a
// registered network prefab (see DefaultNetworkPrefabs.asset) with a NetworkObject.
[System.Serializable]
public class ShamanMaterial
{
    public string name = "Material";
    public GameObject prefab;

    [Tooltip("Max of this material active at once. Placing more despawns the oldest.")]
    [Min(1)] public int maxActive = 5;

    [Tooltip("Seconds between placements of this material.")]
    [Min(0f)] public float cooldown = 0.25f;

    [Tooltip("Freeze the object in place on spawn (planks/boxes players stand on). " +
             "Leave off for physics objects like the cannonball.")]
    public bool freezeOnPlace = true;
}
