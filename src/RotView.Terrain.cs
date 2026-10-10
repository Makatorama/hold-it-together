using UnityEngine;

namespace HoldItTogether;

internal partial class RotView
{
    private const int MaxSegmentTiles = 3;

    private readonly List<(Vector2 Start, Vector2 End)> _segments = [];

    private Room? _segmentRoom;

    private int _terrainState;

    private void UpdateSegments(Room room)
    {
        int state = TerrainStateOf(room);

        if (room != _segmentRoom || state != _terrainState)
        {
            _segmentRoom = room;
            _terrainState = state;
            BuildSegments(room);
        }
    }

    private static int TerrainStateOf(Room room)
    {
        int state = room.terrain?.terrainList.Count ?? 0;

        foreach (var roomObject in room.updateList)
        {
            switch (roomObject)
            {
                case RegionGate gate:
                    foreach (var door in gate.doors)
                    {
                        state = state * 2 + (door.lastClosed ? 1 : 0);
                    }

                    break;

                case ShelterDoor { isAncient: true } shelter:
                    foreach (var door in shelter.ancientDoors)
                    {
                        state = state * 2 + (door.lastClosed ? 1 : 0);
                    }

                    break;

                case ShelterDoor shelter:
                    state = state * 2 + (shelter.lastClosed ? 1 : 0);

                    break;
            }
        }

        return state;
    }

    private void BuildSegments(Room room)
    {
        _segments.Clear();

        int width = room.TileWidth;
        int height = room.TileHeight;

        for (int y = 0; y <= height; ++y)
        {
            AddTileRuns(width, x => IsEdge(room, x, y - 1, x, y), x => new Vector2(x * TileSize, y * TileSize), Vector2.right);
            AddTileRuns(width, x => y < height && room.GetTile(x, y).Terrain == Room.Tile.TerrainType.Floor, x => new Vector2(x * TileSize, (y + 1) * TileSize), Vector2.right);
        }

        for (int x = 0; x <= width; ++x)
        {
            AddTileRuns(height, y => IsEdge(room, x - 1, y, x, y), y => new Vector2(x * TileSize, y * TileSize), Vector2.up);
        }

        for (int x = 0; x < width; ++x)
        {
            AddTileRuns(height, y => room.GetTile(x, y).verticalBeam, y => new Vector2((x + 0.5f) * TileSize, y * TileSize), Vector2.up);
        }

        for (int y = 0; y < height; ++y)
        {
            AddTileRuns(width, x => room.GetTile(x, y).horizontalBeam, x => new Vector2(x * TileSize, (y + 0.5f) * TileSize), Vector2.right);
        }

        for (int y = 0; y < height; ++y)
        {
            for (int x = 0; x < width; ++x)
            {
                Room.SlopeDirection slope = room.IdentifySlope(x, y);

                if (slope == Room.SlopeDirection.Broken)
                {
                    continue;
                }

                bool isFalling = slope == Room.SlopeDirection.UpRight || slope == Room.SlopeDirection.DownLeft;
                Vector2 corner = new(x * TileSize, y * TileSize);

                _segments.Add(isFalling ? (corner + new Vector2(0f, TileSize), corner + new Vector2(TileSize, 0f)) : (corner, corner + new Vector2(TileSize, TileSize)));
            }
        }

        AddSmoothTerrain(room);
    }

    private void AddTileRuns(int length, Func<int, bool> hasLine, Func<int, Vector2> positionOf, Vector2 direction)
    {
        int runStart = -1;

        for (int i = 0; i <= length; ++i)
        {
            bool isLine = i < length && hasLine(i);

            if (isLine && runStart < 0)
            {
                runStart = i;
            }

            if ((!isLine || i - runStart >= MaxSegmentTiles) && runStart >= 0)
            {
                _segments.Add((positionOf(runStart), positionOf(runStart) + direction * TileSize * (i - runStart)));
                runStart = isLine ? i : -1;
            }
        }
    }

    private static bool IsEdge(Room room, int x1, int y1, int x2, int y2)
    {
        Room.Tile first = room.GetTile(x1, y1);
        Room.Tile second = room.GetTile(x2, y2);

        return first.Terrain != Room.Tile.TerrainType.Slope && second.Terrain != Room.Tile.TerrainType.Slope && first.Solid != second.Solid;
    }

    private void AddSmoothTerrain(Room room)
    {
        if (room.terrain == null)
        {
            return;
        }

        foreach (var shape in room.terrain.terrainList)
        {
            switch (shape)
            {
                case TerrainCurve curve when float.IsNegativeInfinity(curve.bottom):
                    AddOutline(curve.collisionPoints, null);

                    break;

                case TerrainCurve curve:
                    AddOutline(curve.collisionPoints, point => new Vector2(point.x, curve.bottom));

                    break;

                case CurvedSlope slope:
                    AddOutline([.. slope.collisionPoints.Where(point => point.y > -10000f)], point => point - new Vector2(0f, slope.thickness));

                    break;

                case SuperSlope slope:
                    AddOutline([slope.pos, slope.pos2], point => point - new Vector2(0f, slope.thickness));

                    break;
            }
        }
    }

    private void AddOutline(Vector2[] top, Func<Vector2, Vector2>? bottomOf)
    {
        if (top.Length < 2)
        {
            return;
        }

        AddPolyline(top);

        if (bottomOf != null)
        {
            AddPolyline([.. top.Select(bottomOf)]);
            AddLine(top[0], bottomOf(top[0]));
            AddLine(top[top.Length - 1], bottomOf(top[top.Length - 1]));
        }
    }

    private void AddPolyline(Vector2[] points)
    {
        Vector2 start = points[0];

        for (int i = 1; i < points.Length; ++i)
        {
            if (Vector2.Distance(start, points[i]) >= TileSize || i == points.Length - 1)
            {
                AddLine(start, points[i]);
                start = points[i];
            }
        }
    }

    private void AddLine(Vector2 start, Vector2 end)
    {
        int pieces = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end) / (MaxSegmentTiles * TileSize)));

        for (int i = 0; i < pieces; ++i)
        {
            _segments.Add((Vector2.Lerp(start, end, (float)i / pieces), Vector2.Lerp(start, end, (float)(i + 1) / pieces)));
        }
    }
}
