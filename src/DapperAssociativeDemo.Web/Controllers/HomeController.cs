using System.Diagnostics;
using DapperAssociativeDemo.Data.Repositories;
using DapperAssociativeDemo.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace DapperAssociativeDemo.Web.Controllers;

public class HomeController : Controller
{
    private readonly TeamRepository _teams;
    private readonly ColorRepository _colors;

    public HomeController(TeamRepository teams, ColorRepository colors)
    {
        _teams = teams;
        _colors = colors;
    }

    public IActionResult Index()
    {
        var teams = _teams.GetAll();
        var colors = _colors.GetAll();
        return View(new HomeViewModel
        {
            TeamCount = teams.Count,
            ColorCount = colors.Count,
            LinkCount = teams.Sum(t => t.Colors.Count),
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
