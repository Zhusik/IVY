using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Контрольная точка. Когда игрок касается её, после смерти он
/// появится здесь, а не в начале уровня. При переходе на другую сцену точка сбрасывается.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private SpriteRenderer flag;
    [SerializeField] private Color inactiveColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    [SerializeField] private Color activeColor = new Color(0.45f, 1f, 0.45f, 1f);

    private bool activated;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        activated = CheckpointSystem.TryGet(out Vector3 saved) &&
                    (saved - transform.position).sqrMagnitude < 0.01f;
        UpdateVisual();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated)
            return;

        var player = other.GetComponentInParent<PlayerMovement>();
        if (player == null || player.IsDead())
            return;

        activated = true;
        CheckpointSystem.Set(transform.position);

        var health = player.GetComponent<Health>();
        if (health != null)
            health.Heal(health.maxHealth);

        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (flag != null)
            flag.color = activated ? activeColor : inactiveColor;
    }
}

/// <summary>Хранит последнюю контрольную точку текущей сцены.</summary>
public static class CheckpointSystem
{
    private static string sceneName;
    private static Vector3 position;
    private static bool hasCheckpoint;

    public static void Set(Vector3 worldPosition)
    {
        sceneName = SceneManager.GetActiveScene().name;
        position = worldPosition;
        hasCheckpoint = true;
    }

    public static bool TryGet(out Vector3 worldPosition)
    {
        worldPosition = position;
        return hasCheckpoint && sceneName == SceneManager.GetActiveScene().name;
    }

    public static void Clear() => hasCheckpoint = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        hasCheckpoint = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name != sceneName)
            hasCheckpoint = false;
    }
}
