using RWCustom;
using UnityEngine;
using Watcher;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal partial class RotView
{
    private const int MaxLines = 1500;

    private readonly FSprite[] _lines;

    private readonly List<FSprite> _entrances = [];

    private readonly Dictionary<WarpPoint, FSprite> _warpSprites = [];

    private readonly List<WarpPoint> _warpPoints = [];

    private FSprite[,]? _entranceSource;

    private FSprite[] CreateLines()
    {
        FSprite[] lines = [.. Enumerable.Range(0, MaxLines).Select(_ => new FSprite("pixel") { anchorY = 0f, shader = _camera.game.rainWorld.Shaders["Hologram"], isVisible = false })];

        foreach (var line in lines)
        {
            hud.fContainers[0].AddChild(line);
        }

        return lines;
    }

    private void DrawTerrain(Color color)
    {
        int count = 0;

        if (IsShown && _camera.room is { } room)
        {
            UpdateSegments(room);

            Rect bounds = new(_camera.pos - Vector2.one * TileSize, _camera.sSize + Vector2.one * TileSize * 2f);

            foreach (var (start, end) in _segments)
            {
                DrawLine(start, end, color, bounds, ref count);
            }

            if (room.waterObject is { } water)
            {
                foreach (var surface in water.surfaces)
                {
                    for (int i = 1; i < surface.points.GetLength(0); ++i)
                    {
                        DrawLine(surface.points[i - 1, 0].RoomPos, surface.points[i, 0].RoomPos, color, bounds, ref count);
                    }
                }
            }
        }

        for (int i = count; i < MaxLines; ++i)
        {
            _lines[i].isVisible = false;
        }
    }

    private void DrawLine(Vector2 start, Vector2 end, Color color, Rect bounds, ref int count)
    {
        if (count >= MaxLines || (!bounds.Contains(start) && !bounds.Contains(end)))
        {
            return;
        }

        float fade = HologramFade((start + end) / 2f);

        if (fade <= 0f)
        {
            return;
        }

        FSprite line = _lines[count];

        ++count;
        line.isVisible = Random.value < fade * fade;

        if (line.isVisible)
        {
            Vector2 from = start - _camera.pos;
            Vector2 to = end - _camera.pos;

            line.SetPosition(from);
            line.rotation = Custom.AimFromOneVectorToAnother(from, to);
            line.scaleY = Vector2.Distance(from, to);
            line.color = color;
            line.alpha = Mathf.Sqrt(fade);
        }
    }

    private float HologramFade(Vector2 position) => AlphaOf(ShadeAt(position));

    private void DrawEntrances(Color color)
    {
        if (IsShown && _camera.room is { } room && _camera.shortcutGraphics.entranceSprites != _entranceSource)
        {
            BuildEntrances(room);
        }

        foreach (var entrance in _entrances)
        {
            DrawIcon(entrance, (Vector2)entrance.data, -5f, color);
        }
    }

    private void BuildEntrances(Room room)
    {
        foreach (var entrance in _entrances)
        {
            entrance.RemoveFromContainer();
        }

        _entrances.Clear();

        FSprite[,] sprites = _camera.shortcutGraphics.entranceSprites;

        _entranceSource = sprites;

        for (int i = 0; i < sprites.GetLength(0); ++i)
        {
            ShortcutData.Type type = room.shortcuts[i].shortCutType;

            if (sprites[i, 0] is not { } source || (type != ShortcutData.Type.Normal && type != ShortcutData.Type.RoomExit))
            {
                continue;
            }

            FSprite entrance = AddIcon(source.element.name);

            entrance.rotation = source.rotation;
            entrance.data = _camera.shortcutGraphics.entranceSpriteLocations[i];
            _entrances.Add(entrance);
        }
    }

    private FSprite AddIcon(string element)
    {
        FSprite icon = new(element) { shader = _camera.game.rainWorld.Shaders["Hologram"] };

        hud.fContainers[0].AddChild(icon);
        icon.MoveBehindOtherNode(Lifted);

        return icon;
    }

    private void DrawIcon(FSprite icon, Vector2 position, float depth, Color color)
    {
        float fade = IsShown ? HologramFade(position) : 0f;

        icon.isVisible = Random.value < Mathf.InverseLerp(0.5f, 1f, fade);
        icon.SetPosition(_camera.ApplyDepth(position, depth) - _camera.pos);
        icon.color = color;
        icon.alpha = Mathf.Sqrt(fade);
    }

    private void UpdateWarpPoints()
    {
        _warpPoints.Clear();

        if (IsShown && _camera.room is { } room)
        {
            _warpPoints.AddRange(room.updateList.OfType<WarpPoint>().Where(warpPoint => !warpPoint.forceNoVisuals && !warpPoint.slatedForDeletetion));
        }

        foreach (var warpPoint in _warpSprites.Keys.ToList())
        {
            if (_warpPoints.Contains(warpPoint))
            {
                continue;
            }

            _warpSprites[warpPoint].RemoveFromContainer();
            _warpSprites.Remove(warpPoint);
        }
    }

    private void DrawWarpPoints(Color color)
    {
        foreach (var warpPoint in _warpPoints)
        {
            if (!_warpSprites.TryGetValue(warpPoint, out FSprite sprite))
            {
                string icon = warpPoint.Data.rippleWarp ? "ripple5.0"
                    : warpPoint.Data.weaverTriggeredCycle > 0 ? "warpIconSealed"
                    : "warpIcon";

                sprite = AddIcon(icon);
                _warpSprites[warpPoint] = sprite;
            }

            DrawIcon(sprite, warpPoint.pos, 0f, color);
        }
    }
}
