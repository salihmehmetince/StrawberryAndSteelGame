using UnityEngine;

/// <summary>
/// Melee-focused WoodGolem AI with a ground-erupting vine special attack.
/// </summary>
public sealed class WoodGolemBrain : MonoBehaviour
{
    private enum BrainAnimation { None, Idle, Run, Attack, SpecialAttack, Hurt }

    [Header("References")]
    [SerializeField] private EnemyController enemyController;
    [SerializeField] private WoodGolemVineHazard vineHazardPrefab;

    [Header("Patrol (local X coordinates)")]
    [SerializeField] private float patrolPointA = 0f;
    [SerializeField] private float patrolPointB = 10f;

    [Header("Patrol / Idle Cycle")]
    [SerializeField, Min(0.1f)] private float patrolDurationBeforeIdle = 18f;
    [SerializeField, Min(0f)] private float patrolIdleDuration = 3.5f;

    [Header("Visual")]
    [Tooltip("Keep enabled if WoodGolemPSB faces right when localScale.x is positive. Disable if it faces left.")]
    [SerializeField] private bool spriteFacesRight = false;

    [Header("Melee Combat")]
    [SerializeField, Min(0.1f)] private float attackCooldown = 2.2f;
    [Tooltip("Fallback duration if Animator state completion cannot be read.")]
    [SerializeField, Min(0.1f)] private float attackAnimationDuration = 1.33f;
    [Tooltip("Delay from attack start until the heavy melee blow connects.")]
    [SerializeField, Min(0f)] private float attackHitDelay = 0.78f;

    [Header("Special Attack (Ground Vine Eruption)")]
    [SerializeField, Min(0f)] private float specialAttackMinimumInterval = 6f;
    [SerializeField, Min(0f)] private float specialAttackMaximumInterval = 9f;
    [SerializeField, Min(0f)] private float specialAttackMinRange = 1.2f;
    [SerializeField, Min(0.5f)] private float specialAttackMaxRange = 8.5f;
    [SerializeField, Range(0f, 100f)] private float specialAttackHealthThreshold = 50f;
    [SerializeField, Min(0.1f)] private float specialAttackCastDelay = 0.72f;
    [SerializeField, Min(0.1f)] private float specialAttackAnimationDuration = 2.8f;
    [SerializeField, Min(0f)] private float specialAttackRecoveryDuration = 0.6f;
    [SerializeField, Min(1)] private int vineCount = 3;
    [SerializeField, Min(0.2f)] private float vineSpacing = 1.5f;
    [SerializeField, Min(0f)] private float vineStaggerDelay = 0.14f;
    [SerializeField, Min(0.1f)] private float vineDamageMultiplier = 1.35f;
    [SerializeField] private LayerMask groundLayers = 1 << 3;
    [SerializeField, Min(0.5f)] private float groundRaycastDistance = 12f;

    [Header("Hurt & Audio")]
    [SerializeField, Min(0f)] private float hurtDuration = 0.45f;
    [Tooltip("Heavy golem armor prevents stun-locking from rapid hits.")]
    [SerializeField, Min(0f)] private float hurtCooldown = 2.0f;
    [SerializeField, Min(0f)] private float stateAudioInterval = 6f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs;

    private const float ArriveDistance = 0.1f;
    private const float FaceDeadZone = 0.08f;
    private const float MoveFaceThreshold = 0.002f;

    private EnemyMovement movement;
    private EnemyDetection detection;
    private EnemyHealth health;
    private EnemyCombat combat;
    private EnemyDialogue dialogue;

    private Vector3 startingLocalPosition;
    private EnemyState brainState;
    private BrainAnimation currentAnimation = BrainAnimation.None;

    private float attackTimer;
    private float attackAnimationTimer;
    private float meleeHitTimer;
    private bool pendingMeleeHit;

