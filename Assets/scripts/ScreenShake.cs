using UnityEngine;

public class ScreenShake : MonoBehaviour
{
    private static float shakeTimer = 0f;
    private static float shakeIntensity = 0f;
    private Vector3 originalLocalPos;
    private bool hasBase;

    public static void Shake(float intensity, float duration)
    {
        if (intensity > shakeIntensity || duration > shakeTimer)
        {
            shakeIntensity = intensity;
            shakeTimer = duration;
        }
    }

    void LateUpdate()
    {
        if (shakeTimer > 0f)
        {
            if (!hasBase)
            {
                originalLocalPos = transform.localPosition;
                hasBase = true;
            }
            transform.position += new Vector3(
                Random.Range(-shakeIntensity, shakeIntensity),
                Random.Range(-shakeIntensity, shakeIntensity),
                0f
            );
            shakeTimer -= Time.unscaledDeltaTime;
            if (shakeTimer <= 0f)
            {
                shakeIntensity = 0f;
                hasBase = false;
            }
        }
    }
}
