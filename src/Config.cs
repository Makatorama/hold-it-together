namespace HoldItTogether;

internal static class Config
{
    public static Configurable<float> HallucinationVolume = null!;

    public static void Bind(OptionInterface oi)
    {
        HallucinationVolume = oi.config.Bind("HallucinationVolume", 0.3f, new ConfigAcceptableRange<float>(0f, 1f));
    }
}
