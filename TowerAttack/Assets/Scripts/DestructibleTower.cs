using System.Collections;
using UnityEngine;

/// <summary>
/// A tower made of pre-fractured sprite pieces. Each hit shakes it, flashes it and sprays
/// debris; the final hit hands every piece over to 2D physics so it crumbles.
/// </summary>
public class DestructibleTower : MonoBehaviour
{
    public Transform visual;              // parent of all pieces, wobbled on hits
    public Rigidbody2D[] pieces;
    public Transform hitPoint;            // where the sword connects
    public SpriteRenderer shadow;
    public int hitsToDestroy = 3;

    [Header("Effects")]
    public ParticleSystem sparks;
    public ParticleSystem chips;
    public ParticleSystem dust;
    public CameraShake cameraShake;

    public bool IsDestroyed { get; private set; }

    int hits;
    SpriteRenderer[] renderers;
    Coroutine wobble;

    void Awake()
    {
        renderers = new SpriteRenderer[pieces.Length];
        for (int i = 0; i < pieces.Length; i++)
        {
            renderers[i] = pieces[i].GetComponent<SpriteRenderer>();
            pieces[i].simulated = false;
        }
    }

    public void TakeHit(int strength)
    {
        if (IsDestroyed) return;
        hits++;

        if (sparks) sparks.Emit(18 + 8 * strength);
        if (chips) chips.Emit(6 + 4 * strength);
        if (cameraShake) cameraShake.Shake(0.25f, 0.08f * strength);
        StartCoroutine(Flash());

        if (hits >= hitsToDestroy)
        {
            Collapse();
            return;
        }

        if (wobble != null) StopCoroutine(wobble);
        wobble = StartCoroutine(Wobble(2.5f * strength));
        if (hits == hitsToDestroy - 1) KnockLoose(2);
    }

    public void Collapse()
    {
        if (IsDestroyed) return;
        IsDestroyed = true;
        if (wobble != null) StopCoroutine(wobble);
        visual.localRotation = Quaternion.identity;

        Vector2 origin = hitPoint ? (Vector2)hitPoint.position : (Vector2)transform.position;
        float baseY = transform.position.y;
        foreach (var rb in pieces)
        {
            if (rb.simulated) continue;
            float height = rb.position.y - baseY;
            Vector2 away = (rb.position - origin).normalized;
            Release(rb, new Vector2(away.x * Random.Range(1.5f, 3.5f) + height * 0.45f,
                                    Random.Range(1f, 4f) + away.y));
        }

        if (dust) dust.Emit(45);
        if (chips) chips.Emit(30);
        if (cameraShake) cameraShake.Shake(0.9f, 0.35f);
        if (shadow) StartCoroutine(FadeShadow());
    }

    // Drop the highest pieces early so the second hit visibly damages the tower.
    void KnockLoose(int count)
    {
        System.Array.Sort(pieces, (a, b) => b.position.y.CompareTo(a.position.y));
        for (int i = 0; i < count && i < pieces.Length; i++)
            Release(pieces[i], new Vector2(Random.Range(1.5f, 3f), Random.Range(1f, 2.5f)));
    }

    static void Release(Rigidbody2D rb, Vector2 velocity)
    {
        rb.transform.SetParent(rb.transform.parent.parent, true); // leave the wobbling visual
        rb.simulated = true;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.Range(-260f, 260f);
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
