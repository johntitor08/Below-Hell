using UnityEngine;

/// <summary>Arena oyuncusu işaretçisi: index, dövüş canı (Damageable), doğuş noktası, skor.</summary>
public class ArenaPlayer : MonoBehaviour
{
    public int index;
    public Damageable hp;
    public Vector3 spawn;
    public int roundWins;
    public string creatureName = "";
    public bool IsDown => hp == null || hp.hp <= 0;
}
