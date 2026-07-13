using UnityEngine;

// Shooter modundaki oyuncu hareketinin SP (SPSMovement) ve MP
// (MPSPlayerMovement) tarafından paylaşılan mantığı: eksen girdisiyle
// hız uygulama ve "Speed" toplanabiliriyle geçici hız artışı.
public class SpeedBoostMovement
{
    private const float BoostDuration = 5f;
    private const float BoostMultiplier = 2f;

    private float boostTimeLeft;

    public bool IsBoosted { get; private set; }

    public void Tick(Rigidbody2D rb, float horSpeed, float verSpeed, float deltaTime)
    {
        float horMov = Input.GetAxis("Horizontal");
        float verMov = Input.GetAxis("Vertical");

        IsBoosted = boostTimeLeft > 0;
        float multiplier = IsBoosted ? BoostMultiplier : 1f;
        rb.linearVelocity = new Vector2(horMov * horSpeed * multiplier, verMov * verSpeed * multiplier);

        boostTimeLeft -= deltaTime;
    }

    public bool TryConsumeSpeedPickup(Collider2D collision)
    {
        if (!collision.gameObject.CompareTag("Speed")) return false;

        boostTimeLeft = IsBoosted ? BoostDuration * 2 : BoostDuration;
        Object.Destroy(collision.gameObject);
        return true;
    }
}
