using Dapper;
using DapperAssociativeDemo.Data.Models;

namespace DapperAssociativeDemo.Data.Repositories;

/// <summary>Colors, with the teams that use them read and written through TeamColors.</summary>
public class ColorRepository
{
    private readonly SqliteConnectionFactory _factory;

    public ColorRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    private const string ColorWithTeamsSql = """
        SELECT c.Id, c.Name, c.HexCode,
               t.Id, t.Name, t.City, t.FoundedYear
        FROM Colors c
        LEFT JOIN TeamColors tc ON tc.ColorId = c.Id
        LEFT JOIN Teams t ON t.Id = tc.TeamId
        """;

    public IReadOnlyList<Color> GetAll()
    {
        using var db = _factory.Open();
        return QueryColorsWithTeams(db, ColorWithTeamsSql + " ORDER BY c.Name, t.Name", null);
    }

    public Color? GetById(int id)
    {
        using var db = _factory.Open();
        return QueryColorsWithTeams(db, ColorWithTeamsSql + " WHERE c.Id = @id ORDER BY t.Name", new { id })
            .FirstOrDefault();
    }

    /// <summary>Inserts the color and its TeamColors rows in one transaction. Returns the new id.</summary>
    public int Create(Color color, IEnumerable<int> teamIds)
    {
        using var db = _factory.Open();
        using var tx = db.BeginTransaction();

        var id = (int)db.ExecuteScalar<long>(
            "INSERT INTO Colors (Name, HexCode) VALUES (@Name, @HexCode); SELECT last_insert_rowid();",
            color, tx);

        InsertLinks(db, tx, id, teamIds);
        tx.Commit();
        color.Id = id;
        return id;
    }

    /// <summary>Updates the color and replaces its TeamColors rows. Returns false if the color doesn't exist.</summary>
    public bool Update(Color color, IEnumerable<int> teamIds)
    {
        using var db = _factory.Open();
        using var tx = db.BeginTransaction();

        var rows = db.Execute("UPDATE Colors SET Name = @Name, HexCode = @HexCode WHERE Id = @Id", color, tx);
        if (rows == 0)
        {
            return false;
        }

        db.Execute("DELETE FROM TeamColors WHERE ColorId = @Id", new { color.Id }, tx);
        InsertLinks(db, tx, color.Id, teamIds);
        tx.Commit();
        return true;
    }

    /// <summary>Deletes the color. Its TeamColors rows go with it (ON DELETE CASCADE); the teams stay.</summary>
    public bool Delete(int id)
    {
        using var db = _factory.Open();
        return db.Execute("DELETE FROM Colors WHERE Id = @id", new { id }) > 0;
    }

    public bool NameExists(string name, int? exceptId = null)
    {
        using var db = _factory.Open();
        return db.ExecuteScalar<long>(
            "SELECT COUNT(*) FROM Colors WHERE Name = @name COLLATE NOCASE AND (@exceptId IS NULL OR Id <> @exceptId)",
            new { name = name.Trim(), exceptId }) > 0;
    }

    private static void InsertLinks(System.Data.IDbConnection db, System.Data.IDbTransaction tx, int colorId, IEnumerable<int> teamIds)
    {
        var links = teamIds.Distinct().Select(teamId => new TeamColor { TeamId = teamId, ColorId = colorId }).ToList();
        if (links.Count > 0)
        {
            db.Execute("INSERT INTO TeamColors (TeamId, ColorId) VALUES (@TeamId, @ColorId)", links, tx);
        }
    }

    private static List<Color> QueryColorsWithTeams(System.Data.IDbConnection db, string sql, object? param)
    {
        var lookup = new Dictionary<int, Color>();
        db.Query<Color, Team?, Color>(
            sql,
            (color, team) =>
            {
                if (!lookup.TryGetValue(color.Id, out var existing))
                {
                    existing = color;
                    lookup.Add(color.Id, existing);
                }
                if (team is not null && team.Id != 0)
                {
                    existing.Teams.Add(team);
                }
                return existing;
            },
            param,
            splitOn: "Id");
        return lookup.Values.ToList();
    }
}
