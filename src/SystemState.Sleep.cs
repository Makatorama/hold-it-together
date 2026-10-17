using UnityEngine;

namespace HoldItTogether;

internal partial class SystemState
{
    public static (int Stage, float Margin)? LastSleep { get; private set; }

    public float MarginOf(SlugcatStats.Name character)
    {
        int threshold = (Stage * 2 - MaxStage) * StepOf(character) / 2;
        float towardMiddle = IsSlugcatSide(Stage) ? 0.5f : -0.5f;

        return RotQuarters - SlugcatQuarters - threshold + towardMiddle;
    }

    public void Settle(RainWorldGame game, bool malnourished)
    {
        LastSleep = (Stage, MarginOf(game.StoryCharacter));

        if (!malnourished)
        {
            Stage = Mathf.Clamp(Stage + NextShift(game.StoryCharacter), 0, IsTransformed ? TransformedStage : MaxStage);
        }
    }

    private int NextShift(SlugcatStats.Name character) => Math.Sign(MarginOf(character));

    private static int StepOf(SlugcatStats.Name character) => Math.Max(1, Mathf.RoundToInt(SlugcatStats.SlugcatFoodMeter(character).y / 4f)) * 4;
}
