using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.AI;

public sealed class FlowField
{
    private readonly int _width;
    private readonly int _height;
    private readonly float[] _integration;
    private readonly Vec2[] _directions;
    private int _builtGridVersion = -1;
    private GridPos _builtTarget;
    private int _winMinX;
    private int _winMaxX;
    private int _winMinY;
    private int _winMaxY;

    public int WindowRadius { get; set; } = 56;
    public int RebuildCount { get; private set; }

    private static readonly GridPos[] Neighbors4 =
    [
        new(1, 0), new(-1, 0), new(0, 1), new(0, -1)
    ];

    public FlowField(WorldGrid grid)
    {
        _width = grid.Width;
        _height = grid.Height;
        _integration = new float[_width * _height];
        _directions = new Vec2[_width * _height];
        _winMinX = 0;
        _winMaxX = _width - 1;
        _winMinY = 0;
        _winMaxY = _height - 1;
        Array.Fill(_integration, float.PositiveInfinity);
    }

    public void EnsureUpdated(WorldGrid grid, GridPos target)
    {
        if (_builtGridVersion == grid.GridVersion && _builtTarget == target)
        {
            return;
        }

        Rebuild(grid, target);
    }

    public void Rebuild(WorldGrid grid, GridPos target, bool fullMap = false) =>
        RebuildWithHeat(grid, target, null, 0f, fullMap);

    public void RebuildWithHeat(WorldGrid grid, GridPos target, InfluenceMap? heatMap, float heatWeight, bool fullMap = false)
    {
        RebuildCount++;
        _builtGridVersion = grid.GridVersion;
        _builtTarget = target;

        // Clear only previous active window to keep 384x384+ rebuilds fast
        for (var y = _winMinY; y <= _winMaxY; y++)
        {
            var rowStart = y * _width + _winMinX;
            var rowLen = _winMaxX - _winMinX + 1;
            Array.Fill(_integration, float.PositiveInfinity, rowStart, rowLen);
            Array.Fill(_directions, Vec2.Zero, rowStart, rowLen);
        }

        if (!grid.InBounds(target.X, target.Y))
        {
            return;
        }

        var useWindow = !fullMap && (_width > WindowRadius * 2 + 2 || _height > WindowRadius * 2 + 2);
        var minX = useWindow ? System.Math.Max(0, target.X - WindowRadius) : 0;
        var maxX = useWindow ? System.Math.Min(_width - 1, target.X + WindowRadius) : _width - 1;
        var minY = useWindow ? System.Math.Max(0, target.Y - WindowRadius) : 0;
        var maxY = useWindow ? System.Math.Min(_height - 1, target.Y + WindowRadius) : _height - 1;
        _winMinX = minX; _winMaxX = maxX;
        _winMinY = minY; _winMaxY = maxY;

        var pq = new PriorityQueue<GridPos, float>();
        var targetIdx = Index(target.X, target.Y);
        _integration[targetIdx] = 0f;
        pq.Enqueue(target, 0f);

        while (pq.TryDequeue(out var current, out var curCost))
        {
            var curIdx = Index(current.X, current.Y);
            if (curCost > _integration[curIdx])
            {
                continue;
            }

            foreach (var off in Neighbors4)
            {
                var next = current + off;
                if (next.X < minX || next.X > maxX || next.Y < minY || next.Y > maxY || grid.IsTerrainSolid(next.X, next.Y))
                {
                    continue;
                }

                var enterCost = grid.GetBreakCost(next.X, next.Y);
                if (!float.IsFinite(enterCost))
                {
                    continue;
                }

                if (heatMap is not null && heatWeight > 0f)
                {
                    enterCost += heatWeight * heatMap.GetHeat(next.X, next.Y);
                }

                var nextCost = curCost + enterCost;
                var nextIdx = Index(next.X, next.Y);
                if (nextCost < _integration[nextIdx])
                {
                    _integration[nextIdx] = nextCost;
                    pq.Enqueue(next, nextCost);
                }
            }
        }

        for (var y = minY; y <= maxY; y++)
        {
            for (var x = minX; x <= maxX; x++)
            {
                var idx = Index(x, y);
                if (!float.IsFinite(_integration[idx]) || (x == target.X && y == target.Y))
                {
                    continue;
                }

                var bestCost = _integration[idx];
                var bestDir = Vec2.Zero;

                foreach (var off in Neighbors4)
                {
                    var nx = x + off.X;
                    var ny = y + off.Y;
                    if (nx < minX || nx > maxX || ny < minY || ny > maxY) continue;

                    var nCost = _integration[Index(nx, ny)];
                    if (nCost < bestCost)
                    {
                        bestCost = nCost;
                        bestDir = new Vec2(off.X, off.Y).Normalized();
                    }
                }

                _directions[idx] = bestDir;
            }
        }
    }

    public float GetIntegrationCost(int x, int y)
    {
        if (x < 0 || y < 0 || x >= _width || y >= _height)
        {
            return float.PositiveInfinity;
        }

        return _integration[Index(x, y)];
    }

    public Vec2 SampleDirection(GridPos pos)
    {
        if (pos.X < 0 || pos.Y < 0 || pos.X >= _width || pos.Y >= _height)
        {
            return Vec2.Zero;
        }

        return _directions[Index(pos.X, pos.Y)];
    }

    public Vec2 SampleDirection(WorldGrid grid, Vec2 worldPos) =>
        SampleDirection(grid.WorldToGrid(worldPos));

    private int Index(int x, int y) => y * _width + x;
}
