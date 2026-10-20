using Menu;

namespace HoldItTogether;

internal class SelectStageArc(HUD.HUD hud, SlugcatSelectMenu.SlugcatPageContinue page, int stage, float tilt, bool isEnded) : StageArc(hud)
{
    public override void Update()
    {
        base.Update();

        Place(page.KarmaSymbolPos, hud.karmaMeter.Radius + DotOffset, stage, tilt, hud.karmaMeter.fade, !isEnded);
    }
}
