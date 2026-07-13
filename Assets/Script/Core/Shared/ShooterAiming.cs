using UnityEngine;

// SP (SPSShootingSystem) ve MP (MPSShootingSystem) atış sistemlerinin
// ortak parçaları: fareye dönme ve merminin boyut/hız ayarı.
public static class ShooterAiming
{
    public static void AimAtMouse(Transform transform)
    {
        Vector3 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 direction = (mousePosition - transform.position).normalized;
        transform.up = direction;
    }

    public static void ConfigureBullet(GameObject bullet, bool biggerBullet, Vector3 up, float bulletSpeed)
    {
        bullet.transform.localScale = biggerBullet
            ? new Vector3(0.3f, 0.3f, 0.3f)
            : new Vector3(0.15f, 0.15f, 0.15f);
        bullet.GetComponent<Rigidbody2D>().linearVelocity = up * bulletSpeed;
    }
}
