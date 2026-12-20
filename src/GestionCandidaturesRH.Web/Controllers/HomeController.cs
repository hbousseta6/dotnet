using System.Diagnostics;
using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(Roles.RH)) return RedirectToAction("Index", "Dashboard");

        var dernieresOffres = await _db.Offres.AsNoTracking()
            .Where(o => o.EstActive && o.DateLimite >= DateTime.Today)
            .OrderByDescending(o => o.DatePublication)
            .Take(3)
            .ToListAsync();
        return View(dernieresOffres);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewBag.RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }
}
