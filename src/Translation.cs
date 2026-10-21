using RWCustom;

namespace HoldItTogether;

internal static class Translation
{
    public static string Of(string text) => Custom.rainWorld.inGameTranslator.Translate(text);
}
