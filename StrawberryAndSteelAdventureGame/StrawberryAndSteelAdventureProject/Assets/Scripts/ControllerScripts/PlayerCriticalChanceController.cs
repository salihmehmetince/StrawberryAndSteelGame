using TMPro;
using UnityEngine;

public class PlayerCriticalChanceController : MonoBehaviour
{
    [Header("Critical Chance")]
    [SerializeField] private TMP_Text CriticalChanceText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshCriticalChance();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshCriticalChance;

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
            characterSession.OnStatsChanged -= RefreshCriticalChance;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshCriticalChance;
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