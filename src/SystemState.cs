using System.Runtime.CompilerServices;

namespace HoldItTogether;

internal class SystemState
{
    private static readonly ConditionalWeakTable<RainWorldGame, SystemState> _systemsOf = new();

    public Alter EatingAlter { get; set; }

    public bool IsCountingFood { get; set; }

    private int SlugcatQuarters { get; set; }

    private int RotQuarters { get; set; }

    public static SystemState Attach(RainWorldGame game) => _systemsOf.GetValue(game, _ => new SystemState());

    public static SystemState? Of(RainWorldGame game) => _systemsOf.TryGetValue(game, out SystemState system) ? system : null;

    public void AddFood(Alter alter, int quarters)
    {
        if (alter == Alter.Slugcat)
        {
            SlugcatQuarters += quarters;
        }
        else
        {
            RotQuarters += quarters;
        }
    }
}
