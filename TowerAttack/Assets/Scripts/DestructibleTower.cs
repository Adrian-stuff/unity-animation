using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// A tower made of pre-fractured sprite pieces. Hits shake and flash it;
/// when destroyed it fades out underneath the explosion video overlay.
/// </summary>
public class DestructibleTower : MonoBehaviour
{
    public Transform visual;              // parent of all pieces, wobbled on hits
    public Rigidbody2D[] pieces;
    public Transform hitPoint;            // where the sword connects
    public SpriteRenderer shadow;
    public int hitsToDestroy = 3;
    public bool fractureOnDestroy = false;

    [Header("Explosion Video")]
    public VideoPlayer explosionVideo;
    public Renderer explosionRenderer;
    public Material explosionKeyedMat;
    public Material explosionRawMat;
    public bool keepGreenScreen = false;
    public float fadeDelay = 0.25f;
    public float fadeDuration = 0.65f;

    [Header("Effects")]
    public HitEffect hitEffect;
    public ParticleSystem sparks;
    public ParticleSystem chips;
    public ParticleSystem dust;
    public CameraShake cameraShake;

    public bool IsDestroyed { get; private set; }

    int hits;
    SpriteRenderer[] renderers;
    Coroutine wobble;
    Coroutine flash;

    void Awake()
    {
        renderers = new SpriteRenderer[pieces.Length];
        for (int i = 0; i < pieces.Length; i++)
        {
            renderers[i] = pieces[i].GetComponent<SpriteRenderer>();
            pieces[i].simulated = false;
        }

        if (explosionRenderer) explosionRenderer.enabled = false;
        if (explosionVideo) explosionVideo.Prepare();
    }

    public void TakeHit(int strength)
    {
        Vector3 fallbackPos = hitPoint ? hitPoint.position : transform.position;
        TakeHit(strength, fallbackPos);
    }

    public void TakeHit(int strength, Vector3 impactPos)
    {
        if (IsDestroyed) return;
        hits++;

        if (hitEffect)
        {
            float slashAngle = hits == 1 ? -28f : (hits == 2 ? 32f : -45f);
            hitEffect.Play(impactPos, strength, slashAngle);
        }
        else
        {
            if (sparks) sparks.Emit(14 + 6 * strength);
            if (chips) chips.Emit(5 + 3 * strength);
        }

        if (cameraShake) cameraShake.Shake(0.20f, 0.045f * strength);
        if (flash != null) StopCoroutine(flash);
        flash = StartCoroutine(Flash());

        if (hits >= hitsToDestroy)
        {
            Collapse();
            return;
        }

        if (wobble != null) StopCoroutine(wobble);
        wobble = StartCoroutine(Wobble(1.8f * strength));
        if (fractureOnDestroy && hits == hitsToDestroy - 1) KnockLoose(2);
    }

    public void Collapse()
    {
        if (IsDestroyed) return;
        IsDestroyed = true;
        if (wobble != null) StopCoroutine(wobble);
        if (flash != null) StopCoroutine(flash);
        visual.localRotation = Quaternion.identity;

        if (fractureOnDestroy)
        {
            Vector2 origin = hitPoint ? (Vector2)hitPoint.position : (Vector2)transform.position;
            float baseY = transform.position.y;
            foreach (var rb in pieces)
            {
                if (rb.simulated) continue;
                float height = rb.position.y - baseY;
                Vector2 away = (rb.position - origin).normalized;
                Release(rb, new Vector2(away.x * UnityEngine.Random.Range(1.5f, 3.5f) + height * 0.45f,
                                        UnityEngine.Random.Range(1f, 4f) + away.y));
            }

            if (dust) dust.Emit(45);
            if (chips) chips.Emit(30);
        }
        else
        {
            StartCoroutine(FadeTower());
            PlayExplosionVideo();
        }

        if (cameraShake) cameraShake.Shake(0.75f, 0.25f);
        if (shadow) StartCoroutine(FadeShadow());
    }

    void PlayExplosionVideo()
    {
        if (Environment.GetEnvironmentVariable("TOWER_HIDE_EXPLOSION") == "1")
            return;

        if (explosionRenderer)
        {
            var mat = keepGreenScreen ? explosionRawMat : explosionKeyedMat;
            if (mat) explosionRenderer.sharedMaterial = mat;
            explosionRenderer.enabled = true;
        }

        if (explosionVideo)
        {
            explosionVideo.time = 0;
            explosionVideo.Play();
        }
    }

    // Drop the highest pieces early so the second hit visibly damages the tower.
    void KnockLoose(int count)
    {
        Array.Sort(pieces, (a, b) => b.position.y.CompareTo(a.position.y));
        for (int i = 0; i < count && i < pieces.Length; i++)
            Release(pieces[i], new Vector2(UnityEngine.Random.Range(1.5f, 3f), UnityEngine.Random.Range(1f, 2.5f)));
    }

    static void Release(Rigidbody2D rb, Vector2 velocity)
    {
        rb.transform.SetParent(rb.transform.parent.parent, true); // leave the wobbling visual
        rb.simulated = true;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.linearVelocity = velocity;
        rb.angularVelocity = UnityEngine.Random.Range(-260f, 260f);
    }

    IEnumerator FadeTower()
    {
        if (fadeDelay > 0f) yield return new WaitForSeconds(fadeDelay);
        for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
        {
            float a = 1f - Mathf.Clamp01(t / fadeDuration);
            foreach (var r in renderers)
            {
                var c = r.color;
                r.color = new Color(1f, 1f, 1f, a);
            }
            yield return null;
        }
        foreach (var r in renderers) r.enabled = false;
    }

    IEnumerator Wobble(float degrees)
    {
        const float duration = 0.55f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float damp = 1f - t / duration;
            visual.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(t * 38f) * degrees * damp);
            yield return null;
        }
        visual.localRotation = Quaternion.identity;
        wobble = null;
    }

    IEnumerator Flash()
    {
        var hitTint = new Color(1f, 0.62f, 0.55f);
        for (float t = 0; t < 0.18f; t += Time.deltaTime)
        {
            var c = Color.Lerp(hitTint, Color.white, t / 0.18f);
            foreach (var r in renderers) r.color = c;
            yield return null;
        }
        foreach (var r in renderers) r.color = Color.white;
    }

    IEnumerator FadeShadow()
    {
        var start = shadow.color;
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            shadow.color = new Color(start.r, start.g, start.b, start.a * (1f - t));
            yield return null;
        }
        shadow.enabled = false;
    }
}
