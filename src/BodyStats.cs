using System.Runtime.CompilerServices;

namespace HoldItTogether;

internal static class BodyStats
{
    private static readonly ConditionalWeakTable<SlugcatStats, Baseline> _baselineOf = new();

    public static void Apply(Player body, int stage)
    {
        SlugcatStats stats = body.slugcatStats;
        Baseline baseline = BaselineOf(stats);

        if (baseline.Stage == stage)
        {
            return;
        }

        baseline.Stage = stage;

        if (SystemState.IsCoFronting(stage))
        {
            stats.throwingSkill = baseline.ThrowingSkill;
            stats.runspeedFac = baseline.RunSpeed;
            stats.poleClimbSpeedFac = baseline.PoleClimbSpeed;
            stats.corridorClimbSpeedFac = baseline.CorridorClimbSpeed;
        }
        else
        {
            stats.throwingSkill = baseline.Weak.throwingSkill;
            stats.runspeedFac = baseline.Weak.runspeedFac * 0.875f;
            stats.poleClimbSpeedFac = baseline.Weak.poleClimbSpeedFac * 0.8f;
            stats.corridorClimbSpeedFac = baseline.Weak.corridorClimbSpeedFac * 0.86f;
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

        public int Stage { get; set; } = -1;
    }
}
