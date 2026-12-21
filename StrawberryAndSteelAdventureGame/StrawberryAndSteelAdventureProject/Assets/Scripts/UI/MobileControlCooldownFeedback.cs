using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Adds a translucent white radial (circle) cooldown overlay to the mobile
/// on-screen action buttons. The visible area shrinks as the remaining time
/// decreases, so a full circle means "ready" and an empty circle means "used".
/// </summary>
public class MobileControlCooldownFeedback : MonoBehaviour
{
    [Header("Overlay")]
    [SerializeField, Range(0f, 1f)] private float overlayAlpha = 0.35f;
    [SerializeField] private Color overlayColor = Color.white;

    private static Sprite circleSprite;

    private readonly Dictionary<string, Feedback> feedbacks =
        new Dictionary<string, Feedback>();

    private PlayerInput playerInput;
    private PlayerTransformationController transformationController;
    private PlayerSwordAttack swordAttack;
    private PlayerBowAttack bowAttack;
    private PlayerMovement playerMovement;
    private float retryTimer;

    private sealed class Feedback
    {
        public string ActionName;
        public Image Fill;
        public InputAction PressAction;
        public Func<float> GetRemaining;
        public Func<float> GetDuration;

        public float LocalRemaining;
        public float LocalDuration;
        public float LastAmount = -1f;
        public bool LastVisible;

        public void Tick(float deltaTime)
        {
            if (LocalRemaining > 0f)
                LocalRemaining = Mathf.Max(0f, LocalRemaining - deltaTime);

            float remaining = GetRemaining != null ? GetRemaining() : LocalRemaining;
            float duration = GetDuration != null ? GetDuration() : LocalDuration;
            float amount = duration > 0f && remaining > 0f
                ? Mathf.Clamp01(remaining / duration)
                : 0f;

            if (Fill == null)
                return;

            // Writing these every frame dirties the UI canvas and rebuilds
            // its mesh, which is a noticeable hitch on mobile.
            if (Mathf.Abs(amount - LastAmount) > 0.001f)
            {
                Fill.fillAmount = amount;
                LastAmount = amount;
            }

            bool visible = amount > 0.001f;

            if (visible != LastVisible)
            {
                Fill.enabled = visible;
                LastVisible = visible;
            }
        }

        public void StartLocalCooldown(float duration)
        {
            LocalDuration = Mathf.Max(0.01f, duration);
            LocalRemaining = LocalDuration;
        }
    }

    private void Awake()
    {
        EnsureCircleSprite();
        BuildFeedbacks();
        CachePlayerComponents();
        CacheInputActions();
    }

    private void Update()
    {
        // Scene/search lookups are expensive. Retry at a low frequency only
        // while references are missing instead of doing it every frame.
        if (playerInput == null ||
            transformationController == null ||
            swordAttack == null ||
            bowAttack == null ||
            playerMovement == null)
        {
            retryTimer -= Time.deltaTime;

            if (retryTimer <= 0f)
            {
                retryTimer = 0.5f;
                CachePlayerComponents();
                CacheInputActions();
            }
        }

        foreach (Feedback feedback in feedbacks.Values)
        {
            if (feedback.GetRemaining == null &&
                WasActionPressed(feedback.PressAction))
            {
                feedback.StartLocalCooldown(feedback.LocalDuration);
            }

            feedback.Tick(Time.deltaTime);
        }
    }

    private void CacheInputActions()
    {
        if (playerInput == null || playerInput.actions == null)
            return;

        foreach (Feedback feedback in feedbacks.Values)
        {
            if (feedback.PressAction == null)
                feedback.PressAction =
                    playerInput.actions.FindAction(feedback.ActionName, false);
        }
    }

