using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ProjectileController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ProjectileDefinition projectileDefinition;

    [Header("Hit Behavior")]
    [Tooltip("If enabled, projectile is destroyed immediately on hitting the player (arrows, fireballs) instead of sticking.")]
    [SerializeField] private bool destroyOnPlayerHit;

    [Header("Sticky Effect")]
    [SerializeField, Min(0.1f)] private float stuckDuration = 2.5f;

    [Header("Collision")]
    [Tooltip("Layers that destroy the projectile on contact (e.g. Ground, Obstacle).")]
    [SerializeField] private LayerMask obstacleLayers;
    [SerializeField] private bool rotateTowardsDirection;

    private Rigidbody2D rb;
    private Collider2D projectileCollider;

    private Vector2 movementDirection;
    private float currentSpeed;
    private float remainingLifetime;

    private bool isLaunched;
    private bool hasHitPlayer;
    private bool isStuck;

    public ProjectileDefinition Definition => projectileDefinition;

    public event Action<ProjectileDefinition, Collider2D> OnPlayerHit;
    public event Action<ProjectileController> OnDestroyed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (!isLaunched || isStuck)
            return;

        UpdateMovementSpeed();
        UpdateLifetime();
    }

    private void FixedUpdate()
    {
        if (!isLaunched || isStuck || rb == null || !rb.simulated)
            return;

        rb.linearVelocity = movementDirection * currentSpeed;
    }

    public void Launch(Vector2 direction)
    {
        if (isLaunched)
            return;

        if (projectileDefinition == null)
        {
            Debug.LogError("[ProjectileController] Projectile Definition atanmamış!", this);
            Destroy(gameObject);
            return;
        }

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (rb == null)
        {
            Debug.LogError("[ProjectileController] Rigidbody2D bulunamadı!", this);
            Destroy(gameObject);
            return;
        }

        if (direction.sqrMagnitude <= 0.0001f)
        {
            Debug.LogWarning("[ProjectileController] Geçersiz fırlatma yönü!", this);
            Destroy(gameObject);
            return;
        }

        movementDirection = direction.normalized;

        if (rotateTowardsDirection)
        {
            float angle = Mathf.Atan2(movementDirection.y, movementDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        currentSpeed = projectileDefinition.MovementSpeed;
        remainingLifetime = projectileDefinition.Lifetime;

        isLaunched = true;

        rb.linearVelocity = movementDirection * currentSpeed;
    }

    private void UpdateMovementSpeed()
    {
        float speedReduction =
            projectileDefinition.SpeedReductionPerSecond * Time.deltaTime;

        currentSpeed = Mathf.Max(0f, currentSpeed - speedReduction);
    }

    private void UpdateLifetime()
    {
        remainingLifetime -= Time.deltaTime;

        if (remainingLifetime <= 0f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isLaunched || hasHitPlayer || isStuck || other == null)
            return;

        bool hitPlayer = other.CompareTag("Player") ||
            (other.attachedRigidbody != null &&
             other.attachedRigidbody.CompareTag("Player")) ||
            other.transform.root.CompareTag("Player");

        if (hitPlayer)
        {
            hasHitPlayer = true;
            OnPlayerHit?.Invoke(projectileDefinition, other);

            if (destroyOnPlayerHit)
                Destroy(gameObject);
            else
                StickToPlayer(other);

            return;
        }

        if (other.isTrigger)
            return;

        int otherLayerMask = 1 << other.gameObject.layer;
        if ((obstacleLayers.value & otherLayerMask) != 0)
            Destroy(gameObject);
    }

    private void StickToPlayer(Collider2D playerCollider)
    {
        isStuck = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        if (projectileCollider != null)
            projectileCollider.enabled = false;

        Transform playerTransform =
            playerCollider.attachedRigidbody != null
                ? playerCollider.attachedRigidbody.transform
                : playerCollider.transform.root;

        // Mermiyi oyuncunun tam merkezine yerleştir.
        transform.SetParent(playerTransform, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        StartCoroutine(StuckEffect());
    }

    private IEnumerator StuckEffect()
    {
        yield return new WaitForSeconds(stuckDuration);

        Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (rb != null && rb.simulated)
            rb.linearVelocity = Vector2.zero;
    }

    private void OnDestroy()
    {
        OnDestroyed?.Invoke(this);
    }

    private void OnValidate()
    {
        stuckDuration = Mathf.Max(0.1f, stuckDuration);
    }
}