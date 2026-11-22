using HUD;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using RWCustom;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal static partial class StageHooks
{
    private static void On_HUD_InitSinglePlayerHud(On.HUD.HUD.orig_InitSinglePlayerHud orig, HUD.HUD self, RoomCamera cam)
    {
        orig(self, cam);

        if (SystemState.Of(cam.game) != null)
        {
            self.AddPart(new GameStageArc(self, cam));
        }
    }

    private static void On_KarmaMeter_Update(On.HUD.KarmaMeter.orig_Update orig, KarmaMeter self)
    {
        orig(self);

        self.pos += Vector2.one * StageArc.GapOf(self.hud);

        if (self.hud.owner is Player { room.shelterDoor: { closeSpeed: > 0f } door } body && ShouldFadeReinforcement(body))
        {
            FadeReinforcement(self, Mathf.InverseLerp(0f, door.closeSpeed * 100f, door.closedFac));
        }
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

    private static bool ShouldFadeReinforcement(Player body)
    {
        if (SystemState.Of(body.room.game) is not { } system)
        {
            return false;
        }

        bool isFed = body.FoodInRoom(body.room, false) >= body.slugcatStats.foodToHibernate;

        return isFed && system.ShouldConsumeReinforcement(body.room.game, false);
    }

    private static void FadeReinforcement(KarmaMeter meter, float progress)
    {
        if (progress <= 0f)
        {
            return;
        }

        if (progress >= 1f)
        {
            meter.showAsReinforced = false;

            return;
        }

        float burst = Mathf.Pow(progress, 3f);
        Color color = Color.Lerp(meter.baseColor, Color.white, (Mathf.Sin(meter.wrapCreatingFlicker) + 1f) / 2f * (1f - burst) * progress + burst);

        meter.forceVisibleCounter = Math.Max(meter.forceVisibleCounter, 10);
        meter.pos += Random.insideUnitCircle * burst * progress * 5f;
        meter.wrapCreatingFlicker += progress * 1.5f;
        meter.rad = Mathf.Lerp(meter.rad, Mathf.Lerp(meter.rad, 15f, burst), progress * 4f / 3f);
        meter.karmaSprite.color = color;
        meter.ringSprite?.color = color;
        meter.glowSprite.color = color;
    }
}
