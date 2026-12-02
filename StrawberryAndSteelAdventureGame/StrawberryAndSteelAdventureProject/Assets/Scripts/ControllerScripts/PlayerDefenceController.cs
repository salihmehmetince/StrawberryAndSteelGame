using TMPro;
using UnityEngine;

public class PlayerDefenceController : MonoBehaviour
{
    [Header("Defence")]
    [SerializeField] private TMP_Text DefenceText;

    private void Start()
    {
        RefreshDefence();
    }

    private void RefreshDefence()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            DefenceText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            DefenceText.text = "0";
            return;
        }

        DefenceText.text = stats.Defense.ToString("0.##");
    }
}