
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class ArrowProjectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifetime = 5f;

    private Rigidbody2D rb;
    private Collider2D projectileCollider;

    private int damage;
    private bool isCriticalHit;
    private float direction;
    private bool initialized;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<Collider2D>();
    }

    public void Initialize(int damage, bool isCriticalHit, bool facingRight, Transform owner)
    {
        if (initialized)
            return;

        this.damage = damage;
        this.isCriticalHit = isCriticalHit;
        direction = facingRight ? 1f : -1f;

        initialized = true;

        transform.localScale = new Vector3(
            Mathf.Abs(transform.localScale.x) * direction,
            transform.localScale.y,
            transform.localScale.z
        );

        rb.linearVelocity = Vector2.right * direction * speed;

        if (owner != null)
        {
            Collider2D[] ownerColliders = owner.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D ownerCollider in ownerColliders)
            {
                if (ownerCollider != null)
                    Physics2D.IgnoreCollision(projectileCollider, ownerCollider);
            }
        }

        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized || other.isTrigger)
            return;

        EnemyHealth enemyHealth = other.GetComponentInParent<EnemyHealth>();

        if (enemyHealth == null || enemyHealth.IsDead)
            return;

        enemyHealth.TakeDamage(damage, isCriticalHit);

        Destroy(gameObject);
    }
}
