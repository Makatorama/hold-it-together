using Menu;

namespace HoldItTogether;

internal static partial class StageHooks
{
    private static void On_KarmaLadderScreen_GetDataFromGame(On.Menu.KarmaLadderScreen.orig_GetDataFromGame orig, KarmaLadderScreen self, KarmaLadderScreen.SleepDeathScreenDataPackage package)
    {
        orig(self, package);

        if (self.RippleLadderMode || package.saveState.sessionEndingFromSpinningTopEncounter || SystemState.FromSave(package.saveState) is not { } system)
        {
            return;
        }

        float margin = system.MarginOf(package.saveState.saveStateNumber);
        (int Stage, float Margin) from = (system.Stage, margin);

        if (self is SleepAndDeathScreen { IsSleepScreen: true } && SystemState.LastSleep is { } sleep)
        {
            from = sleep;
        }

        self.hud.AddPart(new LadderStageArc(self.hud, self.karmaLadder, from.Stage, StageArc.TiltOf(from.Margin), system.Stage, StageArc.TiltOf(margin), SystemState.IsEnded(package.saveState)));
    }

    private static void On_SleepAndDeathScreen_GetDataFromGame(On.Menu.SleepAndDeathScreen.orig_GetDataFromGame orig, SleepAndDeathScreen self, KarmaLadderScreen.SleepDeathScreenDataPackage package)
    {
        orig(self, package);

        if (self.starvedLabel != null && SystemState.FromSave(package.saveState) != null)
        {
            self.starvedLabel.RemoveSprites();
            self.pages[0].RemoveSubObject(self.starvedLabel);
        }
    }

    private static void On_SleepAndDeathScreen_FoodCountDownDone(On.Menu.SleepAndDeathScreen.orig_FoodCountDownDone orig, SleepAndDeathScreen self)
    {
        orig(self);

        self.hud.parts.OfType<LadderStageArc>().FirstOrDefault()?.Step();
    }

    private static void On_SlugcatPageContinue_ctor(On.Menu.SlugcatSelectMenu.SlugcatPageContinue.orig_ctor orig, SlugcatSelectMenu.SlugcatPageContinue self, Menu.Menu menu, MenuObject owner, int pageIndex, SlugcatStats.Name slugcatNumber)
    {
        orig(self, menu, owner, pageIndex, slugcatNumber);

        SystemState.SavedGame savedGame = SystemState.SavedGameOf(menu.manager.rainWorld.progression, slugcatNumber);

        if (SystemState.FromSave(savedGame, self.saveGameData.food) is { } system)
        {
            self.hud.AddPart(new SelectStageArc(self.hud, self, system.Stage, StageArc.TiltOf(system.MarginOf(slugcatNumber)), SystemState.IsEnded(savedGame)));
        }

        if (SystemState.IsStarved(savedGame) && self.hud.foodMeter is { } food)
        {
            food.survivalLimit = food.maxFood;
            food.MoveSurvivalLimit(food.maxFood, false);
        }
    }
}
