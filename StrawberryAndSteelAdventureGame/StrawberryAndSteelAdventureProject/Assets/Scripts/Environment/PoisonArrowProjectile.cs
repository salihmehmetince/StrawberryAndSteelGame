using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
[DisallowMultipleComponent]
public sealed class PoisonArrowProjectile : MonoBehaviour
{
    [Header("Projectile Defaults")]
    [SerializeField, Min(0.1f)] private float speed = 7f;
    [SerializeField, Min(1)] private int damage = 10;
    [SerializeField, Min(0.1f)] private float maxFlightDistance = 16f;
    [SerializeField, Min(0.1f)] private float lifetime = 5f;

    private Rigidbody2D body;
    private Collider2D hitCollider;
    private Vector2 direction;
    private Vector2 launchPosition;
    private float configuredSpeed;
    private float configuredDistance;
    private int configuredDamage;
    private bool launched;
    private bool consumed;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        hitCollider = GetComponent<Collider2D>();

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.useFullKinematicContacts = true;

        hitCollider.isTrigger = true;
    }

    public void Launch(Vector2 travelDirection)
    {
        Launch(travelDirection, speed, damage, maxFlightDistance, lifetime);
    }

    public void Launch(
        Vector2 travelDirection,
        float projectileSpeed,
        int hitDamage,
        float flightDistance,
        float projectileLifetime)
    {
        if (body == null)
            body = GetComponent<Rigidbody2D>();

        direction = travelDirection.sqrMagnitude > 0.0001f
            ? travelDirection.normalized
            : Vector2.right;
        configuredSpeed = Mathf.Max(0.1f, projectileSpeed);
        configuredDamage = Mathf.Max(1, hitDamage);
        configuredDistance = Mathf.Max(0.1f, flightDistance);
        launchPosition = body.position;
        launched = true;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        body.rotation = angle;
        Destroy(gameObject, Mathf.Max(0.1f, projectileLifetime));
    }

    private void FixedUpdate()
    {
        if (!launched || consumed)
            return;

        Vector2 nextPosition = body.position + direction * configuredSpeed * Time.fixedDeltaTime;
        Vector2 travelled = nextPosition - launchPosition;

        if (travelled.sqrMagnitude >= configuredDistance * configuredDistance)
        {
            body.MovePosition(launchPosition + direction * configuredDistance);
            Consume();
            return;
        }

        body.MovePosition(nextPosition);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!launched || consumed || other == null)
            return;

        if (TryGetPlayerHealth(other, out PlayerHealth playerHealth))
        {
            if (!playerHealth.IsDead)
                playerHealth.TakeDamage(configuredDamage, transform.position);

            Consume();
            return;
        }

        // Ignore sensor trigger volumes; solid walls and ground stop the arrow.
        if (other.isTrigger)
            return;

        Consume();
    }

    private void Consume()
    {
        if (consumed)
            return;

        consumed = true;
        if (hitCollider != null)
            hitCollider.enabled = false;
        Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        OnTriggerEnter2D(other);
    }

    private static bool TryGetPlayerHealth(Collider2D other, out PlayerHealth playerHealth)
    {
        playerHealth = null;

        bool isPlayer = other.CompareTag("Player") ||
                        other.transform.root.CompareTag("Player") ||
                        (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"));

        if (!isPlayer)
            return false;

        playerHealth = other.GetComponent<PlayerHealth>() ??
                       other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null && other.attachedRigidbody != null)
        {
            playerHealth = other.attachedRigidbody.GetComponent<PlayerHealth>() ??
                           other.attachedRigidbody.GetComponentInChildren<PlayerHealth>();
        }

        return true;
    }

    private void OnValidate()
    {
        speed = Mathf.Max(0.1f, speed);
        damage = Mathf.Max(1, damage);
        maxFlightDistance = Mathf.Max(0.1f, maxFlightDistance);
        lifetime = Mathf.Max(0.1f, lifetime);
    }
}
