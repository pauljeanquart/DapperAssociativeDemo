namespace DapperAssociativeDemo.Data.Models;

/// <summary>A color. The teams that use it come from the TeamColors associative table.</summary>
public class Color
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>Hex code such as #1E90FF.</summary>
    public string HexCode { get; set; } = "#000000";

    /// <summary>Filled from TeamColors when a query asks for it.</summary>
    public List<Team> Teams { get; set; } = new();
}
