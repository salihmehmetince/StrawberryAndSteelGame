using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    public Vector2 MoveInput { get; private set; }

    public bool IsDefending { get; private set; }

    private bool jumpPressed;
    private bool attackPressed;
    private bool rangedAttackPressed;
    private bool transformPressed;
    private bool dashPressed;
    private bool interactPressed;
    private float interactPressedAt;
    private bool castSpellPressed;
    private bool pausePressed;

    private bool wasUpPressed;

    private InputAction defendAction;

    private void Awake()
    {
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput != null)
            defendAction = playerInput.actions["Defend"];
    }

    private void Update()
    {
        IsDefending = defendAction?.IsPressed() ?? false;
    }

    // WASD, yön tuþlarý ve gamepad sol analog küpü.
    public void OnMove(InputValue value)
    {
        MoveInput = value.Get<Vector2>();

        // Yukarý yönüne ilk basýþ zýplama isteði oluþturur.
        bool isUpPressed = MoveInput.y > 0.5f;

        if (isUpPressed && !wasUpPressed)
            jumpPressed = true;

        wasUpPressed = isUpPressed;
    }

    // Yakýn dýþý saldýrý: Sol fare tuþu / Gamepad West.
    public void OnAttackWithSword(InputValue value)
    {
        if (value.isPressed)
            attackPressed = true;
    }

    // Eski Attack aksiyonuyla uyumluluk.
    public void OnAttack(InputValue value)
    {
        if (value.isPressed)
            attackPressed = true;
    }

    // Uzak saldýrý: R / Gamepad Right Shoulder.
    public void OnAttackWithRangedWeapon(InputValue value)
    {
        if (value.isPressed)
            rangedAttackPressed = true;
    }

    // Transform action: one press activates the temporary special form.
    public void OnTransform(InputValue value)
    {
        if (value.isPressed)
            transformPressed = true;
    }

    // F / Gamepad East.
    public void OnDefend(InputValue value)
    {
        // IsDefending is driven by Update() via defendAction.IsPressed()
        // to reliably handle hold state without depending on callback phase.
    }

    // Shift / Gamepad South.
    public void OnDash(InputValue value)
    {
        if (value.isPressed)
            dashPressed = true;
    }

    // E / Gamepad North.
    public void OnInteract(InputValue value)
    {
        if (value.isPressed)
        {
            interactPressed = true;
            interactPressedAt = Time.time;
        }
    }

    // Tek aktif büyü: T / Gamepad Left Shoulder.
    public void OnCastSpell(InputValue value)
    {
        if (value.isPressed)
            castSpellPressed = true;
    }

    // Escape / Gamepad Start.
    public void OnPause(InputValue value)
    {
        if (value.isPressed)
            pausePressed = true;
    }

    public bool ConsumeJump()
    {
        bool pressed = jumpPressed;
        jumpPressed = false;
        return pressed;
    }

    public bool ConsumeAttack()
    {
        bool pressed = attackPressed;
        attackPressed = false;
        return pressed;
    }

    public bool ConsumeRangedAttack()
    {
        bool pressed = rangedAttackPressed;
        rangedAttackPressed = false;
        return pressed;
    }

    public bool ConsumeTransform()
    {
        bool pressed = transformPressed;
        transformPressed = false;
        return pressed;
    }

    public bool ConsumeDash()
    {
        bool pressed = dashPressed;
        dashPressed = false;
        return pressed;
    }

    public bool ConsumeInteract()
    {
        if (!interactPressed)
            return false;

        interactPressed = false;

        // A press is only valid for a short window. Otherwise a press made at
        // the level start would stay latched and trigger the exit portal on
        // first contact much later.
        return Time.time - interactPressedAt <=
            PlayerActionDuration.InteractCooldown;
    }

    public bool ConsumeCastSpell()
    {
        bool pressed = castSpellPressed;
        castSpellPressed = false;
        return pressed;
    }

    public bool ConsumePause()
    {
        bool pressed = pausePressed;
        pausePressed = false;
        return pressed;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            ResetInputs();
    }

    private void OnDisable()
    {
        ResetInputs();
    }

    private void ResetInputs()
    {
        MoveInput = Vector2.zero;
        IsDefending = false;

        jumpPressed = false;
        attackPressed = false;
        rangedAttackPressed = false;
        transformPressed = false;
        dashPressed = false;
        interactPressed = false;
        interactPressedAt = 0f;
        castSpellPressed = false;
        pausePressed = false;

        wasUpPressed = false;
    }
}
