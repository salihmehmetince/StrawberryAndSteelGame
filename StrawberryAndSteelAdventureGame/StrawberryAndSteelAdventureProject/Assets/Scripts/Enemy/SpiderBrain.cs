using System.Collections.Generic;
using UnityEngine;

/// <summary>Spider-specific patrol, target, melee, special-attack and audio decisions.</summary>
public sealed class SpiderBrain : MonoBehaviour
{
    private enum BrainAnimation { None, Idle, Run, Attack, Hurt }

    [Header("References")]
    [SerializeField] private EnemyController enemyController;
    [SerializeField] private ProjectileController projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;

    [Header("Patrol (local X coordinates)")]
    [SerializeField] private float patrolPointA = -2f;
    [SerializeField] private float patrolPointB = 2f;

    [Header("Patrol / Idle Cycle")]
    [SerializeField, Min(0.1f)] private float patrolDurationBeforeIdle = 20f;
    [SerializeField, Min(0f)] private float patrolIdleDuration = 3f;

    [Header("Visual")]
    [Tooltip("Sprite, localScale.x pozitifken sağa bakıyorsa açık bırak. Sola bakıyorsa kapat.")]
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Combat")]
    [SerializeField, Min(0.05f)] private float attackCooldown = 1.5f;
    [Tooltip("Fallback minimum; the Animator clip completion is checked when available.")]
    [SerializeField, Min(0.05f)] private float attackAnimationDuration = 0.5f;
    [SerializeField, Min(0f)] private float specialAttackMinimumInterval = 4f;
    [SerializeField, Min(0f)] private float specialAttackMaximumInterval = 7f;
    [SerializeField, Range(0f, 100f)] private float specialAttackHealthThreshold = 50f;
    [SerializeField, Min(0f)] private float specialAttackRecoveryDuration = 0.75f;
    [SerializeField, Min(0f)] private float hurtDuration = 0.35f;
    [SerializeField, Min(0f)] private float stateAudioInterval = 5f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs;

    private const float ArriveDistance = 0.08f;
    private const float FaceDeadZone = 0.05f;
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
    private float specialAttackTimer;
    private float specialRecoveryTimer;
    private float audioTimer;
    private float hurtTimer;
    private float patrolTimer;
    private float patrolIdleTimer;
    private float lastFaceX;
    private bool stateInitialized;
    private bool patrolStarted;
    private bool specialTimerStarted;
    private bool lowHealthSpecialAttackUsed;
    private bool playerWasDetected;
    private bool returningToStart;
    private bool deathHandled;
    private bool isPatrolIdle;
    private string lastLoggedAnimationInfo;
    private float debugLogTimer;
    private Transform boundPlayerTransform;
    private PlayerHealth boundPlayerHealth;

    private void Start()
    {
        if (enemyController == null)
            enemyController = GetComponent<EnemyController>();

        if (enemyController == null)
        {
            Debug.LogError("SpiderBrain requires an EnemyController.", this);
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
            Debug.LogError("SpiderBrain requires Movement, Detection, Health and Combat references on EnemyController.", this);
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

        ClearActiveProjectileSubscriptions();
    }

    private void LateUpdate()
    {
        if (!debugLogs || enemyController == null || enemyController.Animation == null)
            return;

        debugLogTimer -= Time.deltaTime;

        if (debugLogTimer > 0f)
            return;

        debugLogTimer = 0.5f;

        string animationInfo = enemyController.Animation.GetDebugStateDescription();

        if (animationInfo == lastLoggedAnimationInfo)
            return;

        lastLoggedAnimationInfo = animationInfo;
        Debug.Log($"[SpiderBrain] Animator: {animationInfo}", this);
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

        if (hurtTimer > 0f)
        {
            hurtTimer -= dt;

            if (hurtTimer > 0f)
            {
                UpdateStateAudio();
                return;
            }
        }

        // Keep one-shot actions visible until their Animator state completes.
        if (IsOneShotAnimationPending())
        {
            StopMoving();
            UpdateStateAudio();
            return;
        }

        // Özel saldırı sonrası toparlanma: diğer kararlar çalışmaz.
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
                // Takip bitti: önce başlangıç noktasına dön, sonra devriyeye devam et.
                playerWasDetected = false;
                returningToStart = true;
            }

            specialTimerStarted = false;
            attackAnimationTimer = 0f;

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

            // Yeni state'e girerken ses bir kez çalar; menzilde kalırsak her vuruşta yeniden başlar.
            SetState(EnemyState.Attack, attackReady);

            if (attackReady)
            {
                PlayAnimation(BrainAnimation.Attack, true);
                combat.Attack();
                attackTimer = Mathf.Max(0.05f, attackCooldown);
                attackAnimationTimer = attackAnimationDuration;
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
                // Oyuncu tam üstte/altta (dikeyde menzil dışı): yerinde yürümeyi önle.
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

        hurtTimer = hurtDuration;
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

        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();

        if (playerHealth == null)
            playerHealth = player.GetComponentInChildren<PlayerHealth>();

        if (playerHealth == null)
            playerHealth = player.GetComponentInParent<PlayerHealth>();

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

        if (animation == null)
            return false;

        if (currentAnimation == BrainAnimation.Attack)
        {
            if (attackAnimationTimer > 0f)
                return true;

            return !animation.IsStateFinished("SpiderAttack");
        }

        if (currentAnimation == BrainAnimation.Hurt)
            return !animation.IsStateFinished("SpiderHurt");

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
        if (projectilePrefab == null || projectileSpawnPoint == null || health.MaxHealth <= 0f)
        {
            specialTimerStarted = false;
            return false;
        }

        float healthPercent = health.CurrentHealth / health.MaxHealth * 100f;

        // Can ilk kez eşik değerin ALTINA düştüyse bekleme süresini atla.
        bool shouldTriggerLowHealthAttack =
            healthPercent < specialAttackHealthThreshold &&
            !lowHealthSpecialAttackUsed;

        if (shouldTriggerLowHealthAttack)
        {
            specialAttackTimer = 0f;
            specialTimerStarted = true;
        }
        else if (!specialTimerStarted)
        {
            // Normal özel saldırı döngüsü: rastgele min-max saniye.
            specialAttackTimer = Random.Range(
                specialAttackMinimumInterval,
                specialAttackMaximumInterval);

            specialTimerStarted = true;
        }

        // Anlık düşük can saldırısı değilse normal süreyi azalt.
        if (!shouldTriggerLowHealthAttack)
            specialAttackTimer -= dt;

        if (specialAttackTimer > 0f)
            return false;

        Vector2 direction = (Vector2)(player.position - projectileSpawnPoint.position);

        if (direction.sqrMagnitude <= 0.0001f)
        {
            specialTimerStarted = false;
            return false;
        }

        StopMoving();
        attackAnimationTimer = 0f;
        SetState(EnemyState.SpecialAttack, true);
        PlayAnimation(BrainAnimation.Attack, true);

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

            // Düşük can nedeniyle yapılan anlık saldırı yalnızca bir kez gerçekleşir.
            if (shouldTriggerLowHealthAttack)
            {
                lowHealthSpecialAttackUsed = true;

                if (debugLogs)
                    Debug.Log("[SpiderBrain] Low health immediate special attack used.", this);
            }
        }

        specialRecoveryTimer = specialAttackRecoveryDuration;
        specialTimerStarted = false;

        return true;
    }

