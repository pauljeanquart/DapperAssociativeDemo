using Dapper;
using DapperAssociativeDemo.Data;
using DapperAssociativeDemo.Data.Models;
using DapperAssociativeDemo.Data.Repositories;

namespace DapperAssociativeDemo.Tests;

public class RepositoryTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly TeamRepository _teams;
    private readonly ColorRepository _colors;

    public RepositoryTests()
    {
        _teams = new TeamRepository(_db.Factory);
        _colors = new ColorRepository(_db.Factory);
    }

    public void Dispose() => _db.Dispose();

    private int AddColor(string name, string hex = "#123456") =>
        _colors.Create(new Color { Name = name, HexCode = hex }, Array.Empty<int>());

    private long LinkCount()
    {
        using var db = _db.Factory.Open();
        return db.ExecuteScalar<long>("SELECT COUNT(*) FROM TeamColors");
    }

    [Fact]
    public void Create_team_with_colors_writes_TeamColors_rows()
    {
        var red = AddColor("Red");
        var blue = AddColor("Blue");

        var id = _teams.Create(new Team { Name = "Testers", City = "Unit", FoundedYear = 2000 }, new[] { red, blue });

        var team = _teams.GetById(id)!;
        Assert.Equal("Testers", team.Name);
        Assert.Equal(2000, team.FoundedYear);
        Assert.Equal(new[] { "Blue", "Red" }, team.Colors.Select(c => c.Name));
        Assert.Equal(2, LinkCount());
    }

    [Fact]
    public void Team_without_colors_is_listed_with_empty_color_list()
    {
        _teams.Create(new Team { Name = "Plain" }, Array.Empty<int>());

        var team = Assert.Single(_teams.GetAll());
        Assert.Empty(team.Colors);
    }

    [Fact]
    public void GetAll_folds_join_rows_into_one_team_each()
    {
        var a = AddColor("A");
        var b = AddColor("B");
        var c = AddColor("C");
        _teams.Create(new Team { Name = "One" }, new[] { a, b, c });
        _teams.Create(new Team { Name = "Two" }, new[] { a });

        var teams = _teams.GetAll();

        Assert.Equal(new[] { "One", "Two" }, teams.Select(t => t.Name));
        Assert.Equal(3, teams[0].Colors.Count);
        Assert.Single(teams[1].Colors);
    }

    [Fact]
    public void Update_team_replaces_its_colors()
    {
        var red = AddColor("Red");
        var blue = AddColor("Blue");
        var green = AddColor("Green");
        var id = _teams.Create(new Team { Name = "Movers" }, new[] { red, blue });

        var ok = _teams.Update(new Team { Id = id, Name = "Movers FC", City = "Here" }, new[] { blue, green });

        Assert.True(ok);
        var team = _teams.GetById(id)!;
        Assert.Equal("Movers FC", team.Name);
        Assert.Equal(new[] { "Blue", "Green" }, team.Colors.Select(c => c.Name));
    }

    [Fact]
    public void Update_missing_team_returns_false()
    {
        Assert.False(_teams.Update(new Team { Id = 999, Name = "Ghost" }, Array.Empty<int>()));
    }

    [Fact]
    public void Duplicate_color_ids_are_saved_once()
    {
        var red = AddColor("Red");
        var id = _teams.Create(new Team { Name = "Dupes" }, new[] { red, red });

        Assert.Single(_teams.GetById(id)!.Colors);
    }

    [Fact]
    public void Deleting_a_team_removes_its_links_but_keeps_the_colors()
    {
        var red = AddColor("Red");
        var id = _teams.Create(new Team { Name = "Gone" }, new[] { red });

        Assert.True(_teams.Delete(id));

        Assert.Null(_teams.GetById(id));
        Assert.Equal(0, LinkCount());
        Assert.NotNull(_colors.GetById(red));
        Assert.Empty(_colors.GetById(red)!.Teams);
    }

    [Fact]
    public void Deleting_a_color_removes_its_links_but_keeps_the_teams()
    {
        var red = AddColor("Red");
        var blue = AddColor("Blue");
        var id = _teams.Create(new Team { Name = "Stays" }, new[] { red, blue });

        Assert.True(_colors.Delete(red));

        Assert.Equal(new[] { "Blue" }, _teams.GetById(id)!.Colors.Select(c => c.Name));
        Assert.Equal(1, LinkCount());
    }

    [Fact]
    public void Color_create_and_update_link_teams_from_the_color_side()
    {
        var t1 = _teams.Create(new Team { Name = "Alpha" }, Array.Empty<int>());
        var t2 = _teams.Create(new Team { Name = "Beta" }, Array.Empty<int>());

        var colorId = _colors.Create(new Color { Name = "Teal", HexCode = "#008080" }, new[] { t1 });
        Assert.Equal(new[] { "Alpha" }, _colors.GetById(colorId)!.Teams.Select(t => t.Name));

        Assert.True(_colors.Update(new Color { Id = colorId, Name = "Deep Teal", HexCode = "#006060" }, new[] { t2 }));

        var color = _colors.GetById(colorId)!;
        Assert.Equal("Deep Teal", color.Name);
        Assert.Equal(new[] { "Beta" }, color.Teams.Select(t => t.Name));
        Assert.Empty(_teams.GetById(t1)!.Colors);
        Assert.Equal(new[] { "Deep Teal" }, _teams.GetById(t2)!.Colors.Select(c => c.Name));
    }

    [Fact]
    public void Linking_to_a_missing_color_fails_and_rolls_back_the_team()
    {
        Assert.ThrowsAny<Exception>(() => _teams.Create(new Team { Name = "Broken" }, new[] { 12345 }));

        Assert.Empty(_teams.GetAll());
    }

    [Fact]
    public void NameExists_ignores_case_and_the_row_being_edited()
    {
        var id = _teams.Create(new Team { Name = "Harbor" }, Array.Empty<int>());

        Assert.True(_teams.NameExists("harbor"));
        Assert.False(_teams.NameExists("Harbor", exceptId: id));
        Assert.False(_teams.NameExists("Other"));

        var colorId = AddColor("Gold");
        Assert.True(_colors.NameExists(" GOLD "));
        Assert.False(_colors.NameExists("Gold", exceptId: colorId));
    }
}

public class SeedTests
{
    [Fact]
    public void Seed_adds_teams_colors_and_links_once()
    {
        using var db = new TestDatabase(seed: true);
        var teams = new TeamRepository(db.Factory).GetAll();
        var colors = new ColorRepository(db.Factory).GetAll();

        Assert.Equal(8, teams.Count);
        Assert.Equal(12, colors.Count);
        Assert.All(teams, t => Assert.NotEmpty(t.Colors));

        // Running the initializer again leaves the data alone.
        new DatabaseInitializer(db.Factory).Initialize();
        Assert.Equal(8, new TeamRepository(db.Factory).GetAll().Count);
    }
}
