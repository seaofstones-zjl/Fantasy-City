namespace RainyNightDefense.Core.Config;

public interface IDataSource
{
    string ReadText(string relativePath);
    bool Exists(string relativePath);
}

public sealed class FileSystemDataSource : IDataSource
{
    private readonly string _baseDirectory;

    public FileSystemDataSource(string baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory))
        {
            throw new ArgumentException("Base directory cannot be empty.", nameof(baseDirectory));
        }

        _baseDirectory = Path.GetFullPath(baseDirectory);
    }

    public string ReadText(string relativePath)
    {
        var fullPath = ResolvePath(relativePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Data file not found: {relativePath}", fullPath);
        }

        return File.ReadAllText(fullPath);
    }

    public bool Exists(string relativePath)
    {
        return File.Exists(ResolvePath(relativePath));
    }

    private string ResolvePath(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);
        return Path.Combine(_baseDirectory, normalized);
    }
}
