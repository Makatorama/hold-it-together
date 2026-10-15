using System.Globalization;
using UnityEngine;

namespace HoldItTogether;

internal partial class SystemState
{
    private const string SaveKey = "HOLDITTOGETHER<svB>";

    public void Save(SaveState saveState)
    {
        saveState.unrecognizedSaveStrings.RemoveAll(line => line.StartsWith(SaveKey, StringComparison.Ordinal));
        saveState.unrecognizedSaveStrings.Add(SaveKey + Stage.ToString(CultureInfo.InvariantCulture));
    }

    private static SystemState Load(RainWorldGame game)
    {
        SystemState system = new();
        string? entry = game.GetStorySession.saveState.unrecognizedSaveStrings.FirstOrDefault(line => line.StartsWith(SaveKey, StringComparison.Ordinal));

        if (entry != null && int.TryParse(entry.Substring(SaveKey.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int stage))
        {
            system.Stage = Mathf.Clamp(stage, 0, TransformedStage);
        }

        return system;
    }
}
