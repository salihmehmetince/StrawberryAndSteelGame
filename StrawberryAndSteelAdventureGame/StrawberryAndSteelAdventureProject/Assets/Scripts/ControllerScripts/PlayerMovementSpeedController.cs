using TMPro;
using UnityEngine;

public class PlayerMovementSpeedController : MonoBehaviour
{
    [Header("Movement Speed")]
    [SerializeField] private TMP_Text MovementSpeedText;

    private void Start()
    {
        RefreshMovementSpeed();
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