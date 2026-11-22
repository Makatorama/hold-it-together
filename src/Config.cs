using UnityEngine;

namespace HoldItTogether;

internal static class Config
{
    public static Configurable<float> HallucinationVolume = null!;

    public static Configurable<bool> CustomRotColors = null!;

    public static Configurable<Color> RotBodyColor = null!;

    public static Configurable<Color> RotEyeColor = null!;

    public static Color? CustomRotBodyColor => CustomRotColors.Value ? RotBodyColor.Value : null;

    public static Color? CustomRotEyeColor => CustomRotColors.Value ? RotEyeColor.Value : null;

    public static void Bind(OptionInterface oi)
    {
        HallucinationVolume = oi.config.Bind("HallucinationVolume", 0.3f, new ConfigAcceptableRange<float>(0f, 1f));
        CustomRotColors = oi.config.Bind("CustomRotColors", false);
        RotBodyColor = oi.config.Bind("RotBodyColor", new Color(0f, 0f, 0f));
        RotEyeColor = oi.config.Bind("RotEyeColor", new Color(0f, 0f, 1f));
    }
}
