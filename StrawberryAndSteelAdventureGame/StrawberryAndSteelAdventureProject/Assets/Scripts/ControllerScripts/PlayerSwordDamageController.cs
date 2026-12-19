
using TMPro;
using UnityEngine;

public class PlayerSwordDamageController : MonoBehaviour
{
    [Header("Sword Damage")]
    [SerializeField] private TMP_Text SwordDamageBarText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshSwordDamage();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshSwordDamage;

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
            characterSession.OnStatsChanged -= RefreshSwordDamage;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshSwordDamage;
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
