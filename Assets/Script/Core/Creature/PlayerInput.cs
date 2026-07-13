using UnityEngine;

/// <summary>
/// Oyuncu-başına girdi soyutlaması. Macera (tek oyuncu) Unity eksenlerini kullanır;
/// Arena (yerel 2 oyuncu) her oyuncuya ayrı tuş haritası; CPU botu için Ai modu (ArenaBot besler).
/// PlayerController2D + AbilitySystem bunun üzerinden okur (yoksa varsayılan eklenir).
/// </summary>
public class PlayerInput : MonoBehaviour
{
    public enum Mode { UnityAxes, Keys, Ai }
    public Mode mode = Mode.UnityAxes;

    [Header("Keys mode key map (Arena)")]
    public KeyCode kLeft = KeyCode.A, kRight = KeyCode.D, kUp = KeyCode.W, kDown = KeyCode.S;
    public KeyCode kJump = KeyCode.Space;
    public KeyCode kAttack = KeyCode.LeftShift;
    public KeyCode kAbility = KeyCode.F;
    public KeyCode kAbility2 = KeyCode.G;
    public KeyCode kSpecial = KeyCode.C;
    public KeyCode kClimb = KeyCode.LeftControl;

    // Ai modu: bir bot her frame bu alanları set eder
    [HideInInspector] public float aiH, aiV;
    [HideInInspector] public bool aiJumpDown, aiJumpHeld, aiAttackDown, aiAbilityDown, aiAbilityHeld, aiSecondaryDown, aiSpecialDown, aiClimbHeld;

    bool U => mode == Mode.UnityAxes;
    bool A => mode == Mode.Ai;

    public float Horizontal => U ? Input.GetAxisRaw("Horizontal") : A ? aiH : ((Input.GetKey(kRight) ? 1f : 0f) - (Input.GetKey(kLeft) ? 1f : 0f));
    public float Vertical => U ? Input.GetAxisRaw("Vertical") : A ? aiV : ((Input.GetKey(kUp) ? 1f : 0f) - (Input.GetKey(kDown) ? 1f : 0f));

    public bool JumpDown => U ? Input.GetButtonDown("Jump") : A ? aiJumpDown : Input.GetKeyDown(kJump);
    public bool JumpHeld => U ? Input.GetButton("Jump") : A ? aiJumpHeld : Input.GetKey(kJump);

    public bool AttackDown => U ? Input.GetButtonDown("Fire1") : A ? aiAttackDown : Input.GetKeyDown(kAttack);

    public bool AbilityDown => U ? (Input.GetButtonDown("Fire2") || Input.GetKeyDown(KeyCode.F)) : A ? aiAbilityDown : Input.GetKeyDown(kAbility);
    public bool AbilityHeld => U ? Input.GetButton("Fire2") : A ? aiAbilityHeld : Input.GetKey(kAbility);

    public bool SecondaryDown => U ? Input.GetKeyDown(KeyCode.G) : A ? aiSecondaryDown : Input.GetKeyDown(kAbility2);
    public bool SpecialDown => U ? Input.GetKeyDown(KeyCode.C) : A ? aiSpecialDown : Input.GetKeyDown(kSpecial);
    public bool ClimbHeld => U ? Input.GetButton("Fire3") : A ? aiClimbHeld : Input.GetKey(kClimb);

    /// <summary>Ai edge (Down) bayraklarını her frame sonunda temizle — ArenaBot LateUpdate'te çağırır.</summary>
    public void ClearAiEdges()
    {
        aiJumpDown = aiAttackDown = aiAbilityDown = aiSecondaryDown = aiSpecialDown = false;
    }

    public static PlayerInput GetOrDefault(GameObject go)
    {
        var pi = go.GetComponent<PlayerInput>();
        if (pi == null) pi = go.AddComponent<PlayerInput>();
        return pi;
    }
}
