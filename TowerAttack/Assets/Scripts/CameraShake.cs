using System.Collections;
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    Vector3 home;
    Coroutine running;

    void Awake() => home = transform.localPosition;

    public void Shake(float duration, float magnitude)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(DoShake(duration, magnitude));
    }

    IEnumerator DoShake(float duration, float magnitude)
    {
        float seed = Random.value * 100f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float falloff = 1f - t / duration;
            float x = (Mathf.PerlinNoise(seed, t * 30f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(seed + 7f, t * 30f) - 0.5f) * 2f;
            transform.localPosition = home + new Vector3(x, y, 0) * (magnitude * falloff);
            yield return null;
        }
        transform.localPosition = home;
        running = null;
    }
}
