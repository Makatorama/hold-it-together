using Menu.Remix.MixedUI;
using UnityEngine;

namespace HoldItTogether;

internal class RemixMenu : OptionInterface
{
    private const float CanvasSize = 600f;

    private const float Padding = 30f;

    public static readonly RemixMenu Instance = new();

    private RemixMenu() => Config.Bind(this);

    public override void Initialize()
    {
        base.Initialize();

        OpTab tab = new(this);

        Tabs = [tab];

        tab.AddItems(
            new OpLabel(new Vector2(Padding, 560f), new Vector2(120f, 30f), Translation.Of("Hallucination volume"), FLabelAlignment.Left),
            new OpFloatSlider(Config.HallucinationVolume, new Vector2(Padding + 120f, 560f), (int)(CanvasSize - Padding * 2 - 120f), 2) { description = Translation.Of("Changes the volume of the hallucination") }
        );
    }
}
