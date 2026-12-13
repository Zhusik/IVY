using UnityEngine;

/// <summary>
/// Простейшая покадровая анимация без Animator: перебирает спрайты по кругу.
/// Удобно для NPC, у которых есть 2–3 кадра «дыхания».
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SimpleSpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 3f;
    [Tooltip("Случайный сдвиг, чтобы одинаковые NPC не двигались синхронно")]
    [SerializeField] private bool randomStart = true;

    private SpriteRenderer spriteRenderer;
    private float timer;
    private int index;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (randomStart && frames != null && frames.Length > 0)
            index = Random.Range(0, frames.Length);
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || framesPerSecond <= 0f)
            return;

        timer += Time.deltaTime;
        float frameTime = 1f / framesPerSecond;
        while (timer >= frameTime)
        {
            timer -= frameTime;
            index = (index + 1) % frames.Length;
            spriteRenderer.sprite = frames[index];
        }
    }
}
