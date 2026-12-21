using UnityEngine;

public class HeroActionAudioController : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private HeroActionAudioDefinition audioDefinition;

    [Header("Hero References")]
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerSwordAttack swordAttack;
    [SerializeField] private PlayerBowAttack bowAttack;
    [SerializeField] private PlayerDefence defence;
    [SerializeField] private PlayerHealth health;

    private AudioSource audioSource;
    private HeroActionState currentState = HeroActionState.None;
    private float lastHealth;
    private bool hasHealthSnapshot;

    public HeroActionState CurrentState => currentState;

    private void Awake()
    {
        ResolveReferences();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (health != null)
        {
            lastHealth = health.CurrentHealth;
            hasHealthSnapshot = health.MaxHealth > 0;
            health.OnHealthChanged += HandleHealthChanged;
        }
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnHealthChanged -= HandleHealthChanged;

        hasHealthSnapshot = false;
        currentState = HeroActionState.None;
    }

    private void Update()
    {
        if (health != null && health.MaxHealth > 0 && health.IsDead)
        {
            SetState(HeroActionState.Dead);
            return;
        }

        if (swordAttack != null && swordAttack.IsAttacking)
        {
            SetState(HeroActionState.SwordAttack);
            return;
        }

        if (bowAttack != null && bowAttack.IsAttacking)
        {
            SetState(HeroActionState.BowAttack);
            return;
        }

        if (movement != null && movement.IsDashing)
        {
            SetState(HeroActionState.Dashing);
            return;
        }

        if (defence != null && defence.IsDefending)
        {
            SetState(HeroActionState.Defending);
            return;
        }

        bool isMoving = inputHandler != null &&
                        Mathf.Abs(inputHandler.MoveInput.x) > 0.05f;
        SetState(isMoving ? HeroActionState.Moving : HeroActionState.Idle);
    }

    public void PlayTransitionSound(HeroActionState state)
    {
        PlaySound(state);
    }

    private void SetState(HeroActionState nextState)
    {
        if (nextState == currentState)
            return;

        currentState = nextState;
        PlaySound(nextState);
    }

    private void PlaySound(HeroActionState state)
    {
        if (audioSource == null ||
            audioDefinition == null ||
            !audioDefinition.TryGetSound(state, out AudioClip clip, out float volume))
        {
            return;
        }

        audioSource.PlayOneShot(clip, volume);
    }

    private void HandleHealthChanged()
    {
        if (health == null || health.MaxHealth <= 0)
            return;

        float currentHealth = health.CurrentHealth;

        if (!hasHealthSnapshot)
        {
            lastHealth = currentHealth;
            hasHealthSnapshot = true;
            return;
        }

        if (currentHealth < lastHealth)
        {
            SetState(currentHealth <= 0f
                ? HeroActionState.Dead
                : HeroActionState.Hurt);
        }

        lastHealth = currentHealth;
    }

    private void ResolveReferences()
    {
        if (inputHandler == null)
            inputHandler = GetComponent<PlayerInputHandler>();
        if (movement == null)
            movement = GetComponent<PlayerMovement>();
        if (swordAttack == null)
            swordAttack = GetComponent<PlayerSwordAttack>();
        if (bowAttack == null)
            bowAttack = GetComponent<PlayerBowAttack>();
        if (defence == null)
            defence = GetComponent<PlayerDefence>();
        if (health == null)
            health = GetComponent<PlayerHealth>();
    }
}
