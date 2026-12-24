using DapperAssociativeDemo.Data.Repositories;
using DapperAssociativeDemo.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace DapperAssociativeDemo.Web.Controllers;

public class ColorsController : Controller
{
    private readonly ColorRepository _colors;
    private readonly TeamRepository _teams;

    public ColorsController(ColorRepository colors, TeamRepository teams)
    {
        _colors = colors;
        _teams = teams;
    }

    public IActionResult Index() => View(_colors.GetAll());

    public IActionResult Details(int id)
    {
        var color = _colors.GetById(id);
        return color is null ? NotFound() : View(color);
    }

    public IActionResult Create() => View(WithTeams(new ColorFormViewModel()));

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(ColorFormViewModel form)
    {
        CheckName(form);
        if (!ModelState.IsValid)
        {
            return View(WithTeams(form));
        }

        var id = _colors.Create(form.ToColor(), form.SelectedTeamIds);
        TempData["Message"] = $"Added {form.Name.Trim()}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public IActionResult Edit(int id)
    {
        var color = _colors.GetById(id);
        return color is null ? NotFound() : View(WithTeams(ColorFormViewModel.From(color)));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(int id, ColorFormViewModel form)
    {
        if (id != form.Id)
        {
            return BadRequest();
        }

        CheckName(form);
        if (!ModelState.IsValid)
        {
            return View(WithTeams(form));
        }

        if (!_colors.Update(form.ToColor(), form.SelectedTeamIds))
        {
            return NotFound();
        }

        TempData["Message"] = $"Saved {form.Name.Trim()}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public IActionResult Delete(int id)
    {
        var color = _colors.GetById(id);
        return color is null ? NotFound() : View(color);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        var color = _colors.GetById(id);
        if (color is null || !_colors.Delete(id))
        {
            return NotFound();
        }

        TempData["Message"] = $"Deleted {color.Name}.";
        return RedirectToAction(nameof(Index));
    }

    private void CheckName(ColorFormViewModel form)
    {
        if (!string.IsNullOrWhiteSpace(form.Name) && _colors.NameExists(form.Name, form.Id == 0 ? null : form.Id))
        {
            ModelState.AddModelError(nameof(form.Name), "A color with this name already exists.");
        }
    }

    private ColorFormViewModel WithTeams(ColorFormViewModel form)
    {
        form.AllTeams = _teams.GetAll();
        return form;
    }
}
