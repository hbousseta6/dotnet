using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Controllers;

/// <summary>Tableau de bord RH : indicateurs clés du recrutement.</summary>
[Authorize(Roles = Roles.RH)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;

    public DashboardController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var ilYaSeptJours = DateTime.Now.AddDays(-7);

        var parStatut = await _db.Candidatures
            .GroupBy(c => c.Statut)
            .Select(g => new { Statut = g.Key, Nombre = g.Count() })
            .ToListAsync();

        var topOffres = await _db.Offres
            .Select(o => new { o.Titre, Nombre = o.Candidatures.Count })
            .OrderByDescending(x => x.Nombre)
            .Take(5)
            .ToListAsync();

        var vm = new DashboardViewModel
        {
            OffresActives = await _db.Offres.CountAsync(o => o.EstActive && o.DateLimite >= DateTime.Today),
            TotalCandidatures = await _db.Candidatures.CountAsync(),
            CandidaturesCetteSemaine = await _db.Candidatures.CountAsync(c => c.DateCandidature >= ilYaSeptJours),
            EntretiensAVenir = await _db.Entretiens.CountAsync(e => e.Statut == StatutEntretien.Planifie && e.DateHeure >= DateTime.Now),
            NoteMoyenne = await _db.Evaluations.AnyAsync() ? await _db.Evaluations.AverageAsync(e => e.NoteGlobale) : null,
            ParStatut = Enum.GetValues<StatutCandidature>()
                .ToDictionary(s => s, s => parStatut.FirstOrDefault(p => p.Statut == s)?.Nombre ?? 0),
            TopOffres = topOffres.Select(x => (x.Titre, x.Nombre)).ToList(),
            ProchainsEntretiens = await _db.Entretiens.AsNoTracking()
                .Where(e => e.Statut == StatutEntretien.Planifie && e.DateHeure >= DateTime.Now)
                .Include(e => e.Candidature!).ThenInclude(c => c.Candidat)
                .Include(e => e.Candidature!).ThenInclude(c => c.Offre)
                .OrderBy(e => e.DateHeure).Take(5).ToListAsync(),
            DernieresCandidatures = await _db.Candidatures.AsNoTracking()
                .Include(c => c.Candidat).Include(c => c.Offre)
                .OrderByDescending(c => c.DateCandidature).Take(5).ToListAsync()
        };
        return View(vm);
    }
}
