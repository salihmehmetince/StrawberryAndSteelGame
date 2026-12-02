using TMPro;
using UnityEngine;

public class PlayerAttackSpeedController : MonoBehaviour
{
    [Header("Attack Speed")]
    [SerializeField] private TMP_Text AttackSpeedText;

    private void Start()
    {
        RefreshAttackSpeed();
    }

    private void RefreshAttackSpeed()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            AttackSpeedText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            AttackSpeedText.text = "0";
            return;
        }

        AttackSpeedText.text =
            stats.AttackSpeed.ToString("0.##");
    }
}