using System.Collections;
using UnityEngine;

/// <summary>
/// Spawns a layered 2D impact burst (starburst flash, shockwave ring, slash arc,
/// sparks and rock chips) at the sword contact point on every hit.
/// Placed outside the tower's SortingGroup so effects render above both tower and warrior.
/// </summary>
public class HitEffect : MonoBehaviour
{
    [Header("Sprites")]
    public Sprite starSprite;
    public Sprite ringSprite;
    public Sprite slashSprite;

    [Header("Particles")]
    public ParticleSystem sparks;
    public ParticleSystem chips;

    [Header("Hit-Stop")]
    public Animator warriorAnimator;

    [Header("Sorting")]
    public int baseSortingOrder = 50;

    Coroutine hitStopRoutine;

    public void Play(Vector3 worldPos, int strength, float slashAngleDeg)
    {
        float scale = 0.72f + 0.16f * Mathf.Max(1, strength);

        if (ringSprite)
            StartCoroutine(AnimateLayer("HitRing", ringSprite, worldPos, 0f,
                baseSortingOrder + 1,
                new Color(1f, 0.85f, 0.45f, 0.85f),
                0.45f * scale, 1.75f * scale, 0.24f, Vector3.zero));

        if (starSprite)
        {
            StartCoroutine(AnimateLayer("HitStarOuter", starSprite, worldPos, slashAngleDeg + 15f,
                baseSortingOrder + 2,
                new Color(1f, 0.76f, 0.25f, 0.92f),
                0.65f * scale, 1.55f * scale, 0.20f, Vector3.zero));

            StartCoroutine(AnimateLayer("HitStarCore", starSprite, worldPos, slashAngleDeg + 60f,
                baseSortingOrder + 4,
                Color.white,
                0.45f * scale, 1.05f * scale, 0.14f, Vector3.zero));
        }

        if (slashSprite)
        {
            float rad = slashAngleDeg * Mathf.Deg2Rad;
            Vector3 drift = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * (0.30f * scale);
            StartCoroutine(AnimateLayer("HitSlash", slashSprite, worldPos, slashAngleDeg,
                baseSortingOrder + 3,
                new Color(1f, 0.92f, 0.65f, 0.85f),
                0.70f * scale, 1.45f * scale, 0.18f, drift));
        }

        if (sparks)
        {
            sparks.transform.position = worldPos;
            sparks.Emit(14 + 6 * strength);
        }

        if (chips)
        {
            chips.transform.position = worldPos;
            chips.Emit(6 + 3 * strength);
        }

        if (warriorAnimator)
        {
            float stopDuration = strength >= 3 ? 0.045f : 0.028f;
            if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
            hitStopRoutine = StartCoroutine(HitStop(stopDuration));
        }
    }

    IEnumerator AnimateLayer(
        string layerName,
        Sprite sprite,
        Vector3 startPos,
        float angleDeg,
        int sortingOrder,
        Color startColor,
        float startScale,
        float endScale,
        float duration,
        Vector3 drift)
    {
        var go = new GameObject(layerName);
        go.transform.SetParent(transform, true);
        go.transform.position = startPos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        sr.color = startColor;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / duration);
            float easeOut = 1f - Mathf.Pow(1f - p, 3f);
            float s = Mathf.Lerp(startScale, endScale, easeOut);
            go.transform.localScale = new Vector3(s, s, 1f);
            go.transform.position = startPos + drift * easeOut;

            float alpha = startColor.a * (p < 0.35f ? 1f : 1f - (p - 0.35f) / 0.65f);
            sr.color = new Color(startColor.r, startColor.g, startColor.b, Mathf.Max(0f, alpha));
            yield return null;
        }

        Destroy(go);
    }

    IEnumerator HitStop(float duration)
    {
        warriorAnimator.speed = 0.05f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
            yield return null;
        if (warriorAnimator) warriorAnimator.speed = 1f;
        hitStopRoutine = null;
    }

    void OnDestroy()
    {
        if (warriorAnimator) warriorAnimator.speed = 1f;
    }
}
