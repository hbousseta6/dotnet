using System.Security.Claims;
using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Controllers;

/// <summary>Consultation publique des offres et gestion (CRUD) par le service RH.</summary>
public class OffresController : Controller
{
    private readonly ApplicationDbContext _db;

    public OffresController(ApplicationDbContext db) => _db = db;

    // GET /Offres?recherche=net&typeContrat=CDI&lieu=Casablanca
    public async Task<IActionResult> Index(string? recherche, TypeContrat? typeContrat, string? lieu, bool inclureFermees = false)
    {
        var estRh = User.IsInRole(Roles.RH);
        var query = _db.Offres.AsNoTracking().Include(o => o.Candidatures).AsQueryable();

        // Les candidats et visiteurs ne voient que les offres ouvertes
        if (!estRh || !inclureFermees)
            query = query.Where(o => o.EstActive && o.DateLimite >= DateTime.Today);

        if (!string.IsNullOrWhiteSpace(recherche))
            query = query.Where(o => o.Titre.Contains(recherche) || o.Description.Contains(recherche)
                                  || (o.ProfilRecherche != null && o.ProfilRecherche.Contains(recherche)));
        if (typeContrat.HasValue)
            query = query.Where(o => o.TypeContrat == typeContrat);
        if (!string.IsNullOrWhiteSpace(lieu))
            query = query.Where(o => o.Lieu == lieu);

        var vm = new OffresIndexViewModel
        {
            Recherche = recherche,
            TypeContrat = typeContrat,
            Lieu = lieu,
            InclureFermees = inclureFermees,
            Offres = await query.OrderByDescending(o => o.DatePublication).ThenBy(o => o.Titre).ToListAsync(),
            Lieux = await _db.Offres.Select(o => o.Lieu).Distinct().OrderBy(l => l).ToListAsync()
        };

        if (User.IsInRole(Roles.Candidat))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            vm.OffresDejaPostulees = (await _db.Candidatures.Where(c => c.CandidatId == userId)
                .Select(c => c.OffreEmploiId).ToListAsync()).ToHashSet();
        }
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var offre = await _db.Offres.AsNoTracking().Include(o => o.Candidatures).FirstOrDefaultAsync(o => o.Id == id);
        if (offre is null) return NotFound();
        if (!offre.EstOuverte && !User.IsInRole(Roles.RH)) return NotFound();

        if (User.IsInRole(Roles.Candidat))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ViewBag.DejaPostule = offre.Candidatures.Any(c => c.CandidatId == userId);
        }
        return View(offre);
    }

    [Authorize(Roles = Roles.RH)]
    public IActionResult Create() => View(new OffreEmploi());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> Create([Bind("Titre,Description,ProfilRecherche,Departement,Lieu,TypeContrat,DateLimite,EstActive")] OffreEmploi offre)
    {
        if (offre.DateLimite.Date < DateTime.Today)
            ModelState.AddModelError(nameof(offre.DateLimite), "La date limite ne peut pas être dans le passé.");
        if (!ModelState.IsValid) return View(offre);

        offre.DatePublication = DateTime.Today;
        offre.CreeParId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        _db.Offres.Add(offre);
        await _db.SaveChangesAsync();
        TempData["Succes"] = $"Offre « {offre.Titre} » publiée.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> Edit(int id)
    {
        var offre = await _db.Offres.FindAsync(id);
        return offre is null ? NotFound() : View(offre);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Titre,Description,ProfilRecherche,Departement,Lieu,TypeContrat,DateLimite,EstActive")] OffreEmploi saisie)
    {
        if (id != saisie.Id) return BadRequest();
        if (!ModelState.IsValid) return View(saisie);

        var offre = await _db.Offres.FindAsync(id);
        if (offre is null) return NotFound();

        offre.Titre = saisie.Titre;
        offre.Description = saisie.Description;
        offre.ProfilRecherche = saisie.ProfilRecherche;
        offre.Departement = saisie.Departement;
        offre.Lieu = saisie.Lieu;
        offre.TypeContrat = saisie.TypeContrat;
        offre.DateLimite = saisie.DateLimite;
        offre.EstActive = saisie.EstActive;
        await _db.SaveChangesAsync();

        TempData["Succes"] = "Offre mise à jour.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> Delete(int id)
    {
        var offre = await _db.Offres.Include(o => o.Candidatures).FirstOrDefaultAsync(o => o.Id == id);
        return offre is null ? NotFound() : View(offre);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var offre = await _db.Offres.Include(o => o.Candidatures).FirstOrDefaultAsync(o => o.Id == id);
        if (offre is null) return NotFound();

        if (offre.Candidatures.Any())
        {
            // On conserve l'historique : une offre qui a reçu des candidatures est seulement désactivée
            offre.EstActive = false;
            TempData["Info"] = "L'offre a reçu des candidatures : elle a été désactivée au lieu d'être supprimée.";
        }
        else
        {
            _db.Offres.Remove(offre);
            TempData["Succes"] = "Offre supprimée.";
        }
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { inclureFermees = true });
    }
}
