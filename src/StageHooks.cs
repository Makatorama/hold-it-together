namespace HoldItTogether;

internal static partial class StageHooks
{
    public static void Apply()
    {
        On.RainWorldGame.Win += On_RainWorldGame_Win;

        On.HUD.HUD.InitSinglePlayerHud += On_HUD_InitSinglePlayerHud;
        On.HUD.KarmaMeter.Update += On_KarmaMeter_Update;
        On.HUD.TextPrompt.LowerBorderHeight += On_TextPrompt_LowerBorderHeight;
        IL.HUD.RainMeter.Update += WidenKarmaRadius;
        IL.HUD.FoodMeter.GameUpdate += WidenKarmaRadius;

        On.Menu.KarmaLadderScreen.GetDataFromGame += On_KarmaLadderScreen_GetDataFromGame;
        On.Menu.SleepAndDeathScreen.FoodCountDownDone += On_SleepAndDeathScreen_FoodCountDownDone;
        On.Menu.SlugcatSelectMenu.SlugcatPageContinue.ctor += On_SlugcatPageContinue_ctor;
    }

    public static void Undo()
    {
        On.RainWorldGame.Win -= On_RainWorldGame_Win;

        On.HUD.HUD.InitSinglePlayerHud -= On_HUD_InitSinglePlayerHud;
        On.HUD.KarmaMeter.Update -= On_KarmaMeter_Update;
        On.HUD.TextPrompt.LowerBorderHeight -= On_TextPrompt_LowerBorderHeight;
        IL.HUD.RainMeter.Update -= WidenKarmaRadius;
        IL.HUD.FoodMeter.GameUpdate -= WidenKarmaRadius;

        On.Menu.KarmaLadderScreen.GetDataFromGame -= On_KarmaLadderScreen_GetDataFromGame;
        On.Menu.SleepAndDeathScreen.FoodCountDownDone -= On_SleepAndDeathScreen_FoodCountDownDone;
        On.Menu.SlugcatSelectMenu.SlugcatPageContinue.ctor -= On_SlugcatPageContinue_ctor;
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

                if (!system.TrySettle(self, malnourished))
                {
                    self.GoToDeathScreen();

                    return;
                }
            }

            system.Save(self.GetStorySession.saveState);
        }

        orig(self, malnourished, fromWarpPoint);
    }
}
