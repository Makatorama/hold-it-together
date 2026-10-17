using System.Runtime.CompilerServices;

namespace HoldItTogether;

internal static class BodyStats
{
    private static readonly ConditionalWeakTable<SlugcatStats, Baseline> _baselineOf = new();

    public static bool IsWeakAt(int stage) => !SystemState.IsCoFronting(stage) && !Difficulty.IsEasy;

    public static void Apply(Player body, int stage)
    {
        SlugcatStats stats = body.slugcatStats;
        Baseline baseline = BaselineOf(stats);
        bool isWeak = IsWeakAt(stage);

        if (baseline.IsWeak == isWeak)
        {
            return;
        }

        baseline.IsWeak = isWeak;

        if (isWeak)
        {
            stats.throwingSkill = baseline.Weak.throwingSkill;
            stats.runspeedFac = baseline.Weak.runspeedFac * 0.875f;
            stats.poleClimbSpeedFac = baseline.Weak.poleClimbSpeedFac * 0.8f;
            stats.corridorClimbSpeedFac = baseline.Weak.corridorClimbSpeedFac * 0.86f;
        }
        else
        {
            stats.throwingSkill = baseline.ThrowingSkill;
            stats.runspeedFac = baseline.RunSpeed;
            stats.poleClimbSpeedFac = baseline.PoleClimbSpeed;
            stats.corridorClimbSpeedFac = baseline.CorridorClimbSpeed;
        }

        body.initRunSpeedFac = stats.runspeedFac;
    }

    private static Baseline BaselineOf(SlugcatStats stats) => _baselineOf.GetValue(stats, original => new Baseline(original));

    private class Baseline(SlugcatStats original)
    {
        public int ThrowingSkill { get; } = original.throwingSkill;

        public float RunSpeed { get; } = original.runspeedFac;

        public float PoleClimbSpeed { get; } = original.poleClimbSpeedFac;

        public float CorridorClimbSpeed { get; } = original.corridorClimbSpeedFac;

        public SlugcatStats Weak { get; } = new(original.name, true);

        public bool? IsWeak { get; set; }
    }
}
