using UnityEngine;

public class weapon : MonoBehaviour
{
    public float offset;
    public GameObject bullet;
    public Transform shotPoint;

    private float timeBtwShots;
    public float startTimeBtwShots;

    [Header("Звук выстрела")]
    public AudioSource playerAudio;
    public AudioClip shootSound;

    void Start()
    {
        if (playerAudio == null)
        {
            playerAudio = GetComponent<AudioSource>();
        }
    }

    void Update()
    {
        Vector3 difference = Camera.main.ScreenToWorldPoint(Input.mousePosition) - transform.position;
        float rotZ = Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, rotZ + offset);

        if (timeBtwShots <= 0)
        {
            if (Input.GetMouseButton(0))
            {
                Instantiate(bullet, shotPoint.position, transform.rotation);
                if (playerAudio != null && shootSound != null)
                {
                    playerAudio.PlayOneShot(shootSound);
                }
                timeBtwShots = startTimeBtwShots;
            }
        }
        else
        {
            timeBtwShots -= Time.deltaTime;
        }
    }
}
