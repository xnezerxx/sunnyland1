using UnityEngine;

public class TurretBullet : MonoBehaviour
{
    public float damage = 1f;
    public float lifetime = 4f;
    public DeathCause deathCause = DeathCause.Turret;
    public bool ignoreGround = false;
    public bool stopAtWallsOnly = false;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            health playerHealth = collision.GetComponent<health>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage, deathCause);
            }
            Destroy(gameObject);
        }
        else if (!collision.isTrigger)
        {
            if (ignoreGround && IsArenaFloor(collision))
            {
                return;
            }
            if (stopAtWallsOnly && !collision.gameObject.name.Contains("Wall") && !collision.gameObject.name.Contains("ArenaWall"))
            {
                return;
            }
            Destroy(gameObject);
        }
    }

    private bool IsArenaFloor(Collider2D collision)
    {
        string objName = collision.gameObject.name;
        if (objName.Contains("Wall") || objName.Contains("ArenaWall")) return false;
        if (objName == "Ground" || (collision.transform.parent != null && collision.transform.parent.name == "Grid"))
        {
            return transform.position.y < 19.2f;
        }
        int groundLayer = LayerMask.NameToLayer("ground");
        if (groundLayer != -1 && collision.gameObject.layer == groundLayer && transform.position.y < 19.2f)
        {
            return true;
        }
        return false;
    }
}
