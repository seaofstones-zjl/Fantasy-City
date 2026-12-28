using Godot;
using RainyNightDefense.Core.Config;

namespace RainyNightDefense.Game;

public sealed class GodotDataSource : IDataSource
{
    private readonly string _resRoot;

    public GodotDataSource(string resRoot = "res://Data")
    {
        _resRoot = resRoot.TrimEnd('/');
    }

    public string ReadText(string relativePath)
    {
        var fullResPath = $"{_resRoot}/{relativePath.Replace('\\', '/').TrimStart('/')}";
        using var file = Godot.FileAccess.Open(fullResPath, Godot.FileAccess.ModeFlags.Read);
        if (file is null)
        {
            var err = Godot.FileAccess.GetOpenError();
            throw new IOException($"Failed to open '{fullResPath}' via Godot FileAccess: {err}");
        }

        return file.GetAsText();
    }

    public bool Exists(string relativePath)
    {
        var fullResPath = $"{_resRoot}/{relativePath.Replace('\\', '/').TrimStart('/')}";
        return Godot.FileAccess.FileExists(fullResPath);
    }
}
