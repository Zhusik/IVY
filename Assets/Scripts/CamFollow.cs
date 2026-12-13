using UnityEngine;

public class CamFollow : MonoBehaviour
{
    [Tooltip("Чем больше, тем быстрее камера догоняет игрока")]
    public float followSpeed = 2f;
    public float yOffset = 2f;
    public Transform target;

    [Header("Границы уровня (необязательно)")]
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 minPosition = new Vector2(-100f, -100f);
    [SerializeField] private Vector2 maxPosition = new Vector2(100f, 100f);

    [Header("Края уровня по X (необязательно)")]
    [Tooltip("Камера не показывает ничего левее/правее нарисованного уровня — с учётом ширины экрана")]
    [SerializeField] private bool clampToLevelEdges = false;
    [Tooltip("x — левый край фона уровня, y — правый край")]
    [SerializeField] private Vector2 levelEdges = new Vector2(-100f, 100f);

    private Vector3 velocity;
    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Start()
    {
        if (target == null)
        {
            var player = FindAnyObjectByType<PlayerMovement>();
            if (player != null)
                target = player.transform;
        }

        // В начале уровня (и после респауна на чекпоинте) камера сразу у игрока.
        if (target != null)
            transform.position = GetDesiredPosition();
    }

    // LateUpdate: игрок уже сдвинулся в этом кадре, поэтому камера не дрожит.
    private void LateUpdate()
    {
        if (target == null)
            return;

        float smoothTime = 1f / Mathf.Max(0.01f, followSpeed);
        transform.position = Vector3.SmoothDamp(
            transform.position,
            GetDesiredPosition(),
            ref velocity,
            smoothTime * 0.5f
        );
    }

    private Vector3 GetDesiredPosition()
    {
        Vector3 pos = new Vector3(target.position.x, target.position.y + yOffset, -10f);

        if (useBounds)
        {
            pos.x = Mathf.Clamp(pos.x, minPosition.x, maxPosition.x);
            pos.y = Mathf.Clamp(pos.y, minPosition.y, maxPosition.y);
        }

        if (clampToLevelEdges && cam != null && cam.orthographic)
        {
            float halfWidth = cam.orthographicSize * cam.aspect;
            float left = levelEdges.x + halfWidth;
            float right = levelEdges.y - halfWidth;
            pos.x = left <= right ? Mathf.Clamp(pos.x, left, right) : (levelEdges.x + levelEdges.y) * 0.5f;
        }

        return pos;
    }
}
