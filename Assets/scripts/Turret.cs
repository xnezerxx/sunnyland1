using UnityEngine;

public class Turret : MonoBehaviour
{
    public Transform firePoint;
    public Rigidbody2D bulletRb;
    public float fireRate = 1.5f;
    public float bulletSpeed = 5f;
    public Vector2 shootDirection = Vector2.left;

    private float timer;

    void Update()
    {
        if (firePoint == null || bulletRb == null) return;

        timer += Time.deltaTime;
        if (timer >= fireRate)
        {
            timer = 0f;
            Shoot();
        }
    }

    private void Shoot()
    {
        Rigidbody2D spawned = Instantiate(bulletRb, firePoint.position, firePoint.rotation);
        spawned.linearVelocity = shootDirection.normalized * bulletSpeed;
    }
}