    private float specialAttackTimer;
    private float specialCastTimer;
    private float specialAnimationTimer;
    private float specialRecoveryTimer;
    private bool pendingVineCast;
    private Vector2 pendingVineTargetPosition;
    private bool specialTimerStarted;
    private bool lowHealthSpecialUsed;

    private float hurtTimer;
    private float hurtCooldownTimer;
    private float audioTimer;
    private float patrolTimer;
    private float patrolIdleTimer;
    private float lastFaceX;

    private bool stateInitialized;
    private bool patrolStarted;
    private bool playerWasDetected;
    private bool returningToStart;
    private bool deathHandled;
    private bool isPatrolIdle;

    private Transform boundPlayerTransform;
    private PlayerHealth boundPlayerHealth;

    private void Start()
    {
        if (enemyController == null)
            enemyController = GetComponent<EnemyController>();

        if (enemyController == null)
        {
            Debug.LogError("WoodGolemBrain requires an EnemyController.", this);
            enabled = false;
            return;
        }

        movement = enemyController.Movement;
        detection = enemyController.Detection;
        health = enemyController.Health;
        combat = enemyController.Combat;
        dialogue = enemyController.Dialogue;

        if (movement == null || detection == null || health == null || combat == null)
        {
            Debug.LogError("WoodGolemBrain requires Movement, Detection, Health and Combat references on EnemyController.", this);
            enabled = false;
            return;
        }

        health.OnDamageReceived += HandleDamageReceived;
        health.OnDied += StopForDeath;

        startingLocalPosition = transform.localPosition;
        lastFaceX = transform.position.x;

        specialAttackMaximumInterval = Mathf.Max(
            specialAttackMinimumInterval,
            specialAttackMaximumInterval);

        BindPlayerHealth();
        StartPatrol();
        SetState(EnemyState.Patrol);
        PlayAnimation(BrainAnimation.Run);
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamageReceived -= HandleDamageReceived;
            health.OnDied -= StopForDeath;
        }
    }

    private void Update()
    {
        if (enemyController == null || health == null || health.IsDead)
        {
            StopForDeath();
            return;
        }

        BindPlayerHealth();

        float dt = Time.deltaTime;
        attackTimer = Mathf.Max(0f, attackTimer - dt);
        attackAnimationTimer = Mathf.Max(0f, attackAnimationTimer - dt);
        specialAnimationTimer = Mathf.Max(0f, specialAnimationTimer - dt);
        hurtCooldownTimer = Mathf.Max(0f, hurtCooldownTimer - dt);

        if (pendingMeleeHit)
        {
            meleeHitTimer -= dt;
            if (meleeHitTimer <= 0f)
            {
                pendingMeleeHit = false;
                if (detection.IsPlayerInAttackRange && (boundPlayerHealth == null || !boundPlayerHealth.IsDead))
                    combat.Attack();
            }
        }

        if (pendingVineCast)
        {
            specialCastTimer -= dt;
            if (specialCastTimer <= 0f)
            {
                pendingVineCast = false;
                SpawnVineEruption(pendingVineTargetPosition);
            }
        }

        if (hurtTimer > 0f)
        {
            hurtTimer -= dt;
            UpdateStateAudio();
            return;
        }

        if (IsOneShotAnimationPending())
        {
            StopMoving();
            UpdateStateAudio();
            return;
        }

        if (specialRecoveryTimer > 0f)
        {
            specialRecoveryTimer -= dt;
            StopMoving();
            UpdateStateAudio();

            if (specialRecoveryTimer > 0f)
                return;
        }

        Transform player = detection.PlayerTransform;

        if (!detection.IsPlayerDetected || player == null || (boundPlayerHealth != null && boundPlayerHealth.IsDead))
        {
            if (playerWasDetected)
            {
                playerWasDetected = false;
                returningToStart = true;
            }

            specialTimerStarted = false;
            attackAnimationTimer = 0f;
            pendingMeleeHit = false;

            if (UpdatePatrolIdleCycle(dt))
            {
                FaceMovementDirection();
                UpdateStateAudio();
                return;
            }

            PatrolOrReturn();
            FaceMovementDirection();
            UpdateStateAudio();
            return;
        }

        playerWasDetected = true;
        patrolTimer = 0f;
        patrolIdleTimer = 0f;
        isPatrolIdle = false;
        returningToStart = false;
        patrolStarted = false;

        FacePlayer(player);
        lastFaceX = transform.position.x;

        if (TrySpecialAttack(player, dt))
        {
            UpdateStateAudio();
            return;
        }

        if (detection.IsPlayerInAttackRange)
        {
            StopMoving();

            bool attackReady = attackTimer <= 0f;
            SetState(EnemyState.Attack, attackReady);

            if (attackReady)
            {
                PlayAnimation(BrainAnimation.Attack, true);
                attackTimer = Mathf.Max(0.1f, attackCooldown);
                attackAnimationTimer = attackAnimationDuration;
                meleeHitTimer = Mathf.Min(attackHitDelay, attackAnimationDuration);
                pendingMeleeHit = true;
            }
            else if (attackAnimationTimer <= 0f)
            {
                PlayAnimation(BrainAnimation.Idle);
            }
        }
        else
        {
            attackAnimationTimer = 0f;

            float playerLocalX = transform.parent != null
                ? transform.parent.InverseTransformPoint(player.position).x
                : player.position.x;

            float horizontalDistance = Mathf.Abs(playerLocalX - transform.localPosition.x);

            if (horizontalDistance <= ArriveDistance)
            {
                StopMoving();
                SetState(EnemyState.Idle);
                PlayAnimation(BrainAnimation.Idle);
            }
            else
            {
                movement.Walk(playerLocalX);
                SetState(EnemyState.Chase);
                PlayAnimation(BrainAnimation.Run);
            }
        }

        UpdateStateAudio();
    }

    private void HandleDamageReceived(int damage, bool isCritical)
    {
        if (deathHandled || health == null || health.IsDead || health.CurrentHealth <= 0f || damage <= 0)
            return;

        // Heavy golem only flinches when hurt cooldown is ready and not mid-cast.
        if (hurtCooldownTimer > 0f || pendingVineCast || specialAnimationTimer > 0f)
            return;

        hurtTimer = hurtDuration;
        hurtCooldownTimer = hurtCooldown;
        pendingMeleeHit = false;
        patrolTimer = 0f;
        patrolIdleTimer = 0f;
        isPatrolIdle = false;
        specialRecoveryTimer = 0f;
        attackAnimationTimer = 0f;
        StopMoving();
        PlayAnimation(BrainAnimation.Hurt, true);
        SetState(EnemyState.Hurt, true);
    }

    private void BindPlayerHealth()
    {
        Transform player = detection != null ? detection.PlayerTransform : null;

        if (player == null)
        {
            boundPlayerTransform = null;
            boundPlayerHealth = null;
            return;
        }

        if (player == boundPlayerTransform && boundPlayerHealth != null)
            return;

        boundPlayerTransform = player;

        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>() ??
            player.GetComponentInChildren<PlayerHealth>() ??
            player.GetComponentInParent<PlayerHealth>();

        boundPlayerHealth = playerHealth;
        combat.SetPlayerHealth(playerHealth);
    }

    private void StopMoving()
    {
        movement.Stop(false, true);
        patrolStarted = false;
    }

    private bool IsOneShotAnimationPending()
    {
        EnemyAnimationController animation = enemyController.Animation;

        if (currentAnimation == BrainAnimation.Attack)
        {
            if (attackAnimationTimer > 0f)
                return true;

            return animation != null && !animation.IsStateFinished("WoodGolemAttack");
        }

        if (currentAnimation == BrainAnimation.SpecialAttack)
        {
            if (specialAnimationTimer > 0f)
                return true;

            return animation != null && !animation.IsStateFinished("WoodGolemSpecialAttack");
        }

        if (currentAnimation == BrainAnimation.Hurt)
        {
            if (hurtTimer > 0f)
                return true;

            return false;
        }

        return false;
    }

    private bool UpdatePatrolIdleCycle(float deltaTime)
    {
        if (returningToStart)
        {
            patrolTimer = 0f;
            return false;
        }

        if (isPatrolIdle)
        {
            patrolIdleTimer = Mathf.Max(0f, patrolIdleTimer - deltaTime);
            StopMoving();
            SetState(EnemyState.Idle);
            PlayAnimation(BrainAnimation.Idle);

            if (patrolIdleTimer > 0f)
                return true;

            isPatrolIdle = false;
            patrolTimer = 0f;
            return false;
        }

        if (!patrolStarted || patrolDurationBeforeIdle <= 0f || patrolIdleDuration <= 0f)
        {
            patrolTimer = 0f;
            return false;
        }

        patrolTimer += deltaTime;

        if (patrolTimer < patrolDurationBeforeIdle)
            return false;

        isPatrolIdle = true;
        patrolIdleTimer = patrolIdleDuration;
        StopMoving();
        SetState(EnemyState.Idle);
        PlayAnimation(BrainAnimation.Idle);

        return patrolIdleTimer > 0f;
    }

    private void StartPatrol()
    {
        if (patrolStarted || movement == null)
            return;

        movement.WalkBetween(patrolPointA, patrolPointB);
        patrolStarted = true;
    }

    private void PatrolOrReturn()
    {
        if (returningToStart)
        {
            float distance = Mathf.Abs(transform.localPosition.x - startingLocalPosition.x);

            if (distance > ArriveDistance)
            {
                SetState(EnemyState.Patrol);
                PlayAnimation(BrainAnimation.Run);
                movement.Walk(startingLocalPosition.x);
                return;
            }

            returningToStart = false;
        }

        SetState(EnemyState.Patrol);
        StartPatrol();
        PlayAnimation(movement.IsMoving ? BrainAnimation.Run : BrainAnimation.Idle);
    }

    private bool TrySpecialAttack(Transform player, float dt)
    {
        if (vineHazardPrefab == null || health.MaxHealth <= 0f)
        {
            specialTimerStarted = false;
            return false;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        bool inSpecialRange = distanceToPlayer >= specialAttackMinRange &&
            distanceToPlayer <= specialAttackMaxRange;

        float healthPercent = health.CurrentHealth / health.MaxHealth * 100f;
        bool shouldTriggerLowHealthSpecial =
            healthPercent < specialAttackHealthThreshold &&
            !lowHealthSpecialUsed;

        if (shouldTriggerLowHealthSpecial)
        {
            specialAttackTimer = 0f;
            specialTimerStarted = true;
        }
        else if (!specialTimerStarted)
        {
            specialAttackTimer = Random.Range(
                specialAttackMinimumInterval,
                specialAttackMaximumInterval);
            specialTimerStarted = true;
        }

        if (!shouldTriggerLowHealthSpecial)
            specialAttackTimer -= dt;

        if (specialAttackTimer > 0f || (!inSpecialRange && !shouldTriggerLowHealthSpecial))
            return false;

        StopMoving();
        pendingMeleeHit = false;
        attackAnimationTimer = 0f;

        pendingVineTargetPosition = player.position;
        specialCastTimer = Mathf.Min(specialAttackCastDelay, specialAttackAnimationDuration);
        specialAnimationTimer = specialAttackAnimationDuration;
        specialRecoveryTimer = specialAttackRecoveryDuration;
        pendingVineCast = true;
        specialTimerStarted = false;

        if (shouldTriggerLowHealthSpecial)
            lowHealthSpecialUsed = true;

        SetState(EnemyState.SpecialAttack, true);
        PlayAnimation(BrainAnimation.SpecialAttack, true);

        if (debugLogs)
            Debug.Log($"[WoodGolemBrain] Special vine eruption triggered at X={pendingVineTargetPosition.x:F2}", this);

        return true;
    }

    private void SpawnVineEruption(Vector2 targetWorldPosition)
    {
        if (vineHazardPrefab == null || deathHandled || (health != null && health.IsDead))
            return;

        int baseDamage = enemyController != null && enemyController.Definition != null
            ? enemyController.Definition.AttackDamage
            : 25;
        int vineDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * vineDamageMultiplier));

        int count = Mathf.Max(1, vineCount);
        float startOffset = -((count - 1) * 0.5f) * vineSpacing;

        for (int i = 0; i < count; i++)
        {
            float offsetX = startOffset + i * vineSpacing;
            float spawnX = targetWorldPosition.x + offsetX;
            float spawnY = ResolveGroundY(spawnX, targetWorldPosition.y);

            // Center vine erupts first, flanking vines stagger outward.
            float centerDistanceIndex = Mathf.Abs(i - (count - 1) * 0.5f);
            float delay = centerDistanceIndex * vineStaggerDelay;

            WoodGolemVineHazard vine = Instantiate(
                vineHazardPrefab,
                new Vector3(spawnX, spawnY, 0f),
                Quaternion.identity);

            if (vine != null)
                vine.Initialize(vineDamage, transform.position, delay, OnVineHitPlayer);
        }
    }

    private float ResolveGroundY(float worldX, float referenceY)
    {
        Vector2 rayOrigin = new Vector2(worldX, Mathf.Max(referenceY, transform.position.y) + 2f);
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, groundRaycastDistance, groundLayers);

        if (hit.collider != null)
            return hit.point.y;

        // Fallback: cast from the golem's own center.
        RaycastHit2D fallbackHit = Physics2D.Raycast(transform.position, Vector2.down, groundRaycastDistance, groundLayers);
        if (fallbackHit.collider != null)
            return fallbackHit.point.y;

        return transform.position.y - 1f;
    }

    private void OnVineHitPlayer(int damage, Vector2 vinePosition)
    {
        if (combat == null || damage <= 0)
            return;

        if (boundPlayerHealth != null && !boundPlayerHealth.IsDead)
            boundPlayerHealth.TakeDamage(damage, vinePosition);
        else
            combat.SpecialAttack(damage);
    }

    // ---------- Facing ----------

    private void FacePlayer(Transform player)
    {
        float dx = player.position.x - transform.position.x;

        if (Mathf.Abs(dx) < FaceDeadZone)
            return;

        SetFacing(dx > 0f);
    }

    private void FaceMovementDirection()
    {
        float x = transform.position.x;
        float dx = x - lastFaceX;

        if (Mathf.Abs(dx) < MoveFaceThreshold)
            return;

        lastFaceX = x;
        SetFacing(dx > 0f);
    }

    private void SetFacing(bool faceRight)
    {
        Vector3 scale = transform.localScale;
        float sign = faceRight == spriteFacesRight ? 1f : -1f;
        scale.x = Mathf.Abs(scale.x) * sign;
        transform.localScale = scale;
    }

    // ---------- State, audio, animation ----------

    private void SetState(EnemyState state, bool restartSound = false)
    {
        if (enemyController.CurrentState != state)
            enemyController.SetState(state);

        bool changed = !stateInitialized || brainState != state;

        if (!changed && !restartSound)
            return;

        if (changed && debugLogs)
            Debug.Log($"[WoodGolemBrain] State: {(stateInitialized ? brainState.ToString() : "-")} -> {state}", this);

        stateInitialized = true;
        brainState = state;
        audioTimer = stateAudioInterval;
        dialogue?.Speak(state, true);
    }

    private void PlayAnimation(BrainAnimation kind, bool restart = false)
    {
        EnemyAnimationController animation = enemyController.Animation;

        if (animation == null)
            return;

        if (!restart && currentAnimation == kind)
            return;

        currentAnimation = kind;

        switch (kind)
        {
            case BrainAnimation.Idle: animation.PlayIdle(); break;
            case BrainAnimation.Run: animation.PlayRun(); break;
            case BrainAnimation.Attack: animation.PlayAttack(); break;
            case BrainAnimation.SpecialAttack: animation.PlaySpecialAttack(); break;
            case BrainAnimation.Hurt: animation.PlayHurt(); break;
        }
    }

    private void UpdateStateAudio()
    {
        if (dialogue == null || stateAudioInterval <= 0f)
            return;

        audioTimer -= Time.deltaTime;

        if (audioTimer > 0f)
            return;

        dialogue.Speak(brainState);
        audioTimer = stateAudioInterval;
    }

    private void StopForDeath()
    {
        if (deathHandled)
            return;

        deathHandled = true;
        pendingMeleeHit = false;
        pendingVineCast = false;

        if (movement != null)
            movement.Stop(false, true);

        if (enemyController != null)
        {
            enemyController.SetState(EnemyState.Death);

            if (debugLogs)
                Debug.Log("[WoodGolemBrain] Death", this);
        }

        if (health == null || !health.IsDead)
        {
            enemyController?.Animation?.PlayDeath();
            dialogue?.Speak(EnemyState.Death, true);
        }
    }

    private void OnDrawGizmosSelected()
    {
        float y = transform.localPosition.y;
        float z = transform.localPosition.z;
        Vector3 localA = new Vector3(patrolPointA, y, z);
        Vector3 localB = new Vector3(patrolPointB, y, z);

        Vector3 worldA = transform.parent != null ? transform.parent.TransformPoint(localA) : localA;
        Vector3 worldB = transform.parent != null ? transform.parent.TransformPoint(localB) : localB;

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.85f);
        Gizmos.DrawLine(worldA, worldB);
        Gizmos.DrawWireSphere(worldA, 0.25f);
        Gizmos.DrawWireSphere(worldB, 0.25f);

        Gizmos.color = new Color(0.3f, 0.95f, 0.35f, 0.65f);
        Gizmos.DrawWireSphere(transform.position, specialAttackMaxRange);
    }

    private void OnValidate()
    {
        attackCooldown = Mathf.Max(0.1f, attackCooldown);
        attackAnimationDuration = Mathf.Max(0.1f, attackAnimationDuration);
        attackHitDelay = Mathf.Clamp(attackHitDelay, 0f, attackAnimationDuration);
        patrolDurationBeforeIdle = Mathf.Max(0.1f, patrolDurationBeforeIdle);
        patrolIdleDuration = Mathf.Max(0f, patrolIdleDuration);
        specialAttackMinimumInterval = Mathf.Max(0f, specialAttackMinimumInterval);
        specialAttackMaximumInterval = Mathf.Max(specialAttackMinimumInterval, specialAttackMaximumInterval);
        specialAttackMaxRange = Mathf.Max(specialAttackMinRange, specialAttackMaxRange);
        specialAttackHealthThreshold = Mathf.Clamp(specialAttackHealthThreshold, 0f, 100f);
        specialAttackCastDelay = Mathf.Max(0.1f, specialAttackCastDelay);
        specialAttackAnimationDuration = Mathf.Max(0.1f, specialAttackAnimationDuration);
        specialAttackRecoveryDuration = Mathf.Max(0f, specialAttackRecoveryDuration);
        vineCount = Mathf.Max(1, vineCount);
        vineSpacing = Mathf.Max(0.2f, vineSpacing);
        vineStaggerDelay = Mathf.Max(0f, vineStaggerDelay);
        vineDamageMultiplier = Mathf.Max(0.1f, vineDamageMultiplier);
        groundRaycastDistance = Mathf.Max(0.5f, groundRaycastDistance);
        hurtDuration = Mathf.Max(0f, hurtDuration);
        hurtCooldown = Mathf.Max(0f, hurtCooldown);
        stateAudioInterval = Mathf.Max(0f, stateAudioInterval);
    }
}
