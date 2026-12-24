using Dapper;

namespace DapperAssociativeDemo.Data;

/// <summary>Creates the tables if they are missing and seeds sample data into an empty database.</summary>
public class DatabaseInitializer
{
    private readonly SqliteConnectionFactory _factory;

    public DatabaseInitializer(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public const string Schema = """
        CREATE TABLE IF NOT EXISTS Teams (
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            Name        TEXT    NOT NULL UNIQUE COLLATE NOCASE,
            City        TEXT    NULL,
            FoundedYear INTEGER NULL
        );

        CREATE TABLE IF NOT EXISTS Colors (
            Id      INTEGER PRIMARY KEY AUTOINCREMENT,
            Name    TEXT    NOT NULL UNIQUE COLLATE NOCASE,
            HexCode TEXT    NOT NULL
        );

        -- The associative (join) table: one row per team/color pair.
        -- Deleting a team or a color removes its links, not the other side.
        CREATE TABLE IF NOT EXISTS TeamColors (
            TeamId  INTEGER NOT NULL REFERENCES Teams(Id)  ON DELETE CASCADE,
            ColorId INTEGER NOT NULL REFERENCES Colors(Id) ON DELETE CASCADE,
            PRIMARY KEY (TeamId, ColorId)
        );

        CREATE INDEX IF NOT EXISTS IX_TeamColors_ColorId ON TeamColors(ColorId);
        """;

    public void Initialize(bool seed = true)
    {
        using var db = _factory.Open();
        db.Execute(Schema);

        if (!seed || db.ExecuteScalar<long>("SELECT COUNT(*) FROM Teams") > 0)
        {
            return;
        }

        using var tx = db.BeginTransaction();

        var colors = new (string Name, string Hex)[]
        {
            ("Crimson", "#DC143C"),
            ("Navy", "#1F2A5A"),
            ("Gold", "#FFC72C"),
            ("Forest Green", "#228B22"),
            ("Silver", "#A7A9AC"),
            ("Black", "#111111"),
            ("White", "#FFFFFF"),
            ("Orange", "#FF7F11"),
            ("Teal", "#008080"),
            ("Purple", "#5B2C83"),
            ("Sky Blue", "#5DADE2"),
            ("Maroon", "#7B1E2B"),
        };
        foreach (var (name, hex) in colors)
        {
            db.Execute("INSERT INTO Colors (Name, HexCode) VALUES (@name, @hex)", new { name, hex }, tx);
        }

        var teams = new (string Name, string City, int Founded, string[] Colors)[]
        {
            ("Harbor Herons", "Port Calder", 1952, new[] { "Navy", "White", "Sky Blue" }),
            ("Ridgeline Rams", "Ashford Falls", 1961, new[] { "Forest Green", "Gold" }),
            ("Copper Valley Comets", "Copper Valley", 1978, new[] { "Orange", "Black" }),
            ("Lakeside Lynx", "Mirror Lake", 1985, new[] { "Teal", "Silver", "Black" }),
            ("Prairie Thunder", "Wheatland", 1990, new[] { "Purple", "Gold" }),
            ("Northgate Knights", "Northgate", 1947, new[] { "Maroon", "Silver" }),
            ("Sunset Coast Gulls", "Bayview", 2003, new[] { "Orange", "Sky Blue", "White" }),
            ("Iron Hill Foxes", "Iron Hill", 1969, new[] { "Crimson", "Black" }),
        };
        foreach (var t in teams)
        {
            var teamId = db.ExecuteScalar<long>(
                "INSERT INTO Teams (Name, City, FoundedYear) VALUES (@Name, @City, @Founded); SELECT last_insert_rowid();",
                new { t.Name, t.City, t.Founded }, tx);

            foreach (var colorName in t.Colors)
            {
                db.Execute(
                    "INSERT INTO TeamColors (TeamId, ColorId) SELECT @teamId, Id FROM Colors WHERE Name = @colorName",
                    new { teamId, colorName }, tx);
            }
        }

        tx.Commit();
    }
}
