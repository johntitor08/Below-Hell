using UnityEngine;

/// <summary>
/// Arena CPU botu: PlayerInput'u (Ai modu) besler. Rakibe yaklaşır/mesafe tutar,
/// üstündeyse zıplar, menzilde yetenek kullanır. Ortak savaş çekirdeğini insan gibi sürer.
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class ArenaBot : MonoBehaviour
{
    [Range(0f, 1f)] public float difficulty = 0.6f;
    public float preferredDist = 3f;
    public float abilityRange = 3.6f;

    PlayerInput input;
    PlayerController2D ctrl;
    EssenceController ec;
    Transform opponent;
    int selfIndex;

    float abilityCd, jumpCd, decisionTimer;
    float moveX;

    void Start()
    {
        input = GetComponent<PlayerInput>();
        input.mode = PlayerInput.Mode.Ai;
        ctrl = GetComponent<PlayerController2D>();
        ec = GetComponent<EssenceController>();
        var self = GetComponent<ArenaPlayer>();
        selfIndex = self != null ? self.index : 0;
        FindOpponent();
    }

    void FindOpponent()
    {
        foreach (var ap in FindObjectsByType<ArenaPlayer>(FindObjectsSortMode.None))
            if (ap.index != selfIndex) { opponent = ap.transform; break; }
    }

    void Update()
    {
        if (opponent == null) { FindOpponent(); if (opponent == null) return; }
        if (!ctrl.enabled) { input.aiH = input.aiV = 0; return; }   // donuk (round intro)

        float dx = opponent.position.x - transform.position.x;
        float dy = opponent.position.y - transform.position.y;
        float dist = Mathf.Abs(dx);
        int dir = dx >= 0 ? 1 : -1;

        // tepki süresi: belli aralıklarla karar ver
        decisionTimer -= Time.deltaTime;
        if (decisionTimer <= 0f)
        {
            decisionTimer = Mathf.Lerp(0.28f, 0.09f, difficulty);
            if (dist > preferredDist) moveX = dir;                 // yaklaş
            else if (dist < preferredDist * 0.55f) moveX = -dir;   // biraz uzaklaş
            else moveX = Random.value < 0.3f ? dir * 0.3f : 0f;    // beklemede hafif oyna
        }
        input.aiH = moveX;

        var def = ec.Current;
        bool flying = def != null && def.flight;
        input.aiV = flying ? Mathf.Sign(dy) * (Mathf.Abs(dy) > 0.5f ? 1f : 0f) : 0f;

        // zıplama: rakip üstteyse veya ara sıra
        if (jumpCd > 0f) jumpCd -= Time.deltaTime;
        if (ctrl.IsGrounded && jumpCd <= 0f && (dy > 1.3f || Random.value < 0.01f * difficulty))
        {
            input.aiJumpDown = true; input.aiJumpHeld = true; jumpCd = Random.Range(0.8f, 1.6f);
        }
        else input.aiJumpHeld = false;

        // yetenek: menzilde + soğuma bitti → rakibe dön ve kullan
        if (abilityCd > 0f) abilityCd -= Time.deltaTime;
        if (dist < abilityRange && abilityCd <= 0f)
        {
            input.aiH = dir;                 // saldırırken rakibe bak (facing doğru olsun)
            input.aiAbilityDown = true;
            input.aiAbilityHeld = true;      // kirpi yuvarlanma vb. için
            abilityCd = Mathf.Lerp(1.8f, 0.7f, difficulty);
        }
        else input.aiAbilityHeld = input.aiAbilityHeld && dist < abilityRange;
    }

    void LateUpdate()
    {
        if (input != null) input.ClearAiEdges();
    }
}
