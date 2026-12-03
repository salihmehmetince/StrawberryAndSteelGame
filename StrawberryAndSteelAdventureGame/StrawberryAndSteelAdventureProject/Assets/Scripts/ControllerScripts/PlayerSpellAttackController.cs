using TMPro;
using UnityEngine;

public class PlayerSpellAttackController : MonoBehaviour
{
    [Header("Spell Attack")]
    [SerializeField] private TMP_Text SpellAttackText;

    private void Start()
    {
        RefreshSpellAttack();
    }

    private void RefreshSpellAttack()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            SpellAttackText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            SpellAttackText.text = "0";
            return;
        }

        SpellAttackText.text =
            stats.SpellAttack.ToString("0.##");
    }
}