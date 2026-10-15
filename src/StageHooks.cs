namespace HoldItTogether;

internal static class StageHooks
{
    public static void Apply()
    {
        On.RainWorldGame.Win += On_RainWorldGame_Win;
    }

    public static void Undo()
    {
        On.RainWorldGame.Win -= On_RainWorldGame_Win;
    }

    private static void On_RainWorldGame_Win(On.RainWorldGame.orig_Win orig, RainWorldGame self, bool malnourished, bool fromWarpPoint)
    {
        if (self.manager.upcomingProcess == null && SystemState.Of(self) is { } system)
        {
            system.FitQuarters(SystemState.QuartersOf((PlayerState)self.Players[0].state));

            if (!fromWarpPoint && !self.GetStorySession.saveState.sessionEndingFromSpinningTopEncounter)
            {
                if (self.Players[0].realizedCreature is Player { dead: false } body)
                {
                    system.AddFood(Alter.Slugcat, (body.FoodInRoom(body.room, false) - body.FoodInStomach) * 4);
                }

                system.Settle(self, malnourished);
            }

            system.Save(self.GetStorySession.saveState);
        }

        orig(self, malnourished, fromWarpPoint);
    }
}
