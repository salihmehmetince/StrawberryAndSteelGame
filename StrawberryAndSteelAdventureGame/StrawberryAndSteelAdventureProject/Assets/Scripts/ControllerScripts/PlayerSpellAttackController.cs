using TMPro;
using UnityEngine;

public class PlayerSpellAttackController : MonoBehaviour
{
    [Header("Spell Attack")]
    [SerializeField] private TMP_Text SpellAttackText;

    private PlayerCharacterSession characterSession;

    private void OnEnable()
    {
        BindCharacterSession();
        RefreshSpellAttack();
    }

    private void OnDisable()
    {
        if (characterSession != null)
            characterSession.OnStatsChanged -= RefreshSpellAttack;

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
            characterSession.OnStatsChanged -= RefreshSpellAttack;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += RefreshSpellAttack;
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