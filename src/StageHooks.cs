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
            system.Save(self.GetStorySession.saveState);
        }

        orig(self, malnourished, fromWarpPoint);
    }
}
