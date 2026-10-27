using HUD;
using MoreSlugcats;
using UnityEngine;

namespace HoldItTogether;

internal class GameStageArc(HUD.HUD hud, RoomCamera camera) : StageArc(hud)
{
    private int _tickTime;

    private float? _lastMargin;

    private int _time;

    private int? _warnedStage;

    public override void Update()
    {
        base.Update();

        if (((hud.karmaMeter.fade > 0f && hud.rainMeter.Show)
                || hud.rainMeter.remainVisibleCounter > 0)
            && ModManager.MMF
            && MMF.cfgTickTock.Value
            && hud.owner is Player { room: not null, RevealMap: true, abstractCreature.world.rainCycle: { AmountLeft: > 0f, RegionHidesTimer: false } })
        {
            ++_tickTime;

            if (_tickTime % 120 == 0)
            {
                Sway();
            }
        }

        if (SystemState.Of(camera.game) is not { } system)
        {
            Hide();

            return;
        }

        SlugcatStats.Name character = camera.game.StoryCharacter;
        KarmaMeter karma = hud.karmaMeter;
        int shownStage = Mathf.CeilToInt((system.Stage + 1) * (1f - system.Dissolve)) - 1;
        float margin = system.MarginOf(character);
        bool isRainMeterHollow = ModManager.MMF
            && MMF.cfgHideRainMeterNoThreat.Value
            && hud.owner is Player { abstractCreature.world.rainCycle.RegionHidesTimer: true } body
            && (body.room == null || body.room.roomSettings.GetEffectAmount(RoomSettings.RoomEffect.Type.DayNight) == 0f);
        int shift = system.NextShift(character);

        if (_lastMargin != null && margin != _lastMargin)
        {
            karma.forceVisibleCounter = Math.Max(karma.forceVisibleCounter, 120);
        }

        _lastMargin = margin;
        ++_time;
        Place(karma.pos, karma.Radius + DotOffset, shownStage, TiltOf(margin), karma.fade, isRainMeterHollow == (system.StepsPastEdge(shift) && _time % 15 < 7));

        if (_time > 80 && system.Stage != _warnedStage)
        {
            _warnedStage = system.Stage;

            if (WarningOf(system.Stage, system.IsMalnourished) is { } warning)
            {
                hud.textPrompt.AddMessage(warning, 0, 300, false, true);
            }
        }
    }

    private static string? WarningOf(int stage, bool malnourished)
    {
        return stage switch
        {
            0 => Translation.Of("The rot is fading."),
            SystemState.MaxStage => Translation.Of("The slugcat is fading."),
            SystemState.TransformedStage => Translation.Of("The rot has overgrown the body."),
            _ when malnourished => Translation.Of("The body is starving."),
            _ => null
        };
    }
}
