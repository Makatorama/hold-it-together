using System.Globalization;
using UnityEngine;

namespace HoldItTogether;

internal partial class SystemState
{
    private const string SaveKey = "HOLDITTOGETHER<svB>";

    public void Save(SaveState saveState)
    {
        saveState.unrecognizedSaveStrings.RemoveAll(line => line.StartsWith(SaveKey, StringComparison.Ordinal));
        saveState.unrecognizedSaveStrings.Add(SaveKey + FormattableString.Invariant($"{Stage},{SlugcatQuarters},{RotQuarters}"));
    }

    private static SystemState Load(RainWorldGame game)
    {
        SystemState system = new();
        SaveState saveState = game.GetStorySession.saveState;
        int?[] values = saveState.unrecognizedSaveStrings.FirstOrDefault(line => line.StartsWith(SaveKey, StringComparison.Ordinal))?.Substring(SaveKey.Length).Split(',').Select(Parse).ToArray() ?? [];

        if (values.Length > 0 && values[0] is { } stage)
        {
            system.Stage = Mathf.Clamp(stage, 0, TransformedStage);
        }

        if (values.Length > 2
            && values[1] is { } slugcatQuarters
            && values[2] is { } rotQuarters)
        {
            system.SlugcatQuarters = Math.Max(0, slugcatQuarters);
            system.RotQuarters = Math.Max(0, rotQuarters);
        }

        system.FitQuarters(saveState.food * 4);

        return system;
    }

    private static int? Parse(string value) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : null;
}
