using HUD;
using RWCustom;
using UnityEngine;

namespace HoldItTogether;

internal class RotView : HudPart
{
    private const float TileSize = 20f;

    private const float FadeLerp = 0.04f;

    private const float FadeTick = 1f / 30f;

    private const float BodyLight = 300f;

    private readonly RoomCamera _camera;

    private readonly TriangleMesh _shade;

    private readonly Vector2[] _gridPositions;

    private float _level;

    private float _lightFade = 1f;

    private Vector2? _lightPosition;

    private RotModule? _module;

    public RotView(HUD.HUD hud, RoomCamera camera) : base(hud)
    {
        _camera = camera;

        Vector2 size = camera.sSize + Vector2.one * TileSize * 2f;
        int columns = Mathf.CeilToInt(size.x / TileSize);
        int rows = Mathf.CeilToInt(size.y / TileSize);
        TriangleMesh.Triangle[] triangles = new TriangleMesh.Triangle[columns * rows * 2];

        _gridPositions = new Vector2[(columns + 1) * (rows + 1)];

        for (int row = 0; row < rows; ++row)
        {
            for (int column = 0; column < columns; ++column)
            {
                int corner = row * (columns + 1) + column;
                int index = (row * columns + column) * 2;

                triangles[index] = new TriangleMesh.Triangle(corner, corner + 1, corner + columns + 1);
                triangles[index + 1] = new TriangleMesh.Triangle(corner + 1, corner + columns + 2, corner + columns + 1);
            }
        }

        _shade = new TriangleMesh("Futile_White", triangles, true) { isVisible = false };

        for (int row = 0; row <= rows; ++row)
        {
            for (int column = 0; column <= columns; ++column)
            {
                int index = row * (columns + 1) + column;

                _gridPositions[index] = new Vector2(column * size.x / columns, row * size.y / rows) - Vector2.one * TileSize;
                _shade.MoveVertice(index, _gridPositions[index]);
            }
        }

        hud.fContainers[0].AddChild(_shade);
    }

    private bool IsShown => _level > 0f && _camera.room != null;

    private float TargetLevel
    {
        get
        {
            if (SystemState.Of(_camera.game) is not { } system || _module?.Body is not { } body || body.dead || !IsInView(body))
            {
                return 0f;
            }

            int stage = system.SwitchedFronter switch
            {
                Alter.Rot => SystemState.MaxStage,
                Alter.Slugcat => 0,
                _ => system.Stage
            };

            return Mathf.Sqrt(stage) / 2f;
        }
    }

    public override void Update()
    {
        base.Update();

        _module = _camera.game.Players[0].realizedCreature is Player body ? RotModule.Of(body) : null;
        _level = Custom.LerpAndTick(_level, TargetLevel, FadeLerp, FadeTick);
        UpdateLightFade();
    }

    public override void Draw(float timeStacker)
    {
        base.Draw(timeStacker);

        UpdateLightPosition(timeStacker);

        DrawShade(RotModule.RotColor(_camera.room));
    }

    public override void ClearSprites()
    {
        base.ClearSprites();

        _shade.RemoveFromContainer();
    }

    private bool IsInView(Player body)
    {
        if (!body.inShortcut)
        {
            return body.room == _camera.room;
        }

        return VesselOf(body) is not { } vessel || vessel.room == _camera.room?.abstractRoom;
    }

    private ShortcutHandler.ShortCutVessel? VesselOf(Player body) => _camera.game.shortcuts.transportVessels.FirstOrDefault(vessel => vessel.creature == body);

    private void UpdateLightFade()
    {
        float target = _module is { IsTransformed: true } && TargetLevel > 0f ? 0f : 1f;

        _lightFade = Custom.LerpAndTick(_lightFade, target, FadeLerp, FadeTick);
    }

    private void UpdateLightPosition(float timeStacker)
    {
        if (_module is not { } module)
        {
            _lightPosition = null;

            return;
        }

        Player body = module.Body;

        if (!body.inShortcut)
        {
            if (body.room == _camera.room)
            {
                _lightPosition = Vector2.Lerp(body.mainBodyChunk.lastPos, body.mainBodyChunk.pos, timeStacker);
            }
        }
        else if (VesselOf(body) is { } vessel && vessel.room == _camera.room?.abstractRoom)
        {
            _lightPosition = vessel.SmoothPos(timeStacker);
        }
    }

    private void DrawShade(Color rotColor)
    {
        _shade.isVisible = IsShown;

        if (!IsShown)
        {
            return;
        }

        Color black = _camera.currentPalette.blackColor;
        Color tint = Color.Lerp(black, rotColor, _level / 2f);

        for (int i = 0; i < _gridPositions.Length; ++i)
        {
            float shade = ShadeAt(_camera.pos + _gridPositions[i]);

            _shade.verticeColors[i] = Color.Lerp(tint, black, shade) with { a = AlphaOf(shade) };
        }
    }

    private float ShadeAt(Vector2 position)
    {
        if (_lightFade <= 0f || _lightPosition is not { } light)
        {
            return 1f;
        }

        return Mathf.InverseLerp(0f, BodyLight * _lightFade / _level * 2f, Vector2.Distance(position, light));
    }

    private float AlphaOf(float shade) => shade * shade;
}
