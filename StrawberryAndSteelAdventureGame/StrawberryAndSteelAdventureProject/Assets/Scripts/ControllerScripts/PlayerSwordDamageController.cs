
using TMPro;
using UnityEngine;

public class PlayerSwordDamageController : MonoBehaviour
{
    [Header("Sword Damage")]
    [SerializeField] private TMP_Text SwordDamageBarText;

    private void Start()
    {
        RefreshSwordDamage();
    }

    private void RefreshSwordDamage()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            SwordDamageBarText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            SwordDamageBarText.text = "0";
            return;
        }

        SwordDamageBarText.text = stats.Attack.ToString("0.##");
    }
}
