using System.ComponentModel.DataAnnotations;
using DapperAssociativeDemo.Data.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DapperAssociativeDemo.Web.Models;

/// <summary>Create/Edit form for a team, with check boxes for its colors.</summary>
public class TeamFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = "";

    [StringLength(60)]
    public string? City { get; set; }

    [Display(Name = "Founded")]
    [Range(1800, 2100)]
    public int? FoundedYear { get; set; }

    /// <summary>The ticked colors; saved as TeamColors rows.</summary>
    public List<int> SelectedColorIds { get; set; } = new();

    /// <summary>Every color, for the check boxes. Not posted back.</summary>
    [ValidateNever]
    public IReadOnlyList<Color> AllColors { get; set; } = Array.Empty<Color>();

    public static TeamFormViewModel From(Team team) => new()
    {
        Id = team.Id,
        Name = team.Name,
        City = team.City,
        FoundedYear = team.FoundedYear,
        SelectedColorIds = team.Colors.Select(c => c.Id).ToList(),
    };

    public Team ToTeam() => new()
    {
        Id = Id,
        Name = Name.Trim(),
        City = string.IsNullOrWhiteSpace(City) ? null : City.Trim(),
        FoundedYear = FoundedYear,
    };
}
