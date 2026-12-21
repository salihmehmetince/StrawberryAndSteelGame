using System.Collections;
using UnityEngine;

public class PlayerBowAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Animation")]
    [SerializeField] private string attackStateName = "Transformation1IAttackWithBow2";
    [SerializeField] private string attackParameterName = "IsRangedWeaponAttack";
    [SerializeField] private int animatorLayer = 0;
    [SerializeField] private string speedMultiplierParameter = "";
    [SerializeField, Range(0.5f, 1f)] private float finishNormalizedTime = 0.95f;
    [SerializeField] private float stateEnterTimeout = 0.5f;

    [Header("Animation Timing (saniye, 1x hýzda)")]
    [SerializeField] private float animationLength = 6f;
    [SerializeField] private float fireTime = 3f;

    [Header("Arrow")]
    [SerializeField] private ArrowProjectile arrowPrefab;
    [SerializeField] private Transform arrowSpawnPoint;
    [SerializeField] private Vector2 arrowSpawnOffset = new Vector2(0.8f, 0.5f);

    [Header("Fire Timing")]
    [Tooltip("Animation Event kaçýrýlýrsa oku normalized time'a göre ateþler.")]
    [SerializeField] private bool useTimedFireFallback = true;

    [Header("Cooldown")]
    [SerializeField] private float baseCooldown = 0f;

    private const float MinimumCooldown = 0.2f;

    private bool isAttacking;
    private bool attackInputQueued;
    private bool attackFacingRight;
    private bool isCriticalHit;
    private bool arrowFired;

    private float attackCooldownTimer;
    private float lastCooldownDuration;
    private float previousAnimatorSpeed = 1f;

    private int currentAttackDamage;

    private Coroutine attackCoroutine;

    public bool IsAttacking => isAttacking;
    public float CooldownRemaining => attackCooldownTimer;
    public float CooldownDuration => lastCooldownDuration;

    private float FireNormalizedTime =>
        animationLength > 0f ? Mathf.Clamp01(fireTime / animationLength) : 0.5f;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (inputHandler == null)
            inputHandler = GetComponentInParent<PlayerInputHandler>();

        if (playerMovement == null)
            playerMovement = GetComponentInParent<PlayerMovement>();

        if (animator == null)
        {
            Debug.LogError("PlayerBowAttack: Animator not found.", this);
            enabled = false;
            return;
        }

        if (inputHandler == null)
        {
            Debug.LogError("PlayerBowAttack: PlayerInputHandler not found.", this);
            enabled = false;
            return;
        }

        if (arrowPrefab == null)
            Debug.LogWarning("PlayerBowAttack: arrowPrefab atanmamýþ, ok fýrlatýlamaz.", this);
    }

    private void Update()
    {
        if (attackCooldownTimer > 0f)
            attackCooldownTimer = Mathf.Max(0f, attackCooldownTimer - Time.deltaTime);

        if (inputHandler.ConsumeRangedAttack())
            attackInputQueued = true;

        if (!attackInputQueued)
            return;

        if (playerMovement != null && playerMovement.IsDashing)
        {
            attackInputQueued = false;
            return;
        }

        if (isAttacking || attackCooldownTimer > 0f)
            return;

        attackInputQueued = false;
        TryStartAttack();
    }

    private void TryStartAttack()
    {
        if (GameBootstrapper.Instance == null)
        {
            Debug.LogError("PlayerBowAttack: GameBootstrapper not found.", this);
            return;
        }

        int playerId = GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService.GetLevelStats(playerId);

        if (stats == null)
            return;

        float attackSpeed = Mathf.Max(0.01f, stats.AttackSpeed);

        attackCooldownTimer = Mathf.Max(MinimumCooldown, baseCooldown / attackSpeed);
        lastCooldownDuration = attackCooldownTimer;

        currentAttackDamage = Mathf.Max(0, Mathf.RoundToInt(stats.RangedAttack));

        isCriticalHit = Random.Range(0f, 100f) < stats.CriticalChance;

        if (isCriticalHit)
            currentAttackDamage = Mathf.RoundToInt(currentAttackDamage * stats.CriticalDamage);

        attackFacingRight = playerMovement == null || playerMovement.IsFacingRight;

        arrowFired = false;
        isAttacking = true;

        ApplyAttackSpeed(attackSpeed);
        animator.SetBool(attackParameterName, true);

        attackCoroutine = StartCoroutine(AttackRoutine());
    }

    private void ApplyAttackSpeed(float attackSpeed)
    {
        if (!string.IsNullOrEmpty(speedMultiplierParameter))
        {
            animator.SetFloat(speedMultiplierParameter, attackSpeed);
        }
        else
        {
            previousAnimatorSpeed = animator.speed;
            animator.speed = attackSpeed;
        }
    }

    private void ResetAttackSpeed()
    {
        if (!string.IsNullOrEmpty(speedMultiplierParameter))
            animator.SetFloat(speedMultiplierParameter, 1f);
        else
            animator.speed = previousAnimatorSpeed;
    }

    private IEnumerator AttackRoutine()
    {
        float waited = 0f;
        AnimatorStateInfo info;

        while (!TryGetAttackState(out info))
        {
            waited += Time.deltaTime;

            if (waited >= stateEnterTimeout)
            {
                Debug.LogWarning(
                    $"PlayerBowAttack: '{attackStateName}' state'ine girilemedi. " +
                    "State adýný ve Animator geçiþlerini kontrol et.", this);

                FinishAttack();
                yield break;
            }

            yield return null;
        }

        bool boolReleased = false;

        while (TryGetAttackState(out info))
        {
            if (useTimedFireFallback && !arrowFired && info.normalizedTime >= FireNormalizedTime)
                FireArrow();

            if (!boolReleased && info.normalizedTime >= finishNormalizedTime)
            {
                animator.SetBool(attackParameterName, false);
                boolReleased = true;
            }

            if (info.normalizedTime >= 1f)
                break;

            yield return null;
        }

        FinishAttack();
    }

    private bool TryGetAttackState(out AnimatorStateInfo info)
    {
        info = animator.GetCurrentAnimatorStateInfo(animatorLayer);

        if (info.IsName(attackStateName))
            return true;

        if (animator.IsInTransition(animatorLayer))
        {
            info = animator.GetNextAnimatorStateInfo(animatorLayer);
            return info.IsName(attackStateName);
        }

        return false;
    }

    /// <summary>
    /// Animasyonun 3. saniyesine eklenecek Animation Event bu metodu çaðýrýr.
    /// </summary>
    public void FireArrow()
    {
        if (!isAttacking || arrowFired)
            return;

        arrowFired = true;

        if (arrowPrefab == null)
            return;

        ArrowProjectile arrow = Instantiate(arrowPrefab, GetSpawnPosition(), Quaternion.identity);

        arrow.Initialize(
            currentAttackDamage,
            isCriticalHit,
            attackFacingRight,
            AttackOrigin
        );
    }

    private Transform AttackOrigin =>
        playerMovement != null ? playerMovement.transform : transform;

    private Vector2 GetSpawnPosition()
    {
        if (arrowSpawnPoint != null)
            return arrowSpawnPoint.position;

        float direction = attackFacingRight ? 1f : -1f;
        Vector2 mirroredOffset = new Vector2(arrowSpawnOffset.x * direction, arrowSpawnOffset.y);

        return (Vector2)AttackOrigin.position + mirroredOffset;
    }

    private void FinishAttack()
    {
        if (animator != null)
        {
            animator.SetBool(attackParameterName, false);
            ResetAttackSpeed();
        }

        isAttacking = false;
        attackCoroutine = null;
    }

    private void OnDrawGizmosSelected()
    {
        bool facingRight = Application.isPlaying
            ? (isAttacking ? attackFacingRight : playerMovement == null || playerMovement.IsFacingRight)
            : true;

        Vector2 spawn;

        if (arrowSpawnPoint != null)
        {
            spawn = arrowSpawnPoint.position;
        }
        else
        {
            float direction = facingRight ? 1f : -1f;
            spawn = (Vector2)AttackOrigin.position +
                    new Vector2(arrowSpawnOffset.x * direction, arrowSpawnOffset.y);
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(spawn, 0.1f);
    }

    private void OnDisable()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        if (animator != null && isAttacking)
        {
            animator.SetBool(attackParameterName, false);
            ResetAttackSpeed();
        }

        isAttacking = false;
    }
}