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

[Authorize(Roles = Roles.RH)]
public class EvaluationsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IEntretienService _entretiens;

    public EvaluationsController(ApplicationDbContext db, IEntretienService entretiens)
    {
        _db = db;
        _entretiens = entretiens;
    }

    /// <summary>Classement des candidats évalués, filtrable par offre.</summary>
    public async Task<IActionResult> Index(int? offreId)
    {
        var query = _db.Evaluations.AsNoTracking()
            .Include(ev => ev.Entretien!).ThenInclude(e => e.Candidature!).ThenInclude(c => c.Candidat)
            .Include(ev => ev.Entretien!).ThenInclude(e => e.Candidature!).ThenInclude(c => c.Offre)
            .AsQueryable();
        if (offreId.HasValue)
            query = query.Where(ev => ev.Entretien!.Candidature!.OffreEmploiId == offreId);

        ViewBag.Offres = new SelectList(await _db.Offres.OrderBy(o => o.Titre).ToListAsync(), "Id", "Titre", offreId);
        return View(await query.OrderByDescending(ev => ev.NoteGlobale).ToListAsync());
    }

    public async Task<IActionResult> Create(int entretienId)
    {
        var e = await _db.Entretiens
            .Include(x => x.Candidature!).ThenInclude(c => c.Candidat)
            .Include(x => x.Candidature!).ThenInclude(c => c.Offre)
            .FirstOrDefaultAsync(x => x.Id == entretienId);
        if (e is null) return NotFound();

        return View(new EvaluationViewModel
        {
            EntretienId = e.Id,
            CandidatNom = e.Candidature!.Candidat!.NomComplet,
            OffreTitre = e.Candidature.Offre!.Titre,
            DateEntretien = e.DateHeure
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EvaluationViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var resultat = await _entretiens.EvaluerAsync(new Evaluation
        {
            EntretienId = model.EntretienId,
            NoteTechnique = model.NoteTechnique,
            NoteExperience = model.NoteExperience,
            NoteCommunication = model.NoteCommunication,
            NoteMotivation = model.NoteMotivation,
            Recommandation = model.Recommandation,
            Commentaire = model.Commentaire,
            EvaluateurId = User.FindFirstValue(ClaimTypes.NameIdentifier)
        });

        if (!resultat.Succes)
        {
            ModelState.AddModelError(string.Empty, resultat.Erreur!);
            return View(model);
        }

        TempData["Succes"] = $"Évaluation enregistrée — note globale : {resultat.Valeur!.NoteGlobale:0.00} / 5.";
        return RedirectToAction(nameof(Index));
    }
}