    private void OnProjectileHit(ProjectileDefinition definition, Collider2D playerCollider)
    {
        if (health == null || health.IsDead || combat == null ||
            definition == null || playerCollider == null ||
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

    // ---------- Yön ----------

    private void FacePlayer(Transform player)
    {
        float dx = player.position.x - transform.position.x;

        if (Mathf.Abs(dx) < FaceDeadZone)
            return; // oyuncu tam üstündeyken titremeyi önler

        SetFacing(dx > 0f);
    }

    /// <summary>Devriye / başlangıca dönüş sırasında gerçek hareket yönüne bakar.</summary>
    private void FaceMovementDirection()
    {
        float x = transform.position.x;
        float dx = x - lastFaceX;

        // Rigidbody2D fizik adımında hareket eder; hareket yoksa yönü değiştirme.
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

    // ---------- State, ses, animasyon ----------

    /// <summary>
    /// State'i brain'in kendi takibiyle değiştirir. State değişince (veya restartSound true ise)
    /// EnemyDialogue'a "kes ve bu state'in sesini çal" komutu gönderilir.
    /// </summary>
    private void SetState(EnemyState state, bool restartSound = false)
    {
        if (enemyController.CurrentState != state)
            enemyController.SetState(state);

        bool changed = !stateInitialized || brainState != state;

        if (!changed && !restartSound)
            return;

        if (changed && debugLogs)
            Debug.Log($"[SpiderBrain] State: {(stateInitialized ? brainState.ToString() : "-")} -> {state}", this);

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

        if (debugLogs && currentAnimation != kind)
            Debug.Log($"[SpiderBrain] Animation requested: {currentAnimation} -> {kind}", this);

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

        if (movement != null)
            movement.Stop(false, true);

        if (enemyController != null)
        {
            enemyController.SetState(EnemyState.Death);

            if (debugLogs)
                Debug.Log("[SpiderBrain] Death", this);
        }

        // Death animation & audio are already triggered by EnemyHealth.Die()
        // when death comes through health; avoid restarting/cutting off the clip.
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

        if (projectileSpawnPoint != null)
        {
            Gizmos.color = new Color(1f, 0.4f, 0.9f, 0.9f);
            Gizmos.DrawWireSphere(projectileSpawnPoint.position, 0.1f);
        }
    }

    private void OnValidate()
    {
        attackCooldown = Mathf.Max(0.05f, attackCooldown);
        attackAnimationDuration = Mathf.Max(0.05f, attackAnimationDuration);
        patrolDurationBeforeIdle = Mathf.Max(0.1f, patrolDurationBeforeIdle);
        patrolIdleDuration = Mathf.Max(0f, patrolIdleDuration);
        specialAttackMinimumInterval = Mathf.Max(0f, specialAttackMinimumInterval);
        specialAttackMaximumInterval = Mathf.Max(specialAttackMinimumInterval, specialAttackMaximumInterval);
        specialAttackHealthThreshold = Mathf.Clamp(specialAttackHealthThreshold, 0f, 100f);
        specialAttackRecoveryDuration = Mathf.Max(0f, specialAttackRecoveryDuration);
        hurtDuration = Mathf.Max(0f, hurtDuration);
        stateAudioInterval = Mathf.Max(0f, stateAudioInterval);
    }
}