using System.Collections;
using UnityEngine;

/// <summary>
/// Ящик-платформа: после того как на него встали, трясётся, рассыпается
/// (кадры breakFrames) и через время появляется снова.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CrumblingPlatform : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] breakFrames;
    [SerializeField] private float delayBeforeBreak = 0.5f;
    [SerializeField] private float frameTime = 0.06f;
    [SerializeField] private float respawnTime = 3f;

    private Collider2D solid;
    private Sprite intactSprite;
    private Vector3 basePosition;
    private bool breaking;

    private void Awake()
    {
        solid = GetComponent<Collider2D>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        intactSprite = spriteRenderer != null ? spriteRenderer.sprite : null;
        basePosition = transform.localPosition;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (breaking)
            return;

        if (collision.collider.GetComponentInParent<PlayerMovement>() == null)
            return;

        // Срабатывает, только если на ящик встали сверху.
        foreach (var contact in collision.contacts)
        {
            if (contact.normal.y < -0.5f)
            {
                StartCoroutine(BreakRoutine());
                return;
            }
        }
    }

    private IEnumerator BreakRoutine()
    {
        breaking = true;

        float t = 0f;
        while (t < delayBeforeBreak)
        {
            t += Time.deltaTime;
            transform.localPosition = basePosition + (Vector3)(Random.insideUnitCircle * 0.04f);
            yield return null;
        }
        transform.localPosition = basePosition;

        solid.enabled = false;

        if (spriteRenderer != null && breakFrames != null)
        {
            foreach (var frame in breakFrames)
            {
                spriteRenderer.sprite = frame;
                yield return new WaitForSeconds(frameTime);
            }
            spriteRenderer.enabled = false;
        }

        yield return new WaitForSeconds(respawnTime);

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = intactSprite;
            spriteRenderer.enabled = true;
        }

        solid.enabled = true;
        breaking = false;
    }
}
