using UnityEngine;

public class SPSShootingSystem : MonoBehaviour
{
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float bulletSpeed = 20;
    private float lastFiredTime = 0;
    public float fireFrequency = 0.5f;
    public bool isBiggerBullet = false;

    private void Update()
    {
        ShooterAiming.AimAtMouse(transform);

        if (Input.GetButtonDown("Fire1") && lastFiredTime >= fireFrequency)
        {
            Fire();
            lastFiredTime = 0;
        }

        lastFiredTime += Time.deltaTime;
    }

    private void Fire()
    {
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, transform.rotation, transform.parent.parent);
        ShooterAiming.ConfigureBullet(bullet, isBiggerBullet, transform.up, bulletSpeed);
    }
}
