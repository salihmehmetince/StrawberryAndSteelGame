public class PlayerCharacterLevelProgressionService
{
    private readonly GameSession gameSession;
    private readonly PlayerCharacterSession characterSession;
    private readonly CharacterLevelDefinitionService levelDefinitionService;
    private readonly PlayerCharacterLevelStatsService levelStatsService;

    public PlayerCharacterLevelProgressionService(
        GameSession gameSession,
        PlayerCharacterSession characterSession,
        CharacterLevelDefinitionService levelDefinitionService,
        PlayerCharacterLevelStatsService levelStatsService)
    {
        this.gameSession = gameSession;
        this.characterSession = characterSession;
        this.levelDefinitionService = levelDefinitionService;
        this.levelStatsService = levelStatsService;

        characterSession.OnStatsChanged += SynchronizeLevelProgress;
    }

    public void Dispose()
    {
        characterSession.OnStatsChanged -= SynchronizeLevelProgress;
    }

    private void SynchronizeLevelProgress()
    {
        if (!characterSession.IsXPInitialized ||
            !gameSession.HasActivePlayer)
        {
            return;
        }

        CharacterLevelDefinition currentDefinition =
            levelDefinitionService.GetDefinitionByTotalXP(
                characterSession.CurrentXP
            );

        if (currentDefinition == null)
            return;

        CharacterLevelDefinition nextDefinition =
            levelDefinitionService.GetDefinitionByLevel(
                currentDefinition.Level + 1
            );

        long currentLevelStartXP = currentDefinition.RequiredTotalXP;
        long nextLevelRequiredXP = nextDefinition != null
            ? nextDefinition.RequiredTotalXP
            : 0;

        bool levelChanged =
            characterSession.CharacterStats == null ||
            characterSession.CharacterStats.Level != currentDefinition.Level;

        bool progressBoundaryChanged =
            characterSession.CurrentLevelStartXP != currentLevelStartXP ||
            characterSession.NextLevelRequiredXP != nextLevelRequiredXP;

        if (!levelChanged && !progressBoundaryChanged)
            return;

        PlayerCharacterLevelStats levelStats =
            levelStatsService.GetBaseLevelStats(
                gameSession.CurrentPlayerId,
                characterSession.CurrentXP
            );

        if (levelStats == null)
            return;

        characterSession.ApplyLevelProgress(
            currentLevelStartXP,
            nextLevelRequiredXP,
            levelStats
        );
    }
}
