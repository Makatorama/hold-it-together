using Menu;

namespace HoldItTogether;

internal class LadderStageArc(HUD.HUD hud, KarmaLadder ladder, int from, float fromTilt, int to, float toTilt, bool isEnded) : StageArc(hud)
{
    private int _stage = from;

    private float _targetTilt = fromTilt;

    public void Step()
    {
        if (_stage != to)
        {
            Pulse();
        }

        _stage = to;
        _targetTilt = toTilt;
    }

    public override void Update()
    {
        base.Update();

        Place(ladder.DrawPos(1f), ladder.circleRad + DotOffset, _stage, _targetTilt, 1f - (hud.map?.fade ?? 0f), !isEnded);
    }
}
