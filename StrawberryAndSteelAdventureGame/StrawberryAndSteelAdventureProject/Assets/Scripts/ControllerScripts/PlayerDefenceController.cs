using TMPro;
using UnityEngine;

public class PlayerDefenceController : MonoBehaviour
{
    [Header("Defence")]
    [SerializeField] private TMP_Text DefenceText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshDefence();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshDefence;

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
            characterSession.OnStatsChanged -= RefreshDefence;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshDefence;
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