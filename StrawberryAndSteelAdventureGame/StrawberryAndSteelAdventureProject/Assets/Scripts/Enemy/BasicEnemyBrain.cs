using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable AI brain for basic enemies without special attacks.
/// Supports both melee (sword swing) and ranged (fireball / arrow) combat modes.
/// </summary>
public sealed class BasicEnemyBrain : MonoBehaviour
{
    public enum AttackMode
    {
        Melee,
        Ranged
    }

    private enum BrainAnimation { None, Idle, Run, Attack, Hurt }

    [Header("References")]
    [SerializeField] private EnemyController enemyController;

    [Header("Combat Mode")]
    [SerializeField] private AttackMode attackMode = AttackMode.Melee;

    [Header("Ranged Attack (Used when Attack Mode = Ranged)")]
    [SerializeField] private ProjectileController projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private float targetAimOffsetY = 0.8f;

    [Header("Patrol (local X coordinates)")]
    [SerializeField] private float patrolPointA = -2f;
    [SerializeField] private float patrolPointB = 2f;

    [Header("Patrol / Idle Cycle")]
    [SerializeField, Min(0.1f)] private float patrolDurationBeforeIdle = 16f;
    [SerializeField, Min(0f)] private float patrolIdleDuration = 3f;

    [Header("Visual")]
    [Tooltip("Keep enabled if the sprite faces right when localScale.x is positive. Disable if it faces left.")]
    [SerializeField] private bool spriteFacesRight = false;

    [Header("Attack Timing")]
    [SerializeField, Min(0.1f)] private float attackCooldown = 2f;
    [Tooltip("Fallback duration if Animator state completion cannot be read.")]
    [SerializeField, Min(0.1f)] private float attackAnimationDuration = 1f;
    [Tooltip("Delay from attack start until melee damage connects or ranged projectile fires.")]
    [SerializeField, Min(0f)] private float attackActionDelay = 0.5f;
    [SerializeField] private string attackAnimatorStateName = "";

    [Header("Hurt & Audio")]
    [SerializeField, Min(0f)] private float hurtDuration = 0.35f;
    [SerializeField, Min(0f)] private float hurtCooldown = 0.6f;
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

    private readonly List<ProjectileController> activeProjectiles = new List<ProjectileController>();

    private Vector3 startingLocalPosition;
    private EnemyState brainState;
    private BrainAnimation currentAnimation = BrainAnimation.None;

    private float attackTimer;
    private float attackAnimationTimer;
    private float attackActionTimer;
    private bool pendingAttackAction;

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
            Debug.LogError("BasicEnemyBrain requires an EnemyController.", this);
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
            Debug.LogError("BasicEnemyBrain requires Movement, Detection, Health and Combat references on EnemyController.", this);
            enabled = false;
            return;
        }

        health.OnDamageReceived += HandleDamageReceived;
        health.OnDied += StopForDeath;

        startingLocalPosition = transform.localPosition;
        lastFaceX = transform.position.x;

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

        ClearActiveProjectileSubscriptions();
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
        hurtCooldownTimer = Mathf.Max(0f, hurtCooldownTimer - dt);

        if (pendingAttackAction)
        {
            attackActionTimer -= dt;
            if (attackActionTimer <= 0f)
            {
                pendingAttackAction = false;
                ExecutePendingAttack();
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

        Transform player = detection.PlayerTransform;

        if (!detection.IsPlayerDetected || player == null || (boundPlayerHealth != null && boundPlayerHealth.IsDead))
        {
            if (playerWasDetected)
            {
                playerWasDetected = false;
                returningToStart = true;
            }

            attackAnimationTimer = 0f;
            pendingAttackAction = false;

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
                attackActionTimer = Mathf.Min(attackActionDelay, attackAnimationDuration);
                pendingAttackAction = true;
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

    private void ExecutePendingAttack()
    {
        if (deathHandled || health == null || health.IsDead || combat == null)
            return;

        if (boundPlayerHealth != null && boundPlayerHealth.IsDead)
            return;

        if (attackMode == AttackMode.Melee)
        {
            if (detection.IsPlayerInAttackRange)
                combat.Attack();
            return;
        }

        FireProjectile();
    }

    private void FireProjectile()
    {
        Transform player = detection != null ? detection.PlayerTransform : null;

        if (projectilePrefab == null || projectileSpawnPoint == null || player == null)
            return;

        Vector3 targetPoint = player.position + new Vector3(0f, targetAimOffsetY, 0f);
        Vector2 direction = targetPoint - projectileSpawnPoint.position;

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        PruneActiveProjectiles();

        ProjectileController projectile = Instantiate(
            projectilePrefab,
            projectileSpawnPoint.position,
            Quaternion.identity);

        if (projectile != null)
        {
            projectile.OnPlayerHit += OnProjectileHit;
            projectile.OnDestroyed += OnProjectileDestroyed;
            activeProjectiles.Add(projectile);
            projectile.Launch(direction.normalized);
        }
    }

    private void OnProjectileHit(ProjectileDefinition definition, Collider2D playerCollider)
    {
        if (combat == null || definition == null || playerCollider == null ||
            enemyController == null || enemyController.Definition == null)
        {
            return;
        }

        int damage = Mathf.Max(1, Mathf.RoundToInt(
            enemyController.Definition.AttackDamage * definition.DamageMultiplier));

        combat.SpecialAttack(damage);
    }

    private void OnProjectileDestroyed(ProjectileController projectile)
    {
        if (projectile == null)
            return;

        projectile.OnPlayerHit -= OnProjectileHit;
        projectile.OnDestroyed -= OnProjectileDestroyed;
        activeProjectiles.Remove(projectile);
    }

    private void PruneActiveProjectiles()
    {
        for (int i = activeProjectiles.Count - 1; i >= 0; i--)
        {
            if (activeProjectiles[i] == null)
                activeProjectiles.RemoveAt(i);
        }
    }

    private void ClearActiveProjectileSubscriptions()
    {
        for (int i = 0; i < activeProjectiles.Count; i++)
        {
            ProjectileController projectile = activeProjectiles[i];
            if (projectile == null)
                continue;

            projectile.OnPlayerHit -= OnProjectileHit;
            projectile.OnDestroyed -= OnProjectileDestroyed;
        }

        activeProjectiles.Clear();
    }

    private void HandleDamageReceived(int damage, bool isCritical)
    {
        if (deathHandled || health == null || health.IsDead || health.CurrentHealth <= 0f || damage <= 0)
            return;

        if (hurtCooldownTimer > 0f || pendingAttackAction)
            return;

        hurtTimer = hurtDuration;
        hurtCooldownTimer = hurtCooldown;
        pendingAttackAction = false;
        patrolTimer = 0f;
        patrolIdleTimer = 0f;
        isPatrolIdle = false;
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

            if (!string.IsNullOrEmpty(attackAnimatorStateName) && animation != null)
                return !animation.IsStateFinished(attackAnimatorStateName);

            return false;
        }

        if (currentAnimation == BrainAnimation.Hurt)
            return hurtTimer > 0f;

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

    private void SetState(EnemyState state, bool restartSound = false)
    {
        if (enemyController.CurrentState != state)
            enemyController.SetState(state);

        bool changed = !stateInitialized || brainState != state;

        if (!changed && !restartSound)
            return;

        if (changed && debugLogs)
            Debug.Log($"[{name}] State: {(stateInitialized ? brainState.ToString() : "-")} -> {state}", this);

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
        pendingAttackAction = false;

        if (movement != null)
            movement.Stop(false, true);

        if (enemyController != null)
        {
            enemyController.SetState(EnemyState.Death);

            if (debugLogs)
                Debug.Log($"[{name}] Death", this);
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
        Gizmos.DrawWireSphere(worldA, 0.2f);
        Gizmos.DrawWireSphere(worldB, 0.2f);

        if (attackMode == AttackMode.Ranged && projectileSpawnPoint != null)
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
            Gizmos.DrawWireSphere(projectileSpawnPoint.position, 0.12f);
        }
    }

    private void OnValidate()
    {
        attackCooldown = Mathf.Max(0.1f, attackCooldown);
        attackAnimationDuration = Mathf.Max(0.1f, attackAnimationDuration);
        attackActionDelay = Mathf.Clamp(attackActionDelay, 0f, attackAnimationDuration);
        patrolDurationBeforeIdle = Mathf.Max(0.1f, patrolDurationBeforeIdle);
        patrolIdleDuration = Mathf.Max(0f, patrolIdleDuration);
        hurtDuration = Mathf.Max(0f, hurtDuration);
        hurtCooldown = Mathf.Max(0f, hurtCooldown);
        stateAudioInterval = Mathf.Max(0f, stateAudioInterval);
    }
}
