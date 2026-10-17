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

    public bool TrySettle(RainWorldGame game, bool malnourished)
    {
        int shift = NextShift(game.StoryCharacter);

        LastSleep = (Stage, MarginOf(game.StoryCharacter));

        if (malnourished)
        {
            return true;
        }

        if (!StepsPastEdge(shift))
        {
            Stage += shift;

            return true;
        }

        return false;
    }

    private int NextShift(SlugcatStats.Name character) => Math.Sign(MarginOf(character));

    private bool StepsPastEdge(int shift) => Stage + shift < 0 || Stage + shift > (IsTransformed ? TransformedStage : MaxStage);

    private static int StepOf(SlugcatStats.Name character) => Math.Max(1, Mathf.RoundToInt(SlugcatStats.SlugcatFoodMeter(character).y / 4f)) * 4;
}
