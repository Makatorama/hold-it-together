using Menu;

namespace HoldItTogether;

internal static partial class EndingHooks
{
    private static void On_StoryGameStatisticsScreen_AddBkgIllustration(On.Menu.StoryGameStatisticsScreen.orig_AddBkgIllustration orig, StoryGameStatisticsScreen self)
    {
        SlugcatStats.Name slugcat = self.manager.oldProcess is SlugcatSelectMenu menu ? menu.slugcatPages[menu.slugcatPageIndex].slugcatNumber : RainWorld.lastActiveSaveSlot;

        if (!SystemState.IsEnded(self.manager.rainWorld.progression, slugcat))
        {
            orig(self);

            return;
        }

        self.scene = new InteractiveMenuScene(self, self.pages[0], MenuScene.SceneID.NewDeath);
        self.pages[0].subObjects.Add(self.scene);
    }

    private static void On_SlugcatSelectMenu_UpdateStartButtonText(On.Menu.SlugcatSelectMenu.orig_UpdateStartButtonText orig, SlugcatSelectMenu self)
    {
        orig(self);

        if (!self.restartChecked && self.GetSaveGameData(self.slugcatPageIndex) != null && SystemState.IsEnded(self.manager.rainWorld.progression, self.slugcatPages[self.slugcatPageIndex].slugcatNumber))
        {
            self.startButton.menuLabel.text = self.Translate("STATISTICS");
        }
    }

    private static void On_SlugcatSelectMenu_ContinueStartedGame(On.Menu.SlugcatSelectMenu.orig_ContinueStartedGame orig, SlugcatSelectMenu self, SlugcatStats.Name storyGameCharacter)
    {
        if (!SystemState.IsEnded(self.manager.rainWorld.progression, storyGameCharacter))
        {
            orig(self, storyGameCharacter);

            return;
        }

        self.redSaveState = self.manager.rainWorld.progression.GetOrInitiateSaveState(storyGameCharacter, null, self.manager.menuSetup, false);
        self.manager.RequestMainProcessSwitch(ProcessManager.ProcessID.Statistics);
        self.PlaySound(SoundID.MENU_Switch_Page_Out);
    }
}
