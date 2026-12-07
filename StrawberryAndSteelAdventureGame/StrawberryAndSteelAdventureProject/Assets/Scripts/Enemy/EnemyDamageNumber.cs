
using TMPro;
using UnityEngine;

public class EnemyDamageNumber : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text damageText;

    [Header("Animation")]
    [SerializeField] private float duration = 0.8f;
    [SerializeField] private float riseDistance = 45f;

    [Header("Normal Hit")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private float normalFontSize = 28f;

    [Header("Critical Hit")]
    [SerializeField] private Color criticalColor = new Color(1f, 0.25f, 0.05f);
    [SerializeField] private float criticalFontSize = 38f;

    private RectTransform rectTransform;
    private Vector2 startPosition;
    private Color initialColor;
    private float elapsed;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        if (damageText == null)
            damageText = GetComponentInChildren<TMP_Text>();

        if (damageText == null)
        {
            Debug.LogError("EnemyDamageNumber: TMP_Text reference is missing!", this);
            enabled = false;
        }
    }

    public void Initialize(int damage, bool isCritical)
    {
        if (damageText == null)
            return;

        damageText.text = isCritical
            ? damage + "\nKRÝTÝK!"
            : damage.ToString();

        damageText.color = isCritical ? criticalColor : normalColor;
        damageText.fontSize = isCritical ? criticalFontSize : normalFontSize;

        initialColor = damageText.color;
        startPosition = rectTransform.anchoredPosition;
        elapsed = 0f;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(elapsed / duration);

        rectTransform.anchoredPosition =
            startPosition + Vector2.up * (riseDistance * progress);

        Color currentColor = initialColor;
        currentColor.a = 1f - progress;
        damageText.color = currentColor;

        if (progress >= 1f)
            Destroy(gameObject);
    }
}
