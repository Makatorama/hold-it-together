using HUD;
using RWCustom;
using UnityEngine;

namespace HoldItTogether;

internal abstract class StageArc(HUD.HUD hud) : HudPart(hud)
{
    protected const float DotOffset = 8.5f;

    private const float DotAngle = 15f;

    private const float HollowLength = 30f;

    private const float CloseLength = 30f;

    private const float ShrinkLength = 40f;

    private const float LengthPerDot = HollowLength + CloseLength + ShrinkLength;

    private readonly HUDCircle[] _dots = [.. Enumerable.Range(0, SystemState.TransformedStage + 1).Select(_ => new HUDCircle(hud, HUDCircle.SnapToGraphic.Circle4, hud.fContainers[1], 0))];

    private float _tilt;

    private float _sway;

    private float _pulse;

    private float[]? _fills;

    public static float TiltOf(float margin) => margin * DotAngle / 4f;

    public static float GapOf(HUD.HUD hud)
    {
        if (hud.rainWorld.processManager.currentMainLoop is not RainWorldGame game || SystemState.Of(game) == null)
        {
            return 0f;
        }

        return DotOffset;
    }

    public override void Draw(float timeStacker)
    {
        base.Draw(timeStacker);

        foreach (var dot in _dots)
        {
            dot.Draw(timeStacker);
        }
    }

    public override void ClearSprites()
    {
        base.ClearSprites();

        foreach (var dot in _dots)
        {
            dot.ClearSprite();
        }
    }

    protected void Sway()
    {
        _sway = 1f;
    }

    protected void Pulse()
    {
        _pulse = 1f;
    }

    protected void Place(Vector2 center, float radius, int stage, float tilt, float fade, bool isHollow)
    {
        if (_fills == null)
        {
            _fills = [.. _dots.Select((_, i) => i <= stage ? 1f : 0f)];
            _tilt = tilt;
        }

        _tilt = Mathf.Lerp(_tilt, tilt, 0.08f);
        _sway = Mathf.Lerp(_sway, 0f, 0.1f);
        _pulse = Mathf.Lerp(_pulse, 0f, 0.1f);

        float filled = 0f;

        for (int i = 0; i < _fills.Length; ++i)
        {
            _fills[i] = Mathf.MoveTowards(_fills[i], i <= stage ? 1f : 0f, 1f / LengthPerDot);
            filled += _fills[i];
        }

        float middle = (filled - 1f) / 2f;

        for (int i = 0; i < _dots.Length; ++i)
        {
            HUDCircle dot = _dots[i];
            float time = (1f - _fills[i]) * LengthPerDot;
            float ring = Mathf.Min(Mathf.InverseLerp(0f, HollowLength, time), Mathf.InverseLerp(HollowLength + CloseLength, HollowLength, time));
            float size = Mathf.InverseLerp(LengthPerDot, HollowLength + CloseLength, time);
            float angle = DotAngle * (middle - i) - _tilt - Mathf.Sign(tilt) * DotAngle * _sway + 180f;

            dot.Update();
            dot.visible = true;
            dot.fade = fade;
            dot.pos = center + Custom.DegToVec(angle) * (radius + ring + _pulse * 4f);
            dot.rad = (isHollow ? 3f : ring + 2f) * size;

            if (!isHollow && ring == 0f)
            {
                dot.thickness = -1f;
                dot.snapGraphic = HUDCircle.SnapToGraphic.Circle4;
                dot.snapRad = 2f;
                dot.snapThickness = -1f;
            }
            else
            {
                dot.thickness = isHollow ? Mathf.Lerp(1f, 3.5f, ring) : Mathf.Lerp(3.5f, 1f, ring);
                dot.snapGraphic = HUDCircle.SnapToGraphic.smallEmptyCircle;
                dot.snapRad = 3f;
                dot.snapThickness = 1f;
            }
        }
    }

    protected void Hide()
    {
        foreach (var dot in _dots)
        {
            dot.Update();
            dot.visible = false;
        }
    }
}
