using UnityEngine;

// Shooter modundaki güçlendirme (görünmezlik, sık atış, büyük mermi)
// sürelerinin SP ve MP PlayerComponents tarafından paylaşılan durumu.
// Aynı güçlendirme aktifken tekrar toplanırsa süre iki katına çıkar.
public class ShooterPowerupTimers
{
    public const float PickupDuration = 10f;
    public const float FrequentFireInterval = 0.2f;
    public const float NormalFireInterval = 0.5f;

    public float InvisibilityTime { get; private set; }
    public float BulletFrequencyTime { get; private set; }
    public float BiggerBulletTime { get; private set; }

    public bool IsInvisible => InvisibilityTime > 0;
    public bool IsBulletFrequent => BulletFrequencyTime > 0;
    public bool IsBiggerBullet => BiggerBulletTime > 0;
    public float CurrentFireInterval => IsBulletFrequent ? FrequentFireInterval : NormalFireInterval;

    public void Tick(float deltaTime)
    {
        InvisibilityTime -= deltaTime;
        BulletFrequencyTime -= deltaTime;
        BiggerBulletTime -= deltaTime;
    }

    // Çarpışma bir güçlendirme toplanabiliriyse tüketir ve nesneyi yok eder.
    // invisibilityJustStarted: görünmezlik yeni başladı, çağıran solma
    // animasyonunu sıfırlamalı.
    public bool TryConsume(Collider2D collision, out bool invisibilityJustStarted)
    {
        invisibilityJustStarted = false;
        GameObject go = collision.gameObject;

        if (go.CompareTag("Invisibility"))
        {
            if (IsInvisible)
            {
                InvisibilityTime = PickupDuration * 2;
            }
            else
            {
                InvisibilityTime = PickupDuration;
                invisibilityJustStarted = true;
            }

            Object.Destroy(go);
            return true;
        }

        if (go.CompareTag("BulletFrequency"))
        {
            BulletFrequencyTime = IsBulletFrequent ? PickupDuration * 2 : PickupDuration;
            Object.Destroy(go);
            return true;
        }

        if (go.CompareTag("BiggerBullet"))
        {
            BiggerBulletTime = IsBiggerBullet ? PickupDuration * 2 : PickupDuration;
            Object.Destroy(go);
            return true;
        }

        return false;
    }
}
