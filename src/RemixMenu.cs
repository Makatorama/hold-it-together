using Menu.Remix.MixedUI;
using UnityEngine;

namespace HoldItTogether;

internal class RemixMenu : OptionInterface
{
    private const float CanvasSize = 600f;

    private const float Padding = 30f;

    private const float Spacing = 30f;

    public static readonly RemixMenu Instance = new();

    private RemixMenu() => Config.Bind(this);

    public override void Initialize()
    {
        base.Initialize();

        OpTab tab = new(this);

        Tabs = [tab];

        string colorDescription = Translation.Of("Uses custom colors for the rot");

        tab.AddItems(
            new OpLabel(new Vector2(Padding, 560f), new Vector2(120f, 30f), Translation.Of("Hallucination volume"), FLabelAlignment.Left),
            new OpFloatSlider(Config.HallucinationVolume, new Vector2(Padding + 120f, 560f), (int)(CanvasSize - Padding * 2 - 120f), 2) { description = Translation.Of("Changes the volume of the hallucination") },
            new OpCheckBox(Config.CustomRotColors, new Vector2(Padding, 525f)) { description = colorDescription },
            new OpLabel(new Vector2(Padding + Spacing, 525f), new Vector2(CanvasSize - Padding * 2 - Spacing, 24f), Translation.Of("Custom rot colors"), FLabelAlignment.Left) { description = colorDescription },
            new OpLabel(new Vector2(Padding, 490f), new Vector2(150f, 24f), Translation.Of("Rot body"), FLabelAlignment.Left) { description = Translation.Of("Colors the rot's body") },
            new OpColorPicker(Config.RotBodyColor, new Vector2(Padding, 335f)),
            new OpLabel(new Vector2(Padding + Spacing + 150f, 490f), new Vector2(150f, 24f), Translation.Of("Rot eyes"), FLabelAlignment.Left) { description = Translation.Of("Colors the rot's eyes") },
            new OpColorPicker(Config.RotEyeColor, new Vector2(Padding + Spacing + 150f, 335f))
        );
    }
}
