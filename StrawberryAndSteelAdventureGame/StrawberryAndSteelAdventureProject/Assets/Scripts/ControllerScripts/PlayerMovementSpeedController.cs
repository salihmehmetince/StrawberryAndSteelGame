using TMPro;
using UnityEngine;

public class PlayerMovementSpeedController : MonoBehaviour
{
    [Header("Movement Speed")]
    [SerializeField] private TMP_Text MovementSpeedText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshMovementSpeed();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshMovementSpeed;

        characterSession = null;
    }

    private void BindCharacterSession()
    {
        GameBootstrapper bootstrapper = GameBootstrapper.Instance;
        PlayerCharacterSession activeSession = bootstrapper != null
            ? bootstrapper.PlayerCharacterSession
            : null;

        if (characterSession == activeSession)
            return;

        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshMovementSpeed;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshMovementSpeed;
    }

    private void RefreshMovementSpeed()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            MovementSpeedText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            MovementSpeedText.text = "0";
            return;
        }

        MovementSpeedText.text =
            stats.MovementSpeed.ToString("0.##");
    }
}