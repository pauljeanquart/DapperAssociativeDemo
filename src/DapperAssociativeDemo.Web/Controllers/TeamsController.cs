using DapperAssociativeDemo.Data.Models;
using DapperAssociativeDemo.Data.Repositories;
using DapperAssociativeDemo.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace DapperAssociativeDemo.Web.Controllers;

public class TeamsController : Controller
{
    private readonly TeamRepository _teams;
    private readonly ColorRepository _colors;

    public TeamsController(TeamRepository teams, ColorRepository colors)
    {
        _teams = teams;
        _colors = colors;
    }

    public IActionResult Index() => View(_teams.GetAll());

    public IActionResult Details(int id)
    {
        var team = _teams.GetById(id);
        return team is null ? NotFound() : View(team);
    }

    public IActionResult Create() => View(WithColors(new TeamFormViewModel()));

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(TeamFormViewModel form)
    {
        CheckName(form);
        if (!ModelState.IsValid)
        {
            return View(WithColors(form));
        }

        var id = _teams.Create(form.ToTeam(), form.SelectedColorIds);
        TempData["Message"] = $"Added {form.Name.Trim()}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public IActionResult Edit(int id)
    {
        var team = _teams.GetById(id);
        return team is null ? NotFound() : View(WithColors(TeamFormViewModel.From(team)));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(int id, TeamFormViewModel form)
    {
        if (id != form.Id)
        {
            return BadRequest();
        }

        CheckName(form);
        if (!ModelState.IsValid)
        {
            return View(WithColors(form));
        }

        if (!_teams.Update(form.ToTeam(), form.SelectedColorIds))
        {
            return NotFound();
        }

        TempData["Message"] = $"Saved {form.Name.Trim()}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public IActionResult Delete(int id)
    {
        var team = _teams.GetById(id);
        return team is null ? NotFound() : View(team);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        var team = _teams.GetById(id);
        if (team is null || !_teams.Delete(id))
        {
            return NotFound();
        }

        TempData["Message"] = $"Deleted {team.Name}.";
        return RedirectToAction(nameof(Index));
    }

    private void CheckName(TeamFormViewModel form)
    {
        if (!string.IsNullOrWhiteSpace(form.Name) && _teams.NameExists(form.Name, form.Id == 0 ? null : form.Id))
        {
            ModelState.AddModelError(nameof(form.Name), "A team with this name already exists.");
        }
    }

    private TeamFormViewModel WithColors(TeamFormViewModel form)
    {
        form.AllColors = _colors.GetAll();
        return form;
    }
}
