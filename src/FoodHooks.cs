namespace HoldItTogether;

internal static class FoodHooks
{
    public static void Apply()
    {
        On.Player.AddQuarterFood += On_Player_AddQuarterFood;
        On.Player.AddFood += On_Player_AddFood;
        On.Player.SubtractFood += On_Player_SubtractFood;
        On.Player.FoodInRoom_Room_bool += On_Player_FoodInRoom;
    }

    public static void Undo()
    {
        On.Player.AddQuarterFood -= On_Player_AddQuarterFood;
        On.Player.AddFood -= On_Player_AddFood;
        On.Player.SubtractFood -= On_Player_SubtractFood;
        On.Player.FoodInRoom_Room_bool -= On_Player_FoodInRoom;
    }

    private static void On_Player_AddQuarterFood(On.Player.orig_AddQuarterFood orig, Player self) => TrackStomach(self, () => orig(self));

    private static void On_Player_AddFood(On.Player.orig_AddFood orig, Player self, int add) => TrackStomach(self, () => orig(self, add));

    private static void On_Player_SubtractFood(On.Player.orig_SubtractFood orig, Player self, int sub) => TrackStomach(self, () => orig(self, sub));

    private static int On_Player_FoodInRoom(On.Player.orig_FoodInRoom_Room_bool orig, Player self, Room checkRoom, bool eatAndDestroy) => RotModule.Of(self) is { IsRotLeading: true } ? self.FoodInStomach : orig(self, checkRoom, eatAndDestroy);

    private static void TrackStomach(Player player, Action change)
    {
        if (RotModule.Of(player) == null || SystemState.Of(player.abstractCreature.world.game) is not { } system || system.IsCountingFood)
        {
            change();

            return;
        }

        PlayerState stomach = player.playerState;
        int quartersBefore = SystemState.QuartersOf(stomach);

        system.IsCountingFood = true;
        change();
        system.IsCountingFood = false;

        int quarters = SystemState.QuartersOf(stomach) - quartersBefore;

        if (quarters > 0)
        {
            system.AddFood(system.FedAlter, quarters);
        }
        else if (quarters < 0)
        {
            system.FitQuarters(SystemState.QuartersOf(stomach));
        }
    }
}
