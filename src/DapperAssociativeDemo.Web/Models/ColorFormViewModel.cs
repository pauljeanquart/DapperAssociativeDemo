using System.ComponentModel.DataAnnotations;
using DapperAssociativeDemo.Data.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DapperAssociativeDemo.Web.Models;

/// <summary>Create/Edit form for a color, with check boxes for the teams that use it.</summary>
public class ColorFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(40)]
    public string Name { get; set; } = "";

    [Required, Display(Name = "Hex code")]
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Use a hex code like #1E90FF.")]
    public string HexCode { get; set; } = "#000000";

    /// <summary>The ticked teams; saved as TeamColors rows.</summary>
    public List<int> SelectedTeamIds { get; set; } = new();

    /// <summary>Every team, for the check boxes. Not posted back.</summary>
    [ValidateNever]
    public IReadOnlyList<Team> AllTeams { get; set; } = Array.Empty<Team>();

    public static ColorFormViewModel From(Color color) => new()
    {
        Id = color.Id,
        Name = color.Name,
        HexCode = color.HexCode,
        SelectedTeamIds = color.Teams.Select(t => t.Id).ToList(),
    };

    public Color ToColor() => new()
    {
        Id = Id,
        Name = Name.Trim(),
        HexCode = HexCode.Trim().ToUpperInvariant(),
    };
}
