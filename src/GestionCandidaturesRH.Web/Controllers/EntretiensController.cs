using System.Security.Claims;
using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.Services;
using GestionCandidaturesRH.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Controllers;

[Authorize]
public class EntretiensController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IEntretienService _entretiens;

    public EntretiensController(ApplicationDbContext db, IEntretienService entretiens)
    {
        _db = db;
        _entretiens = entretiens;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>RH : tous les entretiens. Candidat : uniquement les siens.</summary>
    public async Task<IActionResult> Index(bool aVenir = true)
    {
        var query = _db.Entretiens.AsNoTracking()
            .Include(e => e.Candidature!).ThenInclude(c => c.Offre)
            .Include(e => e.Candidature!).ThenInclude(c => c.Candidat)
            .Include(e => e.Evaluation)
            .AsQueryable();

        if (!User.IsInRole(Roles.RH))
            query = query.Where(e => e.Candidature!.CandidatId == UserId);
        if (aVenir)
            query = query.Where(e => e.Statut == StatutEntretien.Planifie);

        ViewBag.AVenir = aVenir;
        return View(await query.OrderBy(e => e.DateHeure).ToListAsync());
    }

    [Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> Planifier(int candidatureId)
    {
        var c = await _db.Candidatures.Include(x => x.Offre).Include(x => x.Candidat)
            .FirstOrDefaultAsync(x => x.Id == candidatureId);
        if (c is null) return NotFound();

        return View(new PlanifierEntretienViewModel
        {
            CandidatureId = c.Id,
            CandidatNom = c.Candidat!.NomComplet,
            OffreTitre = c.Offre!.Titre
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> Planifier(PlanifierEntretienViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var resultat = await _entretiens.PlanifierAsync(new Entretien
        {
            CandidatureId = model.CandidatureId,
            DateHeure = model.DateHeure,
            DureeMinutes = model.DureeMinutes,
            Type = model.Type,
            LieuOuLien = model.LieuOuLien,
            RecruteurId = UserId
        });

        if (!resultat.Succes)
        {
            ModelState.AddModelError(string.Empty, resultat.Erreur!);
            return View(model);
        }

        TempData["Succes"] = $"Entretien planifié le {model.DateHeure:dd/MM/yyyy à HH:mm}.";
        return RedirectToAction("Details", "Candidatures", new { id = model.CandidatureId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> Annuler(int id)
    {
        var resultat = await _entretiens.AnnulerAsync(id);
        TempData[resultat.Succes ? "Succes" : "Erreur"] = resultat.Succes ? "Entretien annulé." : resultat.Erreur;
        return RedirectToAction(nameof(Index));
    }
}
