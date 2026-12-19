using TMPro;
using UnityEngine;

public class PlayerCriticalDamageController : MonoBehaviour
{
    [Header("Critical Damage")]
    [SerializeField] private TMP_Text CriticalDamageText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshCriticalDamage();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshCriticalDamage;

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
            characterSession.OnStatsChanged -= RefreshCriticalDamage;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshCriticalDamage;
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