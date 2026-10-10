using RWCustom;
using UnityEngine;

namespace HoldItTogether;

internal partial class RotView
{
    private const float BodyLight = 300f;

    private readonly TriangleMesh _shade;

    private readonly Vector2[] _gridPositions;

    private float _lightFade = 1f;

    private Vector2? _lightPosition;

    private TriangleMesh CreateShade(out Vector2[] gridPositions)
    {
        Vector2 size = _camera.sSize + Vector2.one * TileSize * 2f;
        int columns = Mathf.CeilToInt(size.x / TileSize);
        int rows = Mathf.CeilToInt(size.y / TileSize);
        TriangleMesh.Triangle[] triangles = new TriangleMesh.Triangle[columns * rows * 2];

        gridPositions = new Vector2[(columns + 1) * (rows + 1)];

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

        TriangleMesh mesh = new("Futile_White", triangles, true) { isVisible = false };

        for (int row = 0; row <= rows; ++row)
        {
            for (int column = 0; column <= columns; ++column)
            {
                int index = row * (columns + 1) + column;

                gridPositions[index] = new Vector2(column * size.x / columns, row * size.y / rows) - Vector2.one * TileSize;
                mesh.MoveVertice(index, gridPositions[index]);
            }
        }

        hud.fContainers[0].AddChild(mesh);

        return mesh;
    }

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
