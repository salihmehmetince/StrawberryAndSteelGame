using System;
using UnityEngine;

public class PlayerTransformationController : MonoBehaviour
{
    private const float TransformationStatMultiplier = 2f;

    [Header("References")]
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private HeroActionAudioController actionAudioController;

    private float transformationTimeRemaining;
    private float cooldownTimeRemaining;
    private PlayerCharacterSession characterSession;

    public event Action OnTransformationStarted;
    public event Action OnTransformationEnded;

    public bool IsTransformed { get; private set; }
    public bool IsOnCooldown => cooldownTimeRemaining > 0f;
    public float TransformationTimeRemaining => transformationTimeRemaining;
    public float CooldownTimeRemaining => cooldownTimeRemaining;

    private void Awake()
    {
        if (inputHandler == null)
            inputHandler = GetComponent<PlayerInputHandler>();

        if (actionAudioController == null)
            actionAudioController = GetComponent<HeroActionAudioController>();
    }

    private void Update()
    {
        if (inputHandler != null && inputHandler.ConsumeTransform())
            TryActivateTransformation();

        if (IsTransformed)
        {
            transformationTimeRemaining -= Time.deltaTime;

            if (transformationTimeRemaining <= 0f)
                EndTransformation(true);

            return;
        }

        if (cooldownTimeRemaining > 0f)
        {
            cooldownTimeRemaining = Mathf.Max(
                0f,
                cooldownTimeRemaining - Time.deltaTime
            );
        }
    }

    public bool TryActivateTransformation()
    {
        if (IsTransformed || IsOnCooldown || Time.timeScale <= 0f)
            return false;

        GameBootstrapper bootstrapper = GameBootstrapper.Instance;

        if (bootstrapper == null || bootstrapper.PlayerCharacterSession == null)
            return false;

        PlayerCharacterSession activeSession =
            bootstrapper.PlayerCharacterSession;

        if (activeSession.CharacterStats == null || activeSession.IsDead)
            return false;

        characterSession = activeSession;
        IsTransformed = true;
        transformationTimeRemaining =
            PlayerActionDuration.TransformationDuration;
        cooldownTimeRemaining = 0f;

        characterSession.SetTemporaryStatMultiplier(
            TransformationStatMultiplier
        );

        if (actionAudioController != null)
            actionAudioController.PlayTransitionSound(
                HeroActionState.Transforming
            );

        OnTransformationStarted?.Invoke();
        return true;
    }

    private void EndTransformation(bool startCooldown)
    {
        if (!IsTransformed)
            return;

        IsTransformed = false;
        transformationTimeRemaining = 0f;

        cooldownTimeRemaining = startCooldown
            ? PlayerActionDuration.TransformationCooldown
            : 0f;

        if (characterSession != null)
            characterSession.SetTemporaryStatMultiplier(1f);

        OnTransformationEnded?.Invoke();
        characterSession = null;
    }

    private void OnDisable()
    {
        EndTransformation(true);
    }
}
