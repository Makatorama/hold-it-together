using System.Globalization;
using UnityEngine;

namespace HoldItTogether;

internal partial class SystemState
{
    private const string SaveKey = "HOLDITTOGETHER<svB>";

    private const string StarvedKey = "HOLDITTOGETHERSTARVED<svB>1";

    public static SystemState? FromSave(SaveState saveState) => Config.HasRot(saveState.saveStateNumber) ? FromSave(EntryOf(saveState), saveState.food) : null;

    public static SystemState? FromSave(string saveText, int food)
    {
        int?[] values = ValuesOf(saveText);

        return StageOf(values) is { } stage ? Read(stage, values, food) : null;
    }

    public static SystemState? FromSave(SavedGame savedGame, int food)
    {
        return savedGame switch
        {
            { State: { } saveState } => FromSave(saveState),
            { Line: { } line } => FromSave(line, food),
            _ => null
        };
    }

    public static SavedGame SavedGameOf(PlayerProgression progression, SlugcatStats.Name slugcat)
    {
        if (!Config.HasRot(slugcat))
        {
            return new(null, null);
        }

        if (progression.currentSaveState is { } current && current.saveStateNumber == slugcat)
        {
            return new(current, null);
        }

        foreach (var line in progression.GetProgLinesFromMemory())
        {
            string[] parts = line.Split(["<progDivB>"], StringSplitOptions.None);

            if (parts.Length == 2 && parts[0] == "SAVE STATE" && BackwardsCompatibilityRemix.ParseSaveNumber(parts[1]) == slugcat)
            {
                return new(null, parts[1]);
            }
        }

        return new(null, null);
    }

    public static void SaveStarved(SaveState saveState, bool malnourished)
    {
        saveState.unrecognizedSaveStrings.Remove(StarvedKey);

        if (malnourished)
        {
            saveState.unrecognizedSaveStrings.Add(StarvedKey);
        }
    }

    public static void LoadStarved(SaveState saveState)
    {
        if (saveState.unrecognizedSaveStrings.Contains(StarvedKey) && Config.HasRot(saveState.saveStateNumber))
        {
            saveState.malnourished = true;
        }
    }

    public static bool IsStarved(SavedGame savedGame)
    {
        return savedGame switch
        {
            { State: { } saveState } => saveState.malnourished,
            { Line: { } line } => line.Contains(StarvedKey),
            _ => false
        };
    }

    public void Save(SaveState saveState)
    {
        saveState.unrecognizedSaveStrings.RemoveAll(line => line.StartsWith(SaveKey, StringComparison.Ordinal));
        saveState.unrecognizedSaveStrings.Add(SaveKey + FormattableString.Invariant($"{Stage},{SlugcatQuarters},{RotQuarters},{_watcherPull},{_dueDreams},{_seenDreams}"));
    }

    private static SystemState Load(RainWorldGame game)
    {
        LastSleep = null;

        SaveState saveState = game.GetStorySession.saveState;
        int?[] values = ValuesOf(EntryOf(saveState));
        SystemState system = Read(StageOf(values), values, saveState.food);

        system.StartPull(game.GetStorySession);

        return system;
    }

    private static SystemState Read(int? stage, int?[] values, int food)
    {
        SystemState system = new();

        if (stage is { } value)
        {
            system.Stage = Mathf.Clamp(value, 0, TransformedStage);
        }

        if (values.Length > 5
            && values[1] is { } slugcatQuarters
            && values[2] is { } rotQuarters
            && values[3] is { } watcherPull
            && values[4] is { } dueDreams
            && values[5] is { } seenDreams)
        {
            system.SlugcatQuarters = Math.Max(0, slugcatQuarters);
            system.RotQuarters = Math.Max(0, rotQuarters);
            system._watcherPull = watcherPull;
            system._dueDreams = dueDreams;
            system._seenDreams = seenDreams;
        }

        system.FitQuarters(food * 4);

        return system;
    }

    private static string EntryOf(SaveState saveState) => saveState.unrecognizedSaveStrings.FirstOrDefault(line => line.StartsWith(SaveKey, StringComparison.Ordinal)) ?? "";

    private static int?[] ValuesOf(string saveText)
    {
        int start = saveText.IndexOf(SaveKey, StringComparison.Ordinal);

        if (start < 0)
        {
            return [];
        }

        start += SaveKey.Length;

        int end = saveText.IndexOf("<svA>", start, StringComparison.Ordinal);

        return saveText.Substring(start, (end < 0 ? saveText.Length : end) - start).Split(',').Select(Parse).ToArray();
    }

    private static int? StageOf(int?[] values) => values.Length > 0 ? values[0] : null;

    private static int? Parse(string value) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : null;

    public readonly struct SavedGame(SaveState? state, string? line)
    {
        public SaveState? State { get; } = state;

        public string? Line { get; } = line;
    }
}
