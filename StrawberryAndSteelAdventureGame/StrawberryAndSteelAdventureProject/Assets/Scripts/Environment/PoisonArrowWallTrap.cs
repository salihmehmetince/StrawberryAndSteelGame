using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PoisonArrowWallTrap : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PoisonArrowProjectile projectilePrefab;
    [SerializeField] private Transform[] firingPoints;

    [Header("Firing")]
    [SerializeField, Min(0f)] private float initialDelay = 1f;
    [SerializeField, Min(0.1f)] private float fireInterval = 2f;
    [SerializeField] private Vector2 localFireDirection = Vector2.right;

    [Header("Projectile")]
    [SerializeField, Min(0.1f)] private float projectileSpeed = 7f;
    [SerializeField, Min(1)] private int projectileDamage = 10;
    [SerializeField, Min(0.1f)] private float maxFlightDistance = 16f;
    [SerializeField, Min(0.1f)] private float projectileLifetime = 5f;
    [SerializeField] private bool fireFromAllPoints = true;

    private Coroutine firingRoutine;
    private int nextFiringPointIndex;

    private void Awake()
    {
        ResolveFiringPoints();
    }

    private void OnEnable()
    {
        if (firingRoutine == null)
            firingRoutine = StartCoroutine(FiringRoutine());
    }

    private void OnDisable()
    {
        if (firingRoutine == null)
            return;

        StopCoroutine(firingRoutine);
        firingRoutine = null;
    }

    private IEnumerator FiringRoutine()
    {
        if (initialDelay > 0f)
            yield return new WaitForSeconds(initialDelay);

        while (enabled && gameObject.activeInHierarchy)
        {
            FireArrow();
            yield return new WaitForSeconds(Mathf.Max(0.1f, fireInterval));
        }

        firingRoutine = null;
    }

    public void FireNow()
    {
        FireArrow();
    }

    public void SetFireFromAllPoints(bool value)
    {
        fireFromAllPoints = value;
    }

    private void FireArrow()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError("PoisonArrowWallTrap requires a PoisonArrowProjectile prefab reference.", this);
            return;
        }

        ResolveFiringPoints();
        if (firingPoints == null || firingPoints.Length == 0)
        {
            Debug.LogError("PoisonArrowWallTrap requires at least one FiringPoint child.", this);
            return;
        }

        if (fireFromAllPoints)
        {
            foreach (Transform firingPoint in firingPoints)
            {
                if (firingPoint != null)
                    FireArrowFromPoint(firingPoint);
            }

            return;
        }

        Transform selectedPoint = firingPoints[nextFiringPointIndex % firingPoints.Length];
        nextFiringPointIndex = (nextFiringPointIndex + 1) % firingPoints.Length;
        FireArrowFromPoint(selectedPoint);
    }

    private void FireArrowFromPoint(Transform firingPoint)
    {
        Vector3 transformedDirection = transform.TransformDirection(
            new Vector3(localFireDirection.x, localFireDirection.y, 0f));
        Vector2 direction = new Vector2(transformedDirection.x, transformedDirection.y);
        if (direction.sqrMagnitude <= 0.0001f)
            direction = new Vector2(transform.right.x, transform.right.y);

        direction.Normalize();
        Vector3 spawnPosition = firingPoint != null ? firingPoint.position : transform.position;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        PoisonArrowProjectile projectile = Instantiate(
            projectilePrefab,
            spawnPosition,
            Quaternion.Euler(0f, 0f, angle));

        Collider2D projectileCollider = projectile.GetComponent<Collider2D>();
        if (projectileCollider != null)
        {
            foreach (Collider2D trapCollider in GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(projectileCollider, trapCollider);
        }

        projectile.Launch(
            direction,
            projectileSpeed,
            projectileDamage,
            maxFlightDistance,
            projectileLifetime);
    }

    private void ResolveFiringPoints()
    {
        if (firingPoints != null && firingPoints.Length > 0)
            return;

        Transform[] children = GetComponentsInChildren<Transform>(true);
        System.Collections.Generic.List<Transform> resolved =
            new System.Collections.Generic.List<Transform>();

        foreach (Transform child in children)
        {
            if (child != transform && child.name.StartsWith("FiringPoint"))
                resolved.Add(child);
        }

        resolved.Sort((a, b) =>
        {
            float aX = a.localPosition.x;
            float bX = b.localPosition.x;
            return bX.CompareTo(aX);
        });

        firingPoints = resolved.ToArray();

        if (firingPoints.Length != 6)
            Debug.LogWarning(
                $"PoisonArrowWallTrap found {firingPoints.Length} firing points; expected 6.",
                this);
    }

    private void OnValidate()
    {
        initialDelay = Mathf.Max(0f, initialDelay);
        fireInterval = Mathf.Max(0.1f, fireInterval);
        projectileSpeed = Mathf.Max(0.1f, projectileSpeed);
        projectileDamage = Mathf.Max(1, projectileDamage);
        maxFlightDistance = Mathf.Max(0.1f, maxFlightDistance);
        projectileLifetime = Mathf.Max(0.1f, projectileLifetime);
    }
}
