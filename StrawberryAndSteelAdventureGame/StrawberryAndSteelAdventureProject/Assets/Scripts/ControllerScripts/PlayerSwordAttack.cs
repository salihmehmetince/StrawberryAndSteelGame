using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerSwordAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Animation")]
    [Tooltip("Animator'daki SALDIRI STATE'inin adý (klip adý deðil, state adý).")]
    [SerializeField] private string attackStateName = "Transformation1AttackWithSword2";
    [SerializeField] private string attackParameterName = "IsSwordAttack";
    [SerializeField] private int animatorLayer = 0;

    [Tooltip("Doluysa hýz, bu float parametreyle (state'in Speed Multiplier'ý) verilir. " +
             "Boþsa animator.speed kullanýlýr.")]
    [SerializeField] private string speedMultiplierParameter = "";

    [Tooltip("Animasyon bu orana gelince bool kapatýlýr. Döngüyü önler.")]
    [SerializeField, Range(0.5f, 1f)] private float finishNormalizedTime = 0.95f;

    [Tooltip("Saldýrý state'ine geçiþ için beklenecek en uzun süre (sn).")]
    [SerializeField] private float stateEnterTimeout = 0.5f;

    [Header("Attack Hitbox")]
    [SerializeField] private Vector2 attackBoxSize = new Vector2(1.5f, 1f);
    [SerializeField] private Vector2 attackOffset = new Vector2(1f, 0f);
    [SerializeField] private LayerMask attackTargetLayers;
    [SerializeField] private LayerMask obstructionLayers;
    [Tooltip("Engel kontrolü ray'inin baþlangýcý (oyuncu pivotuna göre). Ayak hizasý yerine gövde.")]
    [SerializeField] private Vector2 obstructionRayOriginOffset = new Vector2(0f, 0.5f);

    [Header("Hit Timing")]
    [Tooltip("Animation Event gelmezse vuruþu animasyon ilerlemesine göre kendisi yapar.")]
    [SerializeField] private bool useTimedHitFallback = true;
    [SerializeField, Range(0f, 1f)] private float hitNormalizedTime = 0.5f;

    private const float MinimumCooldown = 0.2f;

    private bool isAttacking;
    private bool attackInputQueued;
    private bool attackFacingRight;
    private bool isCriticalHit;
    private bool hitPerformed;

    private float attackCooldownTimer;
    private float previousAnimatorSpeed = 1f;

    private int currentAttackDamage;

    private Coroutine attackCoroutine;

    private readonly HashSet<EnemyHealth> hitEnemies = new HashSet<EnemyHealth>();
    private readonly Collider2D[] hitBuffer = new Collider2D[16];

    public bool IsAttacking => isAttacking;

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
            Debug.LogError("PlayerSwordAttack: Animator not found.", this);
            enabled = false;
            return;
        }

        if (inputHandler == null)
        {
            Debug.LogError("PlayerSwordAttack: PlayerInputHandler not found.", this);
            enabled = false;
            return;
        }

        if (attackTargetLayers.value == 0)
            Debug.LogWarning("PlayerSwordAttack: attackTargetLayers boþ, hiçbir düþmana vurulamaz.", this);
    }

    private void Update()
    {
        if (attackCooldownTimer > 0f)
            attackCooldownTimer = Mathf.Max(0f, attackCooldownTimer - Time.deltaTime);

        if (inputHandler.ConsumeAttack())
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
            Debug.LogError("PlayerSwordAttack: GameBootstrapper not found.", this);
            return;
        }

        int playerId = GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService.GetLevelStats(playerId);

        if (stats == null)
            return;

        float attackSpeed = Mathf.Max(0.01f, stats.AttackSpeed);

        attackCooldownTimer = Mathf.Max(
            MinimumCooldown,
            PlayerActionDuration.SwordAttackCooldown / attackSpeed
        );

        currentAttackDamage = Mathf.Max(0, Mathf.RoundToInt(stats.Attack));

        isCriticalHit = Random.Range(0f, 100f) < stats.CriticalChance;
        if (isCriticalHit)
            currentAttackDamage = Mathf.RoundToInt(currentAttackDamage * stats.CriticalDamage);

        attackFacingRight = playerMovement == null || playerMovement.IsFacingRight;

        hitEnemies.Clear();
        hitPerformed = false;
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

    /// <summary>
    /// Süreyi tahmin etmek yerine Animator state'inin gerçek ilerlemesini izler.
    /// Böylece state hýzý, animator.speed veya klip uzunluðu ne olursa olsun
    /// animasyon tam bir kez oynar.
    /// </summary>
    private IEnumerator AttackRoutine()
    {
        // 1) Saldýrý state'ine girmesini bekle (güvenlik için zaman aþýmý var).
        float waited = 0f;
        AnimatorStateInfo info;

        while (!TryGetAttackState(out info))
        {
            waited += Time.deltaTime;
            if (waited >= stateEnterTimeout)
            {
                Debug.LogWarning(
                    $"PlayerSwordAttack: '{attackStateName}' state'ine girilemedi. " +
                    "State adýný ve Animator geçiþlerini kontrol et.", this);
                FinishAttack();
                yield break;
            }
            yield return null;
        }

        // 2) State boyunca ilerlemeyi izle.
        bool boolReleased = false;

        while (TryGetAttackState(out info))
        {
            if (useTimedHitFallback && !hitPerformed && info.normalizedTime >= hitNormalizedTime)
                SwordAttackHit();

            // Döngüye girmeden hemen önce bool'u kapat.
            if (!boolReleased && info.normalizedTime >= finishNormalizedTime)
            {
                animator.SetBool(attackParameterName, false);
                boolReleased = true;
            }

            // Loop Time kapalýysa state sonunda takýlý kalmasýn.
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

    // Animation Event olarak da çaðrýlabilir.
    public void SwordAttackHit()
    {
        if (!isAttacking)
            return;

        hitPerformed = true;

        Vector2 attackCenter = GetAttackCenter();

        ContactFilter2D filter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = attackTargetLayers,
            useTriggers = true
        };

        int count = Physics2D.OverlapBox(attackCenter, attackBoxSize, 0f, filter, hitBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D target = hitBuffer[i];
            if (target == null)
                continue;

            EnemyHealth enemyHealth = target.GetComponentInParent<EnemyHealth>();
            if (enemyHealth == null)
                continue;

            if (enemyHealth.IsDead || hitEnemies.Contains(enemyHealth))
                continue;

            if (IsBlockedByObstacle(target))
                continue;

            hitEnemies.Add(enemyHealth);
            enemyHealth.TakeDamage(currentAttackDamage);
        }
    }

    private Transform AttackOrigin => playerMovement != null ? playerMovement.transform : transform;

    private Vector2 GetAttackCenter()
    {
        float direction = attackFacingRight ? 1f : -1f;
        Vector2 mirroredOffset = new Vector2(attackOffset.x * direction, attackOffset.y);
        return (Vector2)AttackOrigin.position + mirroredOffset;
    }

    private bool IsBlockedByObstacle(Collider2D target)
    {
        if (obstructionLayers.value == 0)
            return false;

        Vector2 origin = (Vector2)AttackOrigin.position + obstructionRayOriginOffset;
        Vector2 targetPoint = target.ClosestPoint(origin);

        RaycastHit2D hit = Physics2D.Linecast(origin, targetPoint, obstructionLayers);
        return hit.collider != null;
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

        Transform origin = AttackOrigin;
        float direction = facingRight ? 1f : -1f;

        Vector2 center = (Vector2)origin.position +
                         new Vector2(attackOffset.x * direction, attackOffset.y);

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(center, attackBoxSize);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere((Vector2)origin.position + obstructionRayOriginOffset, 0.05f);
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
        hitEnemies.Clear();
    }
}