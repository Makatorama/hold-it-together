using HUD;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using RWCustom;
using UnityEngine;

namespace HoldItTogether;

internal static partial class StageHooks
{
    private static void On_HUD_InitSinglePlayerHud(On.HUD.HUD.orig_InitSinglePlayerHud orig, HUD.HUD self, RoomCamera cam)
    {
        orig(self, cam);

        if (cam.game.IsStorySession)
        {
            self.AddPart(new GameStageArc(self, cam));
        }
    }

    private static void On_KarmaMeter_Update(On.HUD.KarmaMeter.orig_Update orig, KarmaMeter self)
    {
        orig(self);

        self.pos += Vector2.one * StageArc.GapOf(self.hud);
    }

    private static float On_TextPrompt_LowerBorderHeight(On.HUD.TextPrompt.orig_LowerBorderHeight orig, TextPrompt self, float timeStacker)
    {
        float height = orig(self, timeStacker);

        if (self.hud.foodMeter == null)
        {
            return height;
        }

        return height - StageArc.GapOf(self.hud) * Custom.SCurve(Mathf.Lerp(self.lastFoodVisibleMode, self.foodVisibleMode, timeStacker), 0.7f);
    }

    private static void WidenKarmaRadius(ILContext il)
    {
        ILCursor c = new(il);
        int patched = 0;

        while (c.TryGotoNext(MoveType.After,
            i => i.MatchCallOrCallvirt<KarmaMeter>("get_Radius")
        ))
        {
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((float value, HudPart part) => value + StageArc.GapOf(part.hud));

            ++patched;
        }

        if (patched == 0)
        {
            Plugin.LogNotPatched(c);
        }
    }
}
