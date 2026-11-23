using UnityEngine;

namespace HoldItTogether;

internal partial class SystemState
{
    public static (int Stage, float Margin)? LastSleep { get; private set; }

    public int NextShift(SlugcatStats.Name character)
    {
        int shift = Config.StageLock.Value ? 0 : Math.Sign(MarginOf(character));

        if (Config.NoSleepDeath.Value && StepsPastEdge(shift))
        {
            shift = 0;
        }

        return shift;
    }

    public bool StepsPastEdge(int shift) => Stage + shift < 0 || Stage + shift > (IsTransformed ? TransformedStage : MaxStage);

    public float MarginOf(SlugcatStats.Name character)
    {
        int threshold = (Stage * 2 - MaxStage) * StepOf(character) / 2;
        float towardMiddle = IsSlugcatSide(Stage) ? 0.5f : -0.5f;

        return RotQuarters - SlugcatQuarters + (_isReinforced ? 0 : _watcherPull + _hunterPull) - threshold + towardMiddle;
    }

    public bool TrySettle(RainWorldGame game, bool malnourished)
    {
        int shift = NextShift(game.StoryCharacter);
        bool consumesReinforcement = ShouldConsumeReinforcement(game, malnourished);

        LastSleep = (Stage, MarginOf(game.StoryCharacter));
        _watcherPull = 0;

        if (consumesReinforcement)
        {
            game.GetStorySession.saveState.deathPersistentSaveData.reinforcedKarma = false;
            game.cameras[0].hud?.karmaMeter.UpdateGraphic();
        }

        if (malnourished)
        {
            return true;
        }

        if (!StepsPastEdge(shift))
        {
            Stage += shift;

            if (Stage is 0 or >= MaxStage)
            {
                MarkDreamDue(Stage == 0 ? Dream.Stars : Dream.RotWorms);
            }

            return true;
        }

        if (consumesReinforcement)
        {
            MarkDreamDue(Dream.Can);

            return true;
        }

        return false;
    }

    public bool ShouldConsumeReinforcement(RainWorldGame game, bool malnourished) => game.GetStorySession.saveState.deathPersistentSaveData.reinforcedKarma && (malnourished || StepsPastEdge(NextShift(game.StoryCharacter)));

    private static int StepOf(SlugcatStats.Name character) => Math.Max(1, Mathf.RoundToInt(SlugcatStats.SlugcatFoodMeter(character).y / 4f)) * 4;
}
