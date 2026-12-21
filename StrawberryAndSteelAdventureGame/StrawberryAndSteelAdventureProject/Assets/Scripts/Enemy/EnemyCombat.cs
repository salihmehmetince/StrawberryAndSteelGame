
using UnityEngine;

public class EnemyCombat : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyDefinition enemyDefinition;

    private PlayerHealth playerHealth;

    public void SetPlayerHealth(PlayerHealth health)
    {
        playerHealth = health;
    }

    public void Attack()
    {
        if (enemyDefinition == null)
        {
            Debug.LogError("EnemyCombat: EnemyDefinition is not assigned!", this);
            return;
        }

        ResolvePlayerHealth();

        if (playerHealth == null || playerHealth.IsDead)
            return;

        playerHealth.TakeDamage(enemyDefinition.AttackDamage, transform.position);
    }

    public void SpecialAttack(int damage)
    {
        ResolvePlayerHealth();

        if (playerHealth == null || playerHealth.IsDead || damage <= 0)
            return;

        playerHealth.TakeDamage(damage, transform.position);
    }

    private void ResolvePlayerHealth()
    {
        if (playerHealth != null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
            if (playerHealth == null)
                playerHealth = player.GetComponentInChildren<PlayerHealth>();
            if (playerHealth == null)
                playerHealth = player.GetComponentInParent<PlayerHealth>();
        }
    }
}
