namespace HoldItTogether;

internal partial class SystemState
{
    private const string EndedKey = "HOLDITTOGETHERENDING<dpB>";

    public bool IsMalnourished { get; set; }

    public bool IsFading => Stage is 0 or >= MaxStage || IsMalnourished;

    public static bool IsEnded(SaveState saveState) => saveState.deathPersistentSaveData.unrecognizedSaveStrings.Any(IsEndedSection);

    public static bool IsEnded(PlayerProgression progression, SlugcatStats.Name slugcat) => IsEnded(SavedGameOf(progression, slugcat));

    public static bool IsEnded(SavedGame savedGame)
    {
        return savedGame switch
        {
            { State: { } saveState } => IsEnded(saveState),
            { Line: { } line } => line.Contains(EndedKey),
            _ => false
        };
    }

    public static bool HasPermanentDeath(RainWorldGame game) => Difficulty.IsHard && !game.rainWorld.ExpeditionMode;

    public static void MarkEnded(SaveState saveState)
    {
        List<string> sections = saveState.deathPersistentSaveData.unrecognizedSaveStrings;

        sections.RemoveAll(IsEndedSection);
        sections.Add(EndedKey);
    }

    public static void End(RainWorldGame game)
    {
        StoryGameSession session = game.GetStorySession;
        int count = ModManager.CoopAvailable ? game.Players.Count : 1;

        game.manager.musicPlayer?.FadeOutAllSongs(20f);
        MarkEnded(session.saveState);

        for (int i = 0; i < count; ++i)
        {
            if (game.Players[i].realizedCreature is Player player)
            {
                session.saveState.AppendCycleToStatistics(player, session, true, i);
            }
        }

        game.manager.rainWorld.progression.SaveWorldStateAndProgression(false);
        game.manager.RequestMainProcessSwitch(ProcessManager.ProcessID.Statistics, 10f);
    }

    private static bool IsEndedSection(string section) => section.StartsWith(EndedKey, StringComparison.Ordinal);
}
