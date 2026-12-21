using UnityEngine;

public class PlatformMove : MonoBehaviour
{
    public Transform startPoint;
    public Transform finishPoint;
    public float speed = 3f;

    private Vector3 targetPos;

    void Start()
    {
        if (startPoint != null)
        {
            transform.position = startPoint.position;
        }
        if (finishPoint != null)
        {
            targetPos = finishPoint.position;
        }
    }

    void Update()
    {
        if (startPoint == null || finishPoint == null) return;

        transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetPos) < 0.01f)
        {
            if (targetPos == finishPoint.position)
            {
                targetPos = startPoint.position;
            }
            else
            {
                targetPos = finishPoint.position;
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Player"))
        {
            collision.transform.SetParent(transform);
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Player"))
        {
            collision.transform.SetParent(null);
        }
    }

    private void OnDrawGizmos()
    {
        if (startPoint != null && finishPoint != null)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawLine(startPoint.position, finishPoint.position);
        }
    }
}
