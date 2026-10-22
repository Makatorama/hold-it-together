using Mono.Cecil.Cil;
using MonoMod.Cil;

namespace HoldItTogether;

internal static partial class EndingHooks
{
    public static void Apply()
    {
        IL.RainWorldGame.GameOver += IL_RainWorldGame_GameOver;
        On.RainWorldGame.ExitGame += On_RainWorldGame_ExitGame;
        On.RainWorldGame.GoToDeathScreen += On_RainWorldGame_GoToDeathScreen;
        On.RainWorldGame.GoToStarveScreen += On_RainWorldGame_GoToStarveScreen;
        IL.Menu.PauseMenu.ctor += WarnOfPermanentDeath;
        IL.HUD.TextPrompt.Update += WarnOfPermanentDeath;

        On.Menu.StoryGameStatisticsScreen.AddBkgIllustration += On_StoryGameStatisticsScreen_AddBkgIllustration;
        On.Menu.SlugcatSelectMenu.UpdateStartButtonText += On_SlugcatSelectMenu_UpdateStartButtonText;
        On.Menu.SlugcatSelectMenu.ContinueStartedGame += On_SlugcatSelectMenu_ContinueStartedGame;
    }

    public static void Undo()
    {
        IL.RainWorldGame.GameOver -= IL_RainWorldGame_GameOver;
        On.RainWorldGame.ExitGame -= On_RainWorldGame_ExitGame;
        On.RainWorldGame.GoToDeathScreen -= On_RainWorldGame_GoToDeathScreen;
        On.RainWorldGame.GoToStarveScreen -= On_RainWorldGame_GoToStarveScreen;
        IL.Menu.PauseMenu.ctor -= WarnOfPermanentDeath;
        IL.HUD.TextPrompt.Update -= WarnOfPermanentDeath;

        On.Menu.StoryGameStatisticsScreen.AddBkgIllustration -= On_StoryGameStatisticsScreen_AddBkgIllustration;
        On.Menu.SlugcatSelectMenu.UpdateStartButtonText -= On_SlugcatSelectMenu_UpdateStartButtonText;
        On.Menu.SlugcatSelectMenu.ContinueStartedGame -= On_SlugcatSelectMenu_ContinueStartedGame;
    }

    private static void IL_RainWorldGame_GameOver(ILContext il)
    {
        ILCursor c = new(il);
        ILLabel label = c.DefineLabel();

        if (c.TryGotoNext(
            i => i.MatchLdarg(0),
            i => i.MatchCall<RainWorldGame>("get_GetStorySession"),
            i => i.MatchCallvirt<StoryGameSession>("get_RedIsOutOfCycles")
        ))
        {
            c.MoveAfterLabels();
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate((RainWorldGame game, Creature.Grasp? dependentOnGrasp) => dependentOnGrasp == null && TryEnd(game));
            c.Emit(OpCodes.Brfalse, label);
            c.Emit(OpCodes.Ret);
            c.MarkLabel(label);
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static void On_RainWorldGame_ExitGame(On.RainWorldGame.orig_ExitGame orig, RainWorldGame self, bool asDeath, bool asQuit)
    {
        if (asDeath && self.clock > 1200 && EndsAtDeath(self))
        {
            SystemState.MarkEnded(self.GetStorySession.saveState);
        }

        orig(self, asDeath, asQuit);
    }

    private static void On_RainWorldGame_GoToDeathScreen(On.RainWorldGame.orig_GoToDeathScreen orig, RainWorldGame self)
    {
        if (!TryEnd(self))
        {
            orig(self);
        }
    }

    private static void On_RainWorldGame_GoToStarveScreen(On.RainWorldGame.orig_GoToStarveScreen orig, RainWorldGame self)
    {
        if (!TryEnd(self))
        {
            orig(self);
        }
    }

    private static void WarnOfPermanentDeath(ILContext il)
    {
        ILCursor c = new(il);

        if (c.TryGotoNext(
            i => i.MatchCallvirt<StoryGameSession>("get_RedIsOutOfCycles")
        ))
        {
            c.Emit(OpCodes.Dup);
            ++c.Index;
            c.EmitDelegate((StoryGameSession session, bool isOutOfCycles) => isOutOfCycles || EndsAtDeath(session.game));
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static bool TryEnd(RainWorldGame game)
    {
        if (!EndsAtDeath(game))
        {
            return false;
        }

        SystemState.End(game);

        return true;
    }

    private static bool EndsAtDeath(RainWorldGame game)
    {
        return game.manager.upcomingProcess == null
            && SystemState.HasPermanentDeath(game)
            && SystemState.Of(game) is { IsTransforming: false, IsFading: true }
            && !game.GetStorySession.saveState.deathPersistentSaveData.reinforcedKarma;
    }
}