    private void BuildFeedbacks()
    {
        feedbacks.Clear();

        AddFeedback(
            "AttackSwordButton",
            "AttackWithSword",
            () => swordAttack != null ? swordAttack.CooldownRemaining : 0f,
            () => swordAttack != null && swordAttack.CooldownDuration > 0f
                ? swordAttack.CooldownDuration
                : PlayerActionDuration.SwordAttackCooldown);

        AddFeedback(
            "AttackRangedWeaponButton",
            "AttackWithRangedWeapon",
            () => bowAttack != null ? bowAttack.CooldownRemaining : 0f,
            () => bowAttack != null && bowAttack.CooldownDuration > 0f
                ? bowAttack.CooldownDuration
                : PlayerActionDuration.RangedWeaponAttackCooldown);

        AddFeedback(
            "DashButton",
            "Dash",
            () => playerMovement != null
                ? playerMovement.DashCooldownRemaining
                : 0f,
            () => PlayerActionDuration.DashCooldown);

        // The 60s cooldown starts when the 20s transformation ends, not when
        // the button is pressed, so it is read from the controller directly.
        AddFeedback(
            "TransformationButton",
            "Transform",
            () => transformationController != null
                ? transformationController.CooldownTimeRemaining
                : 0f,
            () => PlayerActionDuration.TransformationCooldown);

        AddFeedback(
            "InteractButton",
            "Interact",
            null,
            null,
            PlayerActionDuration.InteractCooldown);

        AddFeedback(
            "DefendButton",
            "Defend",
            null,
            null,
            PlayerActionDuration.DefendCooldown);

        AddFeedback(
            "SpellButton",
            "CastSpell",
            null,
            null,
            PlayerActionDuration.SpellCooldown);
    }

    private void AddFeedback(
        string buttonName,
        string actionName,
        Func<float> getRemaining,
        Func<float> getDuration,
        float localDuration = 0f)
    {
        Transform button = transform.Find(buttonName);

        if (button == null)
        {
            Debug.LogWarning(
                "MobileControlCooldownFeedback: button not found: " + buttonName,
                this);
            return;
        }

        Image fill = CreateOverlay(button, buttonName);

        feedbacks[actionName] = new Feedback
        {
            ActionName = actionName,
            Fill = fill,
            GetRemaining = getRemaining,
            GetDuration = getDuration,
            LocalDuration = localDuration
        };
    }

    private Image CreateOverlay(Transform button, string buttonName)
    {
        string overlayName = "CooldownOverlay";
        Transform existing = button.Find(overlayName);

        if (existing != null)
            return existing.GetComponent<Image>();

        GameObject overlay = new GameObject(overlayName, typeof(RectTransform));
        RectTransform rect = (RectTransform)overlay.transform;
        rect.SetParent(button, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.SetAsLastSibling();

        Image image = overlay.AddComponent<Image>();
        image.sprite = circleSprite;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Radial360;
        image.fillOrigin = (int)Image.Origin360.Top;
        image.fillClockwise = false;
        image.fillAmount = 0f;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;
        image.color = new Color(
            overlayColor.r,
            overlayColor.g,
            overlayColor.b,
            overlayAlpha);

        return image;
    }

    private void CachePlayerComponents()
    {
        GameObject player = null;

        PlayerInputHandler inputHandler =
            FindFirstObjectByType<PlayerInputHandler>();

        if (inputHandler != null)
            player = inputHandler.gameObject;
        else
            player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
            return;

        if (playerInput == null)
            playerInput = player.GetComponent<PlayerInput>();

        if (transformationController == null)
            transformationController =
                player.GetComponentInChildren<PlayerTransformationController>(true);

        if (swordAttack == null)
            swordAttack = player.GetComponentInChildren<PlayerSwordAttack>(true);

        if (bowAttack == null)
            bowAttack = player.GetComponentInChildren<PlayerBowAttack>(true);

        if (playerMovement == null)
            playerMovement = player.GetComponent<PlayerMovement>();
    }

    private static bool WasActionPressed(InputAction action)
    {
        return action != null && action.enabled && action.WasPressedThisFrame();
    }

    private static void EnsureCircleSprite()
    {
        if (circleSprite != null)
            return;

        const int size = 128;
        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        float center = (size - 1) * 0.5f;
        float radius = center;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        circleSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f);
    }
}
