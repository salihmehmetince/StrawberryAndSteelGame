using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CapsuleCollider2D))]
public sealed class MagicCircleTrap : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField, Min(1)] private int damage = 15;
    [SerializeField, Min(0.1f)] private float damageInterval = 0.75f;

    [Header("Cycle")]
    [SerializeField, Min(0.1f)] private float passiveDuration = 2f;
    [SerializeField, Min(0.1f)] private float activeDuration = 1.5f;

    [Header("Active Visual Pulse")]
    [SerializeField, Min(0f)] private float pulseAmount = 0.025f;
    [SerializeField, Min(0f)] private float pulseSpeed = 5f;

    private CapsuleCollider2D hazardCollider;
    private GameObject passiveVisual;
    private GameObject activeVisual;
    private PlayerHealth playerHealth;
    private bool isActive;
    private float nextDamageTime;
    private Coroutine cycleCoroutine;

    private void Awake()
    {
        hazardCollider = GetComponent<CapsuleCollider2D>();
        hazardCollider.isTrigger = true;
        hazardCollider.enabled = false;

        Transform passiveTransform = transform.Find("PassiveVisual");
        Transform activeTransform = transform.Find("ActiveVisual");
        passiveVisual = passiveTransform != null ? passiveTransform.gameObject : null;
        activeVisual = activeTransform != null ? activeTransform.gameObject : null;

        if (passiveVisual == null || activeVisual == null)
        {
            Debug.LogError("MagicCircleTrap requires PassiveVisual and ActiveVisual children.", this);
            enabled = false;
            return;
        }

        SetActiveState(false);
    }

    private void OnEnable()
    {
        if (hazardCollider != null && passiveVisual != null && activeVisual != null)
            cycleCoroutine = StartCoroutine(CycleRoutine());
    }

    private void OnDisable()
    {
        if (cycleCoroutine != null)
        {
            StopCoroutine(cycleCoroutine);
            cycleCoroutine = null;
        }

        if (hazardCollider != null && passiveVisual != null && activeVisual != null)
            SetActiveState(false);
    }

    private IEnumerator CycleRoutine()
    {
        while (true)
        {
            SetActiveState(false);
            yield return new WaitForSeconds(passiveDuration);

            SetActiveState(true);
            float elapsed = 0f;
            while (elapsed < activeDuration)
            {
                PulseActiveVisual();
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
    }

    private void PulseActiveVisual()
    {
        if (activeVisual == null || pulseAmount <= 0f || pulseSpeed <= 0f)
            return;

        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        activeVisual.transform.localScale = Vector3.one * pulse;
    }

    private void SetActiveState(bool active)
    {
        isActive = active;
        if (passiveVisual != null)
            passiveVisual.SetActive(!active);
        if (activeVisual != null)
        {
            activeVisual.SetActive(active);
            activeVisual.transform.localScale = Vector3.one;
        }

        if (hazardCollider != null)
            hazardCollider.enabled = active;

        if (active)
            nextDamageTime = Time.time;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void TryDamagePlayer(Collider2D other)
    {
        if (!isActive || other == null || Time.time < nextDamageTime || !IsPlayerCollider(other))
            return;

        ResolvePlayerHealth(other);
        if (playerHealth == null)
            return;

        // PlayerHealth applies defence, updates the shared health session, and triggers hit feedback.
        playerHealth.TakeDamage(Mathf.Max(1, damage), transform.position);
        nextDamageTime = Time.time + Mathf.Max(0.1f, damageInterval);
    }

    private void ResolvePlayerHealth(Collider2D other)
    {
        if (playerHealth != null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>() ??
                player.GetComponentInChildren<PlayerHealth>() ??
                player.GetComponentInParent<PlayerHealth>();
        }

        if (playerHealth == null)
        {
            playerHealth = other.GetComponent<PlayerHealth>() ??
                other.GetComponentInParent<PlayerHealth>() ??
                (other.attachedRigidbody != null
                    ? other.attachedRigidbody.GetComponentInChildren<PlayerHealth>()
                    : null);
        }
    }

    private static bool IsPlayerCollider(Collider2D other)
    {
        return other.CompareTag("Player") ||
            (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) ||
            other.transform.root.CompareTag("Player");
    }
}
