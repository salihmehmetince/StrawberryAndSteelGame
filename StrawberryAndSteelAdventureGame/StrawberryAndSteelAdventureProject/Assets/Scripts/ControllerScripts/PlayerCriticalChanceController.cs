using TMPro;
using UnityEngine;

public class PlayerCriticalChanceController : MonoBehaviour
{
    [Header("Critical Chance")]
    [SerializeField] private TMP_Text CriticalChanceText;

    private void Start()
    {
        RefreshCriticalChance();
    }

    private void RefreshCriticalChance()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            CriticalChanceText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            CriticalChanceText.text = "0";
            return;
        }

        CriticalChanceText.text =
            stats.CriticalChance.ToString("0.##");
    }
}