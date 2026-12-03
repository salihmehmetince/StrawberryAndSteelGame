using TMPro;
using UnityEngine;

public class PlayerCriticalDamageController : MonoBehaviour
{
    [Header("Critical Damage")]
    [SerializeField] private TMP_Text CriticalDamageText;

    private void Start()
    {
        RefreshCriticalDamage();
    }

    private void RefreshCriticalDamage()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            CriticalDamageText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            CriticalDamageText.text = "0";
            return;
        }

        CriticalDamageText.text =
            stats.CriticalDamage.ToString("0.##");
    }
}