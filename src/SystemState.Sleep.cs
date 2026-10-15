using UnityEngine;

namespace HoldItTogether;

internal partial class SystemState
{
    public void Settle(RainWorldGame game, bool malnourished)
    {
        if (!malnourished)
        {
            Stage = Mathf.Clamp(Stage + NextShift(game.StoryCharacter), 0, IsTransformed ? TransformedStage : MaxStage);
        }
    }

    private int NextShift(SlugcatStats.Name character) => Math.Sign(MarginOf(character));

    private float MarginOf(SlugcatStats.Name character)
    {
        int threshold = (Stage * 2 - MaxStage) * StepOf(character) / 2;
        float towardMiddle = IsSlugcatSide(Stage) ? 0.5f : -0.5f;

        return RotQuarters - SlugcatQuarters - threshold + towardMiddle;
    }

    private static int StepOf(SlugcatStats.Name character) => Math.Max(1, Mathf.RoundToInt(SlugcatStats.SlugcatFoodMeter(character).y / 4f)) * 4;
}
