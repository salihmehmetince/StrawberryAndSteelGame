using TMPro;
using UnityEngine;

public class PlayerRangedWeaponDamageController : MonoBehaviour
{
    [Header("Ranged Weapon Damage")]
    [SerializeField] private TMP_Text RangedWeaponDamageText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshRangedWeaponDamage();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshRangedWeaponDamage;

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
            characterSession.OnStatsChanged -= RefreshRangedWeaponDamage;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshRangedWeaponDamage;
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