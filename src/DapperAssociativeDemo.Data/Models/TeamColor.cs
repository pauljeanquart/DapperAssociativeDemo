namespace DapperAssociativeDemo.Data.Models;

/// <summary>One row of the TeamColors associative table: links a team to a color.</summary>
public class TeamColor
{
    public int TeamId { get; set; }
    public int ColorId { get; set; }
}
