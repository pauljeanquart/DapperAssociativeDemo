namespace DapperAssociativeDemo.Data.Models;

/// <summary>A team. Its colors come from the TeamColors associative table.</summary>
public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? City { get; set; }
    public int? FoundedYear { get; set; }

    /// <summary>Filled from TeamColors when a query asks for it.</summary>
    public List<Color> Colors { get; set; } = new();
}
