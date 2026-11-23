using UnityEngine;

namespace HoldItTogether;

internal static partial class StageHooks
{
    public static void Apply()
    {
        On.RainWorldGame.Win += On_RainWorldGame_Win;
        On.RainWorldGame.RawUpdate += On_RainWorldGame_RawUpdate;
        On.PlayerProgression.SaveWorldStateAndProgression += On_PlayerProgression_SaveWorldStateAndProgression;
        On.SaveState.LoadGame += On_SaveState_LoadGame;

        On.HUD.HUD.InitSinglePlayerHud += On_HUD_InitSinglePlayerHud;
        On.HUD.KarmaMeter.Update += On_KarmaMeter_Update;
        On.HUD.TextPrompt.LowerBorderHeight += On_TextPrompt_LowerBorderHeight;
        IL.HUD.RainMeter.Update += WidenKarmaRadius;
        IL.HUD.FoodMeter.GameUpdate += WidenKarmaRadius;

        On.Menu.KarmaLadderScreen.GetDataFromGame += On_KarmaLadderScreen_GetDataFromGame;
        On.Menu.SleepAndDeathScreen.GetDataFromGame += On_SleepAndDeathScreen_GetDataFromGame;
        On.Menu.SleepAndDeathScreen.FoodCountDownDone += On_SleepAndDeathScreen_FoodCountDownDone;
        On.Menu.SlugcatSelectMenu.SlugcatPageContinue.ctor += On_SlugcatPageContinue_ctor;
    }

    public static void Undo()
    {
        On.RainWorldGame.Win -= On_RainWorldGame_Win;
        On.RainWorldGame.RawUpdate -= On_RainWorldGame_RawUpdate;
        On.PlayerProgression.SaveWorldStateAndProgression -= On_PlayerProgression_SaveWorldStateAndProgression;
        On.SaveState.LoadGame -= On_SaveState_LoadGame;

        On.HUD.HUD.InitSinglePlayerHud -= On_HUD_InitSinglePlayerHud;
        On.HUD.KarmaMeter.Update -= On_KarmaMeter_Update;
        On.HUD.TextPrompt.LowerBorderHeight -= On_TextPrompt_LowerBorderHeight;
        IL.HUD.RainMeter.Update -= WidenKarmaRadius;
        IL.HUD.FoodMeter.GameUpdate -= WidenKarmaRadius;

        On.Menu.KarmaLadderScreen.GetDataFromGame -= On_KarmaLadderScreen_GetDataFromGame;
        On.Menu.SleepAndDeathScreen.GetDataFromGame -= On_SleepAndDeathScreen_GetDataFromGame;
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
                    if (SystemState.HasPermanentDeath(self))
                    {
                        SystemState.End(self);
                    }
                    else
                    {
                        self.GoToDeathScreen();
                    }

                    return;
                }

                Dream.Pending = malnourished || self.rainWorld.ExpeditionMode ? null : system.DueDream;
            }

            system.Save(self.GetStorySession.saveState);
        }

        orig(self, malnourished, fromWarpPoint);
    }

    private static void On_RainWorldGame_RawUpdate(On.RainWorldGame.orig_RawUpdate orig, RainWorldGame self, float dt)
    {
        orig(self, dt);

        if (self.GamePaused || SystemState.Of(self) is not { } system)
        {
            return;
        }

        if (Input.GetKeyDown(Config.StageDownKey.Value))
        {
            system.ChangeStage(-1);
        }

        if (Input.GetKeyDown(Config.StageUpKey.Value))
        {
            system.ChangeStage(1);
        }

        if (self.Players[0].realizedCreature is Player body && RotModule.Of(body) is { } module)
        {
            if (Input.GetKeyDown(Config.FeedSlugcatKey.Value))
            {
                module.Feed(Alter.Slugcat);
            }

            if (Input.GetKeyDown(Config.FeedRotKey.Value))
            {
                module.Feed(Alter.Rot);
            }
        }
    }

    private static bool On_PlayerProgression_SaveWorldStateAndProgression(On.PlayerProgression.orig_SaveWorldStateAndProgression orig, PlayerProgression self, bool malnourished)
    {
        bool hasRot = self.rainWorld.processManager.currentMainLoop is RainWorldGame game && SystemState.Of(game) != null;

        if (hasRot && self.currentSaveState is { } saveState)
        {
            SystemState.SaveStarved(saveState, malnourished);
        }

        return orig(self, malnourished && !hasRot);
    }

    private static void On_SaveState_LoadGame(On.SaveState.orig_LoadGame orig, SaveState self, string str, RainWorldGame game)
    {
        orig(self, str, game);

        SystemState.LoadStarved(self);
    }
}
