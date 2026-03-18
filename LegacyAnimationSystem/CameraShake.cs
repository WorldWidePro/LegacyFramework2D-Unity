using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour
{
    public void Shake(float intensity)
    {
        if (intensity <= 0f)
        {
            Debug.LogWarning("Camera shake intensity must be positive!");
            return;
        }
        StartCoroutine(ShakeRoutine(intensity));
    }

    private IEnumerator ShakeRoutine(float intensity)
    {
        Vector3 originalPos = transform.position;
        float elapsed = 0f;
        float duration = 0.3f;

        while (elapsed < duration)
        {
            transform.position = originalPos + (Vector3)Random.insideUnitCircle * intensity;
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = originalPos;
    }
}