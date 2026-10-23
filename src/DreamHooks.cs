using Menu;

namespace HoldItTogether;

internal static class DreamHooks
{
    private static KarmaLadderScreen.SleepDeathScreenDataPackage? _package;

    public static void Apply()
    {
        On.SaveState.SessionEnded += On_SaveState_SessionEnded;
        On.Menu.SleepAndDeathScreen.GetDataFromGame += On_SleepAndDeathScreen_GetDataFromGame;
        On.Menu.SleepAndDeathScreen.Update += On_SleepAndDeathScreen_Update;
        On.DreamsState.ArtificerDreamRooms += On_DreamsState_ArtificerDreamRooms;
        On.RainWorldGame.SpawnPlayers_bool_bool_bool_bool_WorldCoordinate += On_RainWorldGame_SpawnPlayers;
        On.Room.Loaded += On_Room_Loaded;
        On.RainWorldGame.ArtificerDreamEnd += On_RainWorldGame_ArtificerDreamEnd;
    }

    public static void Undo()
    {
        On.SaveState.SessionEnded -= On_SaveState_SessionEnded;
        On.Menu.SleepAndDeathScreen.GetDataFromGame -= On_SleepAndDeathScreen_GetDataFromGame;
        On.Menu.SleepAndDeathScreen.Update -= On_SleepAndDeathScreen_Update;
        On.DreamsState.ArtificerDreamRooms -= On_DreamsState_ArtificerDreamRooms;
        On.RainWorldGame.SpawnPlayers_bool_bool_bool_bool_WorldCoordinate -= On_RainWorldGame_SpawnPlayers;
        On.Room.Loaded -= On_Room_Loaded;
        On.RainWorldGame.ArtificerDreamEnd -= On_RainWorldGame_ArtificerDreamEnd;
    }

    private static void On_SaveState_SessionEnded(On.SaveState.orig_SessionEnded orig, SaveState self, RainWorldGame game, bool survived, bool newMalnourished)
    {
        if (Dream.Pending is { } dream && SystemState.Of(game) is { } system)
        {
            if (self.dreamsState is { AnyDreamComingUp: true })
            {
                Dream.Pending = null;
            }
            else
            {
                system.MarkDreamSeen(dream);
                system.Save(self);
            }
        }

        orig(self, game, survived, newMalnourished);
    }

    private static void On_SleepAndDeathScreen_GetDataFromGame(On.Menu.SleepAndDeathScreen.orig_GetDataFromGame orig, SleepAndDeathScreen self, KarmaLadderScreen.SleepDeathScreenDataPackage package)
    {
        orig(self, package);

        if (self.ID == ProcessManager.ProcessID.SleepScreen && Dream.Pending != null)
        {
            _package = package;
            self.container.isVisible = false;
            self.cursorContainer.isVisible = false;
        }
    }

    private static void On_SleepAndDeathScreen_Update(On.Menu.SleepAndDeathScreen.orig_Update orig, SleepAndDeathScreen self)
    {
        orig(self);

        if (_package != null && Dream.Pending is { } dream && self.manager.upcomingProcess == null)
        {
            dream.Start(self.manager, _package);
            _package = null;
        }
    }

    private static string On_DreamsState_ArtificerDreamRooms(On.DreamsState.orig_ArtificerDreamRooms orig, int dream) => Dream.Of(dream)?.RoomName ?? orig(dream);

    private static AbstractCreature On_RainWorldGame_SpawnPlayers(On.RainWorldGame.orig_SpawnPlayers_bool_bool_bool_bool_WorldCoordinate orig, RainWorldGame self, bool player1, bool player2, bool player3, bool player4, WorldCoordinate location)
    {
        if (Dream.Of(self) != null)
        {
            location = new WorldCoordinate(self.world.offScreenDen.index, -1, -1, 0);
        }

        return orig(self, player1, player2, player3, player4, location);
    }

    private static void On_Room_Loaded(On.Room.orig_Loaded orig, Room self)
    {
        Dream? dream = self.game == null ? null : Dream.Of(self.game);

        dream?.Prepare(self);

        orig(self);

        dream?.Decorate(self);
    }

    private static void On_RainWorldGame_ArtificerDreamEnd(On.RainWorldGame.orig_ArtificerDreamEnd orig, RainWorldGame self)
    {
        if (Dream.Of(self) != null && Dream.Dreamer is { } dreamer)
        {
            Dream.End(self, dreamer);
        }
        else
        {
            orig(self);
        }
    }
}
