using TMPro;
using UnityEngine;

public class PlayerHealingPowerController : MonoBehaviour
{
    [Header("Healing Power")]
    [SerializeField] private TMP_Text HealingPowerText;

    private void Start()
    {
        RefreshHealingPower();
    }

    private void RefreshHealingPower()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            HealingPowerText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            HealingPowerText.text = "0";
            return;
        }

        HealingPowerText.text =
            stats.HealingPower.ToString("0.##");
    }
}