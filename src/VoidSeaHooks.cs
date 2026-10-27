using UnityEngine;

namespace HoldItTogether;

internal static class VoidSeaHooks
{
    public static void Apply()
    {
        On.RainWorldGame.Update += On_RainWorldGame_Update;
        On.RainWorldGame.ShutDownProcess += On_RainWorldGame_ShutDownProcess;
    }

    public static void Undo()
    {
        On.RainWorldGame.Update -= On_RainWorldGame_Update;
        On.RainWorldGame.ShutDownProcess -= On_RainWorldGame_ShutDownProcess;

        Tint(false);
    }

    private static void On_RainWorldGame_Update(On.RainWorldGame.orig_Update orig, RainWorldGame self)
    {
        orig(self);

        Tint(self.Players.Any(player => player.realizedCreature is Player body && RotModule.Of(body) is { IsScattering: true }));
    }

    private static void On_RainWorldGame_ShutDownProcess(On.RainWorldGame.orig_ShutDownProcess orig, RainWorldGame self)
    {
        orig(self);

        Tint(false);
    }

    private static void Tint(bool isTinted) => Shader.SetGlobalColor("_RippleGold", isTinted ? new Color(0.31f, 0.87f, 0.355f) : RainWorld.RippleGold);
}
