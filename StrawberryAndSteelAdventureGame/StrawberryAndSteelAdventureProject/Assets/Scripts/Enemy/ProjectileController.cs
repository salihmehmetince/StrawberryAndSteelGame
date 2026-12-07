
using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ProjectileController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ProjectileDefinition projectileDefinition;

    [Header("Sticky Effect")]
    [SerializeField, Min(0.1f)] private float stuckDuration = 2.5f;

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
        if (!isLaunched || isStuck || rb == null)
            return;

        rb.linearVelocity = movementDirection * currentSpeed;
    }

    public void Launch(Vector2 direction)
    {
        if (isLaunched)
            return;

        if (projectileDefinition == null)
        {
            Debug.LogError("[ProjectileController] Projectile Definition atanmamýþ!", this);
            Destroy(gameObject);
            return;
        }

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (rb == null)
        {
            Debug.LogError("[ProjectileController] Rigidbody2D bulunamadý!", this);
            Destroy(gameObject);
            return;
        }

        if (direction.sqrMagnitude <= 0.0001f)
        {
            Debug.LogWarning("[ProjectileController] Geçersiz fýrlatma yönü!", this);
            Destroy(gameObject);
            return;
        }

        movementDirection = direction.normalized;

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
        if (!isLaunched || hasHitPlayer || isStuck)
            return;

        bool hitPlayer = other.CompareTag("Player") ||
            (other.attachedRigidbody != null &&
             other.attachedRigidbody.CompareTag("Player")) ||
            other.transform.root.CompareTag("Player");

        if (!hitPlayer)
            return;

        hasHitPlayer = true;

        OnPlayerHit?.Invoke(projectileDefinition, other);

        StickToPlayer(other);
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

        // Mermiyi oyuncunun tam merkezine yerleþtir.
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
        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private void OnValidate()
    {
        stuckDuration = Mathf.Max(0.1f, stuckDuration);
    }
}
