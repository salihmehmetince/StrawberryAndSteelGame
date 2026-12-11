
using UnityEngine;

[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerDefence : MonoBehaviour
{
    private static readonly int IsDefendHash = Animator.StringToHash("IsDefend");

    [Header("References")]
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private Animator animator;

    public bool IsDefending => inputHandler != null && inputHandler.IsDefending;

    private void Awake()
    {
        if (inputHandler == null)
            inputHandler = GetComponent<PlayerInputHandler>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (inputHandler == null || animator == null)
            return;

        animator.SetBool(IsDefendHash, inputHandler.IsDefending);
    }

    public int CalculateIncomingDamage(int incomingDamage)
    {
        incomingDamage = Mathf.Max(0, incomingDamage);

        if (incomingDamage == 0)
            return 0;

        float defense = GetEquippedBodyArmorDefense();

        if (IsDefending)
            defense += GetEquippedShieldDefense();

        return Mathf.Max(0, Mathf.RoundToInt(incomingDamage - defense));
    }

    private float GetEquippedBodyArmorDefense()
    {
        GameBootstrapper bootstrapper = GameBootstrapper.Instance;

        if (bootstrapper == null || bootstrapper.GameSession == null ||
            bootstrapper.PlayerCharacterLevelStatsService == null)
            return 0f;

        int playerId = bootstrapper.GameSession.CurrentPlayerId;

        return bootstrapper.PlayerCharacterLevelStatsService
            .GetEquippedBodyArmorDefense(playerId);
    }

    private float GetEquippedShieldDefense()
    {
        GameBootstrapper bootstrapper = GameBootstrapper.Instance;

        if (bootstrapper == null || bootstrapper.GameSession == null ||
            bootstrapper.PlayerCharacterLevelStatsService == null)
            return 0f;

        int playerId = bootstrapper.GameSession.CurrentPlayerId;

        return bootstrapper.PlayerCharacterLevelStatsService
            .GetEquippedShieldDefense(playerId);
    }

    private void OnDisable()
    {
        if (animator != null)
            animator.SetBool(IsDefendHash, false);
    }
}
