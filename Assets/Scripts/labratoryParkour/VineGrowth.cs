using UnityEngine;

/// <summary>
/// Лоза, которая вырастает вверх по команде (например, после взлома терминала).
/// Спрайт лозы должен быть в режиме Tiled, коллайдер — триггер, по которому лезет VineClimb.
/// </summary>
public class VineGrowth : MonoBehaviour
{
    [SerializeField] private SpriteRenderer vineRenderer;
    [SerializeField] private BoxCollider2D climbZone;
    [SerializeField] private float maxHeight = 6f;
    [SerializeField] private float width = 1f;
    [SerializeField] private float growSpeed = 3f;
    [SerializeField] private bool startGrown = false;

    private float currentHeight;
    private float targetHeight;

    public bool IsFullyGrown => Mathf.Approximately(currentHeight, maxHeight);

    private void Awake()
    {
        currentHeight = startGrown ? maxHeight : 0f;
        targetHeight = currentHeight;
        Apply();
    }

    /// <summary>Начать рост (удобно вызывать из UnityEvent терминала).</summary>
    public void Grow()
    {
        targetHeight = maxHeight;
    }

    private void Update()
    {
        if (Mathf.Approximately(currentHeight, targetHeight))
            return;

        currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, growSpeed * Time.deltaTime);
        Apply();
    }

    private void Apply()
    {
        // Растём от основания (позиция объекта) вверх.
        if (vineRenderer != null)
        {
            vineRenderer.enabled = currentHeight > 0.01f;
            vineRenderer.size = new Vector2(width, Mathf.Max(0.01f, currentHeight));
            vineRenderer.transform.localPosition = new Vector3(0f, currentHeight * 0.5f, 0f);
        }

        if (climbZone != null)
        {
            climbZone.enabled = currentHeight > 0.5f;
            climbZone.size = new Vector2(width + 0.6f, Mathf.Max(0.01f, currentHeight));
            climbZone.offset = new Vector2(0f, currentHeight * 0.5f);
        }
    }
}
