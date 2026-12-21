
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHealthBarController : MonoBehaviour
{
    [Header("Health Bar")]
    [SerializeField] private Image healthFillImage;

    [Header("Health Percentage")]
    [SerializeField] private TextMeshProUGUI healthPercentageText;

    private PlayerHealth playerHealth;
    private float bindRetryTimer;

    private void OnEnable()
    {
        BindPlayerHealth();
        RefreshHealthBar();
    }

    private void Update()
    {
        if (playerHealth != null)
            return;

        bindRetryTimer -= Time.deltaTime;

        if (bindRetryTimer > 0f)
            return;

        bindRetryTimer = 0.5f;
        BindPlayerHealth();
    }

    private void OnDisable()
    {
        if (playerHealth == null)
            return;

        playerHealth.OnHealthChanged -= RefreshHealthBar;
    }

    private void BindPlayerHealth()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
            return;

        PlayerHealth health = player.GetComponent<PlayerHealth>();

        if (health == null)
            return;

        if (playerHealth != null)
            playerHealth.OnHealthChanged -= RefreshHealthBar;

        playerHealth = health;
        playerHealth.OnHealthChanged += RefreshHealthBar;
        RefreshHealthBar();
    }

    private void RefreshHealthBar()
    {
        float healthPercentage = 0f;

        if (playerHealth != null && playerHealth.MaxHealth > 0)
        {
            healthPercentage = Mathf.Clamp01(
                (float)playerHealth.CurrentHealth / playerHealth.MaxHealth);
        }

        if (healthFillImage != null)
            healthFillImage.fillAmount = healthPercentage;

        if (healthPercentageText != null)
        {
            int percentage = Mathf.RoundToInt(
                healthPercentage * 100f
            );

            healthPercentageText.text =
                percentage + "% = " + (playerHealth != null ? playerHealth.CurrentHealth : 0);
        }
    }
}
