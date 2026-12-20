using System.Security.Claims;
using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Controllers;

/// <summary>Dépôt, liste, suppression et téléchargement sécurisé des CV.</summary>
[Authorize]
public class CvsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICvStorageService _stockage;

    public CvsController(ApplicationDbContext db, ICvStorageService stockage)
    {
        _db = db;
        _stockage = stockage;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [Authorize(Roles = Roles.Candidat)]
    public async Task<IActionResult> Index()
    {
        var cvs = await _db.Cvs.AsNoTracking()
            .Where(c => c.CandidatId == UserId)
            .Include(c => c.Candidatures)
            .OrderByDescending(c => c.DateDepot)
            .ToListAsync();
        return View(cvs);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Candidat)]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Upload(IFormFile? fichier)
    {
        var erreur = _stockage.Valider(fichier);
        if (erreur is not null)
        {
            TempData["Erreur"] = erreur;
            return RedirectToAction(nameof(Index));
        }

        await _stockage.EnregistrerAsync(fichier!, UserId);
        TempData["Succes"] = "CV déposé avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Candidat)]
    public async Task<IActionResult> Delete(int id)
    {
        var cv = await _db.Cvs.Include(c => c.Candidatures).FirstOrDefaultAsync(c => c.Id == id && c.CandidatId == UserId);
        if (cv is null) return NotFound();

        if (cv.Candidatures.Any())
        {
            TempData["Erreur"] = "Ce CV est rattaché à une candidature et ne peut pas être supprimé.";
            return RedirectToAction(nameof(Index));
        }

        _stockage.SupprimerFichier(cv);
        _db.Cvs.Remove(cv);
        await _db.SaveChangesAsync();
        TempData["Succes"] = "CV supprimé.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Téléchargement : autorisé au propriétaire du CV et aux recruteurs RH uniquement.</summary>
    public async Task<IActionResult> Download(int id)
    {
        var cv = await _db.Cvs.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (cv is null) return NotFound();
        if (cv.CandidatId != UserId && !User.IsInRole(Roles.RH)) return Forbid();

        var chemin = _stockage.CheminComplet(cv);
        if (!System.IO.File.Exists(chemin)) return NotFound();

        return PhysicalFile(chemin, cv.TypeContenu, cv.NomFichierOriginal);
    }
}
