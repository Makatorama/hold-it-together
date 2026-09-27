namespace HoldItTogether;

internal static class FoodHooks
{
    public static void Apply()
    {
        On.Player.AddQuarterFood += On_Player_AddQuarterFood;
        On.Player.AddFood += On_Player_AddFood;
    }

    public static void Undo()
    {
        On.Player.AddQuarterFood -= On_Player_AddQuarterFood;
        On.Player.AddFood -= On_Player_AddFood;
    }

    private static void On_Player_AddQuarterFood(On.Player.orig_AddQuarterFood orig, Player self) => TrackStomach(self, () => orig(self));

    private static void On_Player_AddFood(On.Player.orig_AddFood orig, Player self, int add) => TrackStomach(self, () => orig(self, add));

    private static void TrackStomach(Player player, Action change)
    {
        if (RotModule.Of(player) == null || SystemState.Of(player.abstractCreature.world.game) is not { } system || system.IsCountingFood)
        {
            change();

            return;
        }

        PlayerState stomach = player.playerState;
        int quartersBefore = Quarters(stomach);

        system.IsCountingFood = true;
        change();
        system.IsCountingFood = false;

        int quarters = Quarters(stomach) - quartersBefore;

        if (quarters > 0)
        {
            system.AddFood(system.EatingAlter, quarters);
        }
    }

    private static int Quarters(PlayerState state) => state.foodInStomach * 4 + state.quarterFoodPoints;
}
