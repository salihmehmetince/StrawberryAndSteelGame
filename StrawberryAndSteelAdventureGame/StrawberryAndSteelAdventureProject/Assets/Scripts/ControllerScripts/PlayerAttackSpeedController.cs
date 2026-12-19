using TMPro;
using UnityEngine;

public class PlayerAttackSpeedController : MonoBehaviour
{
    [Header("Attack Speed")]
    [SerializeField] private TMP_Text AttackSpeedText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshAttackSpeed();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshAttackSpeed;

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
            characterSession.OnStatsChanged -= RefreshAttackSpeed;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshAttackSpeed;
    }

    private void RefreshAttackSpeed()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            AttackSpeedText.text = "0";
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            AttackSpeedText.text = "0";
            return;
        }

        AttackSpeedText.text =
            stats.AttackSpeed.ToString("0.##");
    }
}