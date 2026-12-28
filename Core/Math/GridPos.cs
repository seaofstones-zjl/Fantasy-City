namespace RainyNightDefense.Core.Math;

public readonly record struct GridPos(int X, int Y)
{
    public static GridPos operator +(GridPos a, GridPos b) => new(a.X + b.X, a.Y + b.Y);
    public static GridPos operator -(GridPos a, GridPos b) => new(a.X - b.X, a.Y - b.Y);

    public int ManhattanDistanceTo(GridPos other) =>
        System.Math.Abs(X - other.X) + System.Math.Abs(Y - other.Y);
}
