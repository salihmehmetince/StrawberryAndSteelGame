
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float jumpForce = 13f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("References")]
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerSwordAttack swordAttack;

    [Header("Damage Reaction")]
    [SerializeField, Min(0f)] private float hitKnockbackSpeed = 4.5f;
    [SerializeField, Min(0f)] private float hitKnockbackDuration = 0.16f;

    private const float MovementSpeedConversion = 5f / 30f;
    private const float DashSpeedMultiplier = 3f;

    private float moveSpeed = 5f;
    private float dashSpeed = 15f;

    private Rigidbody2D rb;
    private PlayerDashAfterimage dashAfterimage;
    private PlayerCharacterSession characterSession;

    private bool isGrounded;
    private bool wasFacingRight = true;

    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private float dashDirection;
    private float hitKnockbackTimer;

    public bool IsDashing => isDashing;
    public bool IsFacingRight => wasFacingRight;
    public float DashCooldownRemaining => dashCooldownTimer;
    public float DashCooldownDuration => PlayerActionDuration.DashCooldown;

    public void ApplyDamageKnockback(Vector2 damageSourcePosition)
    {
        if (rb == null)
            return;

        if (isDashing)
        {
            isDashing = false;
            dashTimer = 0f;
            dashCooldownTimer = PlayerActionDuration.DashCooldown;

            if (dashAfterimage != null)
                dashAfterimage.StopAfterimages();
        }

        float horizontalDirection = transform.position.x - damageSourcePosition.x;
        if (Mathf.Abs(horizontalDirection) <= 0.01f)
            horizontalDirection = wasFacingRight ? -1f : 1f;

        hitKnockbackTimer = Mathf.Max(
            hitKnockbackTimer,
            hitKnockbackDuration
        );
        rb.linearVelocity = new Vector2(
            Mathf.Sign(horizontalDirection) * hitKnockbackSpeed,
            rb.linearVelocity.y
        );
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (inputHandler == null)
            inputHandler = GetComponent<PlayerInputHandler>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (swordAttack == null)
            swordAttack = GetComponentInChildren<PlayerSwordAttack>();

        dashAfterimage = GetComponent<PlayerDashAfterimage>();
    }

    private void Start()
    {
        BindCharacterSession();
        UpdateMovementSpeed();
    }

    private void OnEnable()
    {
        BindCharacterSession();
        UpdateMovementSpeed();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= UpdateMovementSpeed;

        characterSession = null;

        if (dashAfterimage != null)
            dashAfterimage.StopAfterimages();
    }

    private void BindCharacterSession()
    {
        GameBootstrapper bootstrapper = GameBootstrapper.Instance;
        PlayerCharacterSession activeSession = bootstrapper != null
            ? bootstrapper.PlayerCharacterSession
            : null;

        if (characterSession == activeSession)
            return;

        if (characterSession != null)
            characterSession.OnStatsChanged -= UpdateMovementSpeed;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += UpdateMovementSpeed;
    }

    private void UpdateMovementSpeed()
    {
        if (GameBootstrapper.Instance == null)
        {
            Debug.LogError(
                "PlayerMovement: GameBootstrapper not found."
            );
            return;
        }

        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
            return;

        moveSpeed =
            stats.MovementSpeed * MovementSpeedConversion;

        dashSpeed =
            moveSpeed * DashSpeedMultiplier;
    }

    private void Update()
    {
        CheckGround();
        HandleJump();
        HandleDash();
        UpdateAnimations();
    }

    private void FixedUpdate()
    {
        if (rb == null || inputHandler == null)
            return;

        if (hitKnockbackTimer > 0f)
        {
            hitKnockbackTimer = Mathf.Max(
                0f,
                hitKnockbackTimer - Time.fixedDeltaTime
            );
            return;
        }

        if (swordAttack != null && swordAttack.IsAttacking)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );

            return;
        }

        if (isDashing)
        {
            rb.linearVelocity = new Vector2(
                dashDirection * dashSpeed,
                rb.linearVelocity.y
            );

            return;
        }

        float horizontalInput = inputHandler.MoveInput.x;

        rb.linearVelocity = new Vector2(
            horizontalInput * moveSpeed,
            rb.linearVelocity.y
        );

        if (horizontalInput > 0.01f && !wasFacingRight)
            Flip();

        else if (horizontalInput < -0.01f && wasFacingRight)
            Flip();
    }

    private void CheckGround()
    {
        if (groundCheck == null)
        {
            isGrounded = false;
            return;
        }

        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        );
    }

    private void HandleJump()
    {
        if (inputHandler == null || rb == null)
            return;

        if (hitKnockbackTimer > 0f)
        {
            inputHandler.ConsumeJump();
            return;
        }

        if (swordAttack != null && swordAttack.IsAttacking)
        {
            inputHandler.ConsumeJump();
            return;
        }

        if (isDashing)
            return;

        if (inputHandler.ConsumeJump() && isGrounded)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                0f
            );

            rb.AddForce(
                Vector2.up * jumpForce,
                ForceMode2D.Impulse
            );

            isGrounded = false;
        }
    }

    private void HandleDash()
    {
        if (inputHandler == null || rb == null)
            return;

        if (hitKnockbackTimer > 0f)
        {
            inputHandler.ConsumeDash();
            return;
        }

        if (swordAttack != null && swordAttack.IsAttacking)
        {
            inputHandler.ConsumeDash();
            return;
        }

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;

            if (dashTimer <= 0f)
            {
                isDashing = false;
                dashCooldownTimer =
                    PlayerActionDuration.DashCooldown;

                if (dashAfterimage != null)
                    dashAfterimage.StopAfterimages();
            }

            return;
        }

        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -= Time.deltaTime;

            inputHandler.ConsumeDash();

            return;
        }

        if (inputHandler.ConsumeDash())
        {
            float horizontalInput = inputHandler.MoveInput.x;

            if (horizontalInput > 0.01f)
                dashDirection = 1f;
            else if (horizontalInput < -0.01f)
                dashDirection = -1f;
            else
                dashDirection = wasFacingRight ? 1f : -1f;

            if (dashDirection > 0f && !wasFacingRight)
                Flip();
            else if (dashDirection < 0f && wasFacingRight)
                Flip();

            isDashing = true;
            dashTimer = PlayerActionDuration.DashDuration;

            if (dashAfterimage != null)
                dashAfterimage.StartAfterimages();

            rb.linearVelocity = new Vector2(
                dashDirection * dashSpeed,
                rb.linearVelocity.y
            );
        }
    }

    private void UpdateAnimations()
    {
        if (animator == null || rb == null || inputHandler == null)
            return;

        if (swordAttack != null && swordAttack.IsAttacking)
        {
            animator.SetBool("IsDash", false);
            animator.SetBool("IsIdle", false);
            animator.SetBool("IsRun", false);
            return;
        }

        animator.SetBool("IsDash", isDashing);

        if (isDashing)
        {
            animator.SetBool("IsIdle", false);
            animator.SetBool("IsRun", false);
            return;
        }

        bool isMoving = Mathf.Abs(inputHandler.MoveInput.x) > 0.05f;

        animator.SetBool("IsIdle", !isMoving);
        animator.SetBool("IsRun", isMoving);
    }

    private void Flip()
    {
        wasFacingRight = !wasFacingRight;

        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            groundCheck.position,
            groundCheckRadius
        );
    }

}
