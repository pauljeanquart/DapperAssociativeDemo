using DapperAssociativeDemo.Data;

namespace DapperAssociativeDemo.Tests;

/// <summary>A throwaway SQLite file per test, deleted afterwards.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"teamcolors-{Guid.NewGuid():N}.db");

    public TestDatabase(bool seed = false)
    {
        // Pooling off so the file can be deleted at the end.
        Factory = new SqliteConnectionFactory($"Data Source={_path};Pooling=False");
        new DatabaseInitializer(Factory).Initialize(seed);
    }

    public SqliteConnectionFactory Factory { get; }

    public void Dispose()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }
}
