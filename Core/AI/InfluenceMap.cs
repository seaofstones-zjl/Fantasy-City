using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.AI;

public sealed class InfluenceMap
{
    private const float DecayTimeConstantSeconds = 5.5f;
    private const float MaxHeat = 12.0f;
    private const float HeatBlendGain = 0.42f;
    private const float SignificantThreshold = 0.25f;

    private readonly int _width;
    private readonly int _height;
    private readonly float[] _rawHeat;
    private readonly float[] _emaHeat;
    private readonly bool[] _isActive;
    private readonly List<int> _activeIndices = [];

    public bool HasSignificantHeat { get; private set; }
    public float PeakHeat { get; private set; }

    public InfluenceMap(int width, int height)
    {
        _width = width;
        _height = height;
        _rawHeat = new float[width * height];
        _emaHeat = new float[width * height];
        _isActive = new bool[width * height];
    }

    public void RecordFireLine(WorldGrid grid, Vec2 origin, Vec2 endPoint, float weight = 1.0f)
    {
        var diff = endPoint - origin;
        var len = diff.Length;
        if (len < 0.1f || weight <= 0f)
        {
            StampWorld(grid, origin, weight);
            return;
        }

        var steps = System.Math.Max(1, (int)MathF.Ceiling(len / 1.5f));
        for (var i = 0; i <= steps; i++)
        {
            var t = i / (float)steps;
            StampWorld(grid, Vec2.Lerp(origin, endPoint, t), weight);
        }
    }

    public void RecordKillHotspot(WorldGrid grid, Vec2 worldPos, float weight = 2.2f) =>
        StampWorld(grid, worldPos, weight);

    public void StepEmaDecay(float dt)
    {
        if (dt <= 0f) return;
        var decay = MathF.Exp(-dt / DecayTimeConstantSeconds);
        var maxVal = 0f;

        for (var i = _activeIndices.Count - 1; i >= 0; i--)
        {
            var idx = _activeIndices[i];
            var next = _emaHeat[idx] * decay + _rawHeat[idx] * HeatBlendGain;
            if (next > MaxHeat) next = MaxHeat;
            _rawHeat[idx] = 0f;
            if (next < 0.01f)
            {
                _emaHeat[idx] = 0f;
                _isActive[idx] = false;
                var last = _activeIndices.Count - 1;
                _activeIndices[i] = _activeIndices[last];
                _activeIndices.RemoveAt(last);
            }
            else
            {
                _emaHeat[idx] = next;
                if (next > maxVal) maxVal = next;
            }
        }

        PeakHeat = maxVal;
        HasSignificantHeat = maxVal >= SignificantThreshold;
    }

    public float GetHeat(int x, int y)
    {
        if (x < 0 || y < 0 || x >= _width || y >= _height) return 0f;
        return _emaHeat[Index(x, y)];
    }

    public float SampleHeat(WorldGrid grid, Vec2 worldPos)
    {
        var gp = grid.WorldToGrid(worldPos);
        return GetHeat(gp.X, gp.Y);
    }

    public void Clear()
    {
        Array.Clear(_rawHeat);
        Array.Clear(_emaHeat);
        Array.Clear(_isActive);
        _activeIndices.Clear();
        PeakHeat = 0f;
        HasSignificantHeat = false;
    }

    private void StampWorld(WorldGrid grid, Vec2 worldPos, float weight)
    {
        var gp = grid.WorldToGrid(worldPos);
        AddRaw(gp.X, gp.Y, weight);
        var neighbor = weight * 0.45f;
        AddRaw(gp.X + 1, gp.Y, neighbor);
        AddRaw(gp.X - 1, gp.Y, neighbor);
        AddRaw(gp.X, gp.Y + 1, neighbor);
        AddRaw(gp.X, gp.Y - 1, neighbor);
    }

    private void AddRaw(int x, int y, float amount)
    {
        if (x < 0 || y < 0 || x >= _width || y >= _height) return;
        var idx = Index(x, y);
        _rawHeat[idx] = System.Math.Min(MaxHeat * 2f, _rawHeat[idx] + amount);
        if (!_isActive[idx])
        {
            _isActive[idx] = true;
            _activeIndices.Add(idx);
        }
    }

    private int Index(int x, int y) => y * _width + x;
}
