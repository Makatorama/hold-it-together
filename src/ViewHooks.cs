namespace HoldItTogether;

internal static class ViewHooks
{
    public static void Apply()
    {
        On.HUD.HUD.InitSinglePlayerHud += On_HUD_InitSinglePlayerHud;
    }

    public static void Undo()
    {
        On.HUD.HUD.InitSinglePlayerHud -= On_HUD_InitSinglePlayerHud;
    }

    private static void On_HUD_InitSinglePlayerHud(On.HUD.HUD.orig_InitSinglePlayerHud orig, HUD.HUD self, RoomCamera cam)
    {
        orig(self, cam);

        if (cam.game.IsStorySession)
        {
            self.AddPart(new RotView(self, cam));
        }
    }
}
