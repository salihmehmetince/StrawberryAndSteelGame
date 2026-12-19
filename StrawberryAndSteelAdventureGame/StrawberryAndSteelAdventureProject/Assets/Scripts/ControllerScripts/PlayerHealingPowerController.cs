using TMPro;
using UnityEngine;

public class PlayerHealingPowerController : MonoBehaviour
{
    [Header("Healing Power")]
    [SerializeField] private TMP_Text HealingPowerText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshHealingPower();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshHealingPower;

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
            characterSession.OnStatsChanged -= RefreshHealingPower;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshHealingPower;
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