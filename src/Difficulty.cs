using RWCustom;

namespace HoldItTogether;

internal static class Difficulty
{
    public static bool IsEasy => ModManager.CoopAvailable && Custom.rainWorld.options.jollyDifficulty == Options.JollyDifficulty.EASY;

    public static bool IsHard => !ModManager.CoopAvailable || Custom.rainWorld.options.jollyDifficulty == Options.JollyDifficulty.HARD;
}
