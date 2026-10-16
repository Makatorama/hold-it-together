using HUD;
using MoreSlugcats;

namespace HoldItTogether;

internal class GameStageArc(HUD.HUD hud, RoomCamera camera) : StageArc(hud)
{
    private int _tickTime;

    private float? _lastMargin;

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

        KarmaMeter karma = hud.karmaMeter;
        float margin = system.MarginOf(camera.game.StoryCharacter);
        bool isRainMeterHollow = ModManager.MMF
            && MMF.cfgHideRainMeterNoThreat.Value
            && hud.owner is Player { abstractCreature.world.rainCycle.RegionHidesTimer: true } body
            && (body.room == null || body.room.roomSettings.GetEffectAmount(RoomSettings.RoomEffect.Type.DayNight) == 0f);

        if (_lastMargin != null && margin != _lastMargin)
        {
            karma.forceVisibleCounter = Math.Max(karma.forceVisibleCounter, 120);
        }

        _lastMargin = margin;
        Place(karma.pos, karma.Radius + DotOffset, system.Stage, TiltOf(margin), karma.fade, !isRainMeterHollow);
    }
}
