using UnityEngine;
using System.Collections;

public class ArenaGateRise : MonoBehaviour
{
    public float riseHeight = 6f;
    public float riseDuration = 0.45f;

    private Vector3 closedPos;
    private bool initialized = false;

    void Awake()
    {
        if (!initialized)
        {
            closedPos = transform.position;
            initialized = true;
        }
    }

    void OnEnable()
    {
        if (!initialized)
        {
            closedPos = transform.position;
            initialized = true;
        }
        StopAllCoroutines();
        StartCoroutine(RiseRoutine());
    }

    private IEnumerator RiseRoutine()
    {
        Vector3 startPos = closedPos + Vector3.down * riseHeight;
        transform.position = startPos;
        float t = 0f;
        while (t < riseDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / riseDuration);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            transform.position = Vector3.Lerp(startPos, closedPos, ease);
            yield return null;
        }
        transform.position = closedPos;
    }
}
