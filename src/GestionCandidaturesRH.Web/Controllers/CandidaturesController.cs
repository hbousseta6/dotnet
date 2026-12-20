using System.Security.Claims;
using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.Services;
using GestionCandidaturesRH.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Controllers;

[Authorize]
public class CandidaturesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICandidatureService _candidatures;
    private readonly ICvStorageService _stockage;

    public CandidaturesController(ApplicationDbContext db, ICandidatureService candidatures, ICvStorageService stockage)
    {
        _db = db;
        _candidatures = candidatures;
        _stockage = stockage;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // ---------------- Côté candidat ----------------

    [Authorize(Roles = Roles.Candidat)]
    public async Task<IActionResult> Postuler(int offreId)
    {
        var offre = await _db.Offres.FindAsync(offreId);
        if (offre is null || !offre.EstOuverte) return NotFound();

        return View(await PreparerPostulerAsync(new PostulerViewModel { OffreId = offre.Id, OffreTitre = offre.Titre }));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Candidat)]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Postuler(PostulerViewModel model)
    {
        // 1) Un CV doit être choisi OU déposé
        if (model.NouveauCv is null && model.CvId is null)
            ModelState.AddModelError(nameof(model.CvId), "Choisissez un CV existant ou déposez-en un nouveau.");
        if (model.NouveauCv is not null && _stockage.Valider(model.NouveauCv) is string erreurFichier)
            ModelState.AddModelError(nameof(model.NouveauCv), erreurFichier);

        if (!ModelState.IsValid)
            return View(await PreparerPostulerAsync(model));

        // 2) Enregistrement du nouveau CV si besoin
        var cvId = model.CvId ?? 0;
        if (model.NouveauCv is not null)
            cvId = (await _stockage.EnregistrerAsync(model.NouveauCv, UserId)).Id;

        // 3) Règles métier (offre ouverte, pas de doublon, CV du candidat)
        var resultat = await _candidatures.PostulerAsync(model.OffreId, UserId, cvId, model.LettreMotivation);
        if (!resultat.Succes)
        {
            ModelState.AddModelError(string.Empty, resultat.Erreur!);
            return View(await PreparerPostulerAsync(model));
        }

        TempData["Succes"] = "Votre candidature a bien été envoyée.";
        return RedirectToAction(nameof(MesCandidatures));
    }

    private async Task<PostulerViewModel> PreparerPostulerAsync(PostulerViewModel model)
    {
        var cvs = await _db.Cvs.Where(c => c.CandidatId == UserId).OrderByDescending(c => c.DateDepot).ToListAsync();
        model.CvsDisponibles = new SelectList(cvs, nameof(Cv.Id), nameof(Cv.NomFichierOriginal), model.CvId);
        if (string.IsNullOrEmpty(model.OffreTitre))
            model.OffreTitre = (await _db.Offres.FindAsync(model.OffreId))?.Titre ?? string.Empty;
        return model;
    }

    [Authorize(Roles = Roles.Candidat)]
    public async Task<IActionResult> MesCandidatures()
    {
        var liste = await _db.Candidatures.AsNoTracking()
            .Where(c => c.CandidatId == UserId)
            .Include(c => c.Offre)
            .Include(c => c.Cv)
            .Include(c => c.Entretiens)
            .OrderByDescending(c => c.DateCandidature)
            .ToListAsync();
        return View(liste);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Candidat)]
    public async Task<IActionResult> Retirer(int id)
    {
        var resultat = await _candidatures.RetirerAsync(id, UserId);
        TempData[resultat.Succes ? "Succes" : "Erreur"] = resultat.Succes ? "Candidature retirée." : resultat.Erreur;
        return RedirectToAction(nameof(MesCandidatures));
    }

    // ---------------- Côté RH ----------------

    [Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> Index(int? offreId, StatutCandidature? statut)
    {
        var query = _db.Candidatures.AsNoTracking()
            .Include(c => c.Offre)
            .Include(c => c.Candidat)
            .Include(c => c.Entretiens).ThenInclude(e => e.Evaluation)
            .AsQueryable();

        if (offreId.HasValue) query = query.Where(c => c.OffreEmploiId == offreId);
        if (statut.HasValue) query = query.Where(c => c.Statut == statut);

        var vm = new CandidaturesIndexViewModel
        {
            OffreId = offreId,
            Statut = statut,
            Offres = new SelectList(await _db.Offres.OrderBy(o => o.Titre).ToListAsync(), "Id", "Titre", offreId),
            Candidatures = await query.OrderByDescending(c => c.DateCandidature).ToListAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var c = await _db.Candidatures.AsNoTracking()
            .Include(x => x.Offre)
            .Include(x => x.Candidat)
            .Include(x => x.Cv)
            .Include(x => x.Entretiens).ThenInclude(e => e.Evaluation)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        if (c.CandidatId != UserId && !User.IsInRole(Roles.RH)) return Forbid();

        ViewBag.StatutsSuivants = CandidatureService.StatutsSuivants(c.Statut)
            .Where(s => s != StatutCandidature.EntretienPlanifie && s != StatutCandidature.Retiree)
            .ToList();
        return View(c);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.RH)]
    public async Task<IActionResult> ChangerStatut(int id, StatutCandidature nouveauStatut, string? commentaire)
    {
        var resultat = await _candidatures.ChangerStatutAsync(id, nouveauStatut, commentaire);
        TempData[resultat.Succes ? "Succes" : "Erreur"] = resultat.Succes
            ? $"Statut mis à jour : {nouveauStatut.Libelle()}."
            : resultat.Erreur;
        return RedirectToAction(nameof(Details), new { id });
    }
}
