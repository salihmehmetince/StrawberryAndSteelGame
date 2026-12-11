
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerHealthBarControllerTest : MonoBehaviour
{
    [Header("Health Bar")]
    [SerializeField] private Image healthFillImage;

    [Header("Health Percentage")]
    [SerializeField] private TextMeshProUGUI healthPercentageText;

    [Header("Temporary Test")]
    [SerializeField] private KeyCode testDamageKey = KeyCode.H;
    [SerializeField] private int testDamageAmount = 10;

    private PlayerHealth playerHealth;

    private void OnEnable()
    {
        BindPlayerHealth();
        RefreshHealthBar();
    }

    private void Update()
    {
        if (playerHealth == null)
            BindPlayerHealth();

        if (playerHealth == null)
            return;

        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            playerHealth.TakeDamage(testDamageAmount);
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

        playerHealth = health;
        playerHealth.OnHealthChanged += RefreshHealthBar;
    }

    private void RefreshHealthBar()
    {
        float healthPercentage = 0f;

        if (playerHealth != null && playerHealth.MaxHealth > 0)
        {
            healthPercentage = Mathf.Clamp01(
                (float)playerHealth.CurrentHealth /
                playerHealth.MaxHealth
            );
        }

        if (healthFillImage != null)
            healthFillImage.fillAmount = healthPercentage;

        if (healthPercentageText != null)
        {
            int percentage = Mathf.RoundToInt(
                healthPercentage * 100f
            );

            healthPercentageText.text = percentage + "%";
        }
    }
}
