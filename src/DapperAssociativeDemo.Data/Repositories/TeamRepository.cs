using Dapper;
using DapperAssociativeDemo.Data.Models;

namespace DapperAssociativeDemo.Data.Repositories;

/// <summary>Teams, with their colors read and written through TeamColors.</summary>
public class TeamRepository
{
    private readonly SqliteConnectionFactory _factory;

    public TeamRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    // Teams LEFT JOIN TeamColors LEFT JOIN Colors: one row per team/color pair,
    // or one row with NULL color columns for a team with no colors.
    private const string TeamWithColorsSql = """
        SELECT t.Id, t.Name, t.City, t.FoundedYear,
               c.Id, c.Name, c.HexCode
        FROM Teams t
        LEFT JOIN TeamColors tc ON tc.TeamId = t.Id
        LEFT JOIN Colors c ON c.Id = tc.ColorId
        """;

    public IReadOnlyList<Team> GetAll()
    {
        using var db = _factory.Open();
        return QueryTeamsWithColors(db, TeamWithColorsSql + " ORDER BY t.Name, c.Name", null);
    }

    public Team? GetById(int id)
    {
        using var db = _factory.Open();
        return QueryTeamsWithColors(db, TeamWithColorsSql + " WHERE t.Id = @id ORDER BY c.Name", new { id })
            .FirstOrDefault();
    }

    /// <summary>Inserts the team and its TeamColors rows in one transaction. Returns the new id.</summary>
    public int Create(Team team, IEnumerable<int> colorIds)
    {
        using var db = _factory.Open();
        using var tx = db.BeginTransaction();

        var id = (int)db.ExecuteScalar<long>(
            "INSERT INTO Teams (Name, City, FoundedYear) VALUES (@Name, @City, @FoundedYear); SELECT last_insert_rowid();",
            team, tx);

        InsertLinks(db, tx, id, colorIds);
        tx.Commit();
        team.Id = id;
        return id;
    }

    /// <summary>Updates the team and replaces its TeamColors rows. Returns false if the team doesn't exist.</summary>
    public bool Update(Team team, IEnumerable<int> colorIds)
    {
        using var db = _factory.Open();
        using var tx = db.BeginTransaction();

        var rows = db.Execute(
            "UPDATE Teams SET Name = @Name, City = @City, FoundedYear = @FoundedYear WHERE Id = @Id",
            team, tx);
        if (rows == 0)
        {
            return false;
        }

        db.Execute("DELETE FROM TeamColors WHERE TeamId = @Id", new { team.Id }, tx);
        InsertLinks(db, tx, team.Id, colorIds);
        tx.Commit();
        return true;
    }

    /// <summary>Deletes the team. Its TeamColors rows go with it (ON DELETE CASCADE); the colors stay.</summary>
    public bool Delete(int id)
    {
        using var db = _factory.Open();
        return db.Execute("DELETE FROM Teams WHERE Id = @id", new { id }) > 0;
    }

    public bool NameExists(string name, int? exceptId = null)
    {
        using var db = _factory.Open();
        return db.ExecuteScalar<long>(
            "SELECT COUNT(*) FROM Teams WHERE Name = @name COLLATE NOCASE AND (@exceptId IS NULL OR Id <> @exceptId)",
            new { name = name.Trim(), exceptId }) > 0;
    }

    internal static void InsertLinks(System.Data.IDbConnection db, System.Data.IDbTransaction tx, int teamId, IEnumerable<int> colorIds)
    {
        // Dapper runs the statement once per item in the list.
        var links = colorIds.Distinct().Select(colorId => new TeamColor { TeamId = teamId, ColorId = colorId }).ToList();
        if (links.Count > 0)
        {
            db.Execute("INSERT INTO TeamColors (TeamId, ColorId) VALUES (@TeamId, @ColorId)", links, tx);
        }
    }

    private static List<Team> QueryTeamsWithColors(System.Data.IDbConnection db, string sql, object? param)
    {
        // Dapper multi-mapping: each row maps to a Team and a Color (split at the second "Id").
        // The dictionary folds the repeated team rows into one Team with a list of Colors.
        var lookup = new Dictionary<int, Team>();
        db.Query<Team, Color?, Team>(
            sql,
            (team, color) =>
            {
                if (!lookup.TryGetValue(team.Id, out var existing))
                {
                    existing = team;
                    lookup.Add(team.Id, existing);
                }
                if (color is not null && color.Id != 0)
                {
                    existing.Colors.Add(color);
                }
                return existing;
            },
            param,
            splitOn: "Id");
        return lookup.Values.ToList();
    }
}
