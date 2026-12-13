using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator animator;

    [Header("Движение")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float sprintSpeed = 7f;

    [Header("Прыжок")]
    [SerializeField] private float jumpForce = 16f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;
    [Tooltip("Сколько секунд после схода с края ещё можно прыгнуть")]
    [SerializeField] private float coyoteTime = 0.1f;
    [Tooltip("Сколько секунд запоминается нажатие прыжка до приземления")]
    [SerializeField] private float jumpBufferTime = 0.12f;
    [Tooltip("Во сколько раз гасится скорость вверх, если отпустить прыжок раньше")]
    [Range(0.1f, 1f)]
    [SerializeField] private float jumpCutMultiplier = 0.5f;

    [Header("Лазание по лозе")]
    [SerializeField] private float climbSpeed = 4f;

    [Header("Способности уровня")]
    [SerializeField] private bool canJump = true;
    [SerializeField] private bool canSprint = true;

    [Header("После смерти")]
    [SerializeField] private float restartDelay = 1.2f;

    private bool isFacingRight = true;
    private bool canMove = true;
    private bool isDead = false;
    private bool isGrounded = false;

    private float horizontalInput;
    private float verticalInput;
    private bool sprintHeld;

    private float lastGroundedTime = float.NegativeInfinity;
    private float lastJumpPressedTime = float.NegativeInfinity;
    private bool jumpReleased;

    private MovingPlatform currentPlatform;

    private int vineContacts;
    private bool isClimbing;
    private float defaultGravity;

    private const string IS_RUNNING = "IsRunning";
    private const string DIE = "Die";

    public bool IsClimbing => isClimbing;
    public bool IsGrounded => isGrounded;
    public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        defaultGravity = rb.gravityScale;

        // Плавная картинка: камера двигается в LateUpdate, а физика в FixedUpdate.
        if (rb.interpolation == RigidbodyInterpolation2D.None)
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void Start()
    {
        isFacingRight = transform.localScale.x > 0;

        if (CheckpointSystem.TryGet(out Vector3 spawn))
        {
            transform.position = spawn;
            rb.position = spawn;
        }
    }

    private void Update()
    {
        if (isDead || !canMove)
        {
            horizontalInput = 0f;
            verticalInput = 0f;
            return;
        }

        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");
        sprintHeld = canSprint && Input.GetKey(KeyCode.LeftShift);

        if (canJump && Input.GetKeyDown(KeyCode.Space))
            lastJumpPressedTime = Time.time;

        if (Input.GetKeyUp(KeyCode.Space))
            jumpReleased = true;

        // Хватаемся за лозу, если стоим в ней и жмём вверх/вниз.
        if (!isClimbing && vineContacts > 0 && Mathf.Abs(verticalInput) > 0.1f)
            StartClimbing();
    }

    private void FixedUpdate()
    {
        if (isDead || !canMove)
            return;

        CheckGround();

        if (isClimbing)
        {
            HandleClimb();
        }
        else
        {
            HandleMovement();
            HandleJump();
        }

        UpdateAnimations();
    }

    private void CheckGround()
    {
        if (groundCheck == null)
        {
            isGrounded = false;
            return;
        }

        Collider2D ground = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        );

        isGrounded = ground != null;
        currentPlatform = isGrounded ? ground.GetComponentInParent<MovingPlatform>() : null;

        // Пока летим вверх после прыжка, землёй это не считаем.
        if (isGrounded && rb.linearVelocity.y <= 0.01f)
            lastGroundedTime = Time.time;
    }

    private void HandleMovement()
    {
        float currentSpeed = sprintHeld ? sprintSpeed : moveSpeed;

        // Стоим на движущейся платформе — едем вместе с ней.
        float platformX = currentPlatform != null ? currentPlatform.Velocity.x : 0f;

        rb.linearVelocity = new Vector2(
            horizontalInput * currentSpeed + platformX,
            rb.linearVelocity.y
        );

        FaceInput();
    }

    private void HandleJump()
    {
        bool buffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
        bool coyote = Time.time - lastGroundedTime <= coyoteTime;

        if (canJump && buffered && coyote)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            jumpReleased = false;
            return;
        }

        // Короткое нажатие — низкий прыжок.
        if (jumpReleased)
        {
            jumpReleased = false;
            if (rb.linearVelocity.y > 0f)
            {
                rb.linearVelocity = new Vector2(
                    rb.linearVelocity.x,
                    rb.linearVelocity.y * jumpCutMultiplier
                );
            }
        }
    }

    private void HandleClimb()
    {
        if (vineContacts <= 0)
        {
            StopClimbing();
            return;
        }

        // Прыжок с лозы.
        if (canJump && Time.time - lastJumpPressedTime <= jumpBufferTime)
        {
            StopClimbing();
            lastJumpPressedTime = float.NegativeInfinity;
            rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, jumpForce * 0.8f);
            return;
        }

        rb.linearVelocity = new Vector2(
            horizontalInput * moveSpeed * 0.6f,
            verticalInput * climbSpeed
        );

        // Спустились до земли — отпускаем лозу.
        if (isGrounded && verticalInput < -0.1f)
            StopClimbing();

        FaceInput();
    }

    private void StartClimbing()
    {
        isClimbing = true;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
    }

    private void StopClimbing()
    {
        isClimbing = false;
        rb.gravityScale = defaultGravity;
    }

    /// <summary>Вызывается VineClimb, когда игрок входит в лозу или выходит из неё.</summary>
    public void SetVineContact(bool entered)
    {
        vineContacts = Mathf.Max(0, vineContacts + (entered ? 1 : -1));
        if (vineContacts == 0 && isClimbing)
            StopClimbing();
    }

    private void FaceInput()
    {
        if (horizontalInput > 0 && !isFacingRight)
            Flip();
        else if (horizontalInput < 0 && isFacingRight)
            Flip();
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;

        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    private void UpdateAnimations()
    {
        if (animator == null)
            return;

        bool running = Mathf.Abs(horizontalInput) > 0.1f ||
                       (isClimbing && Mathf.Abs(rb.linearVelocity.y) > 0.1f);

        animator.SetBool(IS_RUNNING, running);
    }

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;
        canMove = false;
        horizontalInput = 0f;
        StopClimbing();

        rb.linearVelocity = Vector2.zero;

        if (animator != null)
        {
            animator.SetBool(IS_RUNNING, false);
            animator.SetTrigger(DIE);
        }

        Invoke(nameof(RestartLevel), restartDelay);
    }

    private void RestartLevel()
    {
        SceneTransition.ReloadCurrent();
    }

    public void DisableMovement()
    {
        if (isDead)
            return;

        canMove = false;
        horizontalInput = 0f;
        verticalInput = 0f;
        lastJumpPressedTime = float.NegativeInfinity;

        rb.linearVelocity = new Vector2(
            0f,
            isClimbing ? 0f : rb.linearVelocity.y
        );

        if (animator != null)
            animator.SetBool(IS_RUNNING, false);
    }

    public void EnableMovement()
    {
        if (isDead)
            return;

        canMove = true;
        // Пробел, которым закрыли диалог, не должен сразу превратиться в прыжок.
        lastJumpPressedTime = float.NegativeInfinity;
        jumpReleased = false;
    }

    public bool IsDead()
    {
        return isDead;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            groundCheck.position,
            groundCheckRadius
        );
    }
}
