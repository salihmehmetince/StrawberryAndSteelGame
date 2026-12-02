using TMPro;
using UnityEngine;

public class PlayerRangedWeaponDamageController : MonoBehaviour
{
    [Header("Ranged Weapon Damage")]
    [SerializeField] private TMP_Text RangedWeaponDamageText;

    private void Start()
    {
        RefreshRangedWeaponDamage();
    }

    private void RefreshRangedWeaponDamage()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            RangedWeaponDamageText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            RangedWeaponDamageText.text = "0";
            return;
        }

        RangedWeaponDamageText.text =
            stats.RangedAttack.ToString("0.##");
    }
}