using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Services;

public interface ICandidatureService
{
    Task<ResultatOperation<Candidature>> PostulerAsync(int offreId, string candidatId, int cvId, string? lettreMotivation);
    Task<ResultatOperation> ChangerStatutAsync(int candidatureId, StatutCandidature nouveauStatut, string? commentaire);
    Task<ResultatOperation> RetirerAsync(int candidatureId, string candidatId);
}

/// <summary>Règles métier liées aux candidatures (dépôt, cycle de vie des statuts, retrait).</summary>
public class CandidatureService : ICandidatureService
{
    private readonly ApplicationDbContext _db;

    public CandidatureService(ApplicationDbContext db) => _db = db;

    // Transitions de statut autorisées (machine à états)
    private static readonly Dictionary<StatutCandidature, StatutCandidature[]> Transitions = new()
    {
        [StatutCandidature.Soumise] = new[] { StatutCandidature.EnEtude, StatutCandidature.Refusee, StatutCandidature.Retiree },
        [StatutCandidature.EnEtude] = new[] { StatutCandidature.Preselectionnee, StatutCandidature.Refusee, StatutCandidature.Retiree },
        [StatutCandidature.Preselectionnee] = new[] { StatutCandidature.EntretienPlanifie, StatutCandidature.Refusee, StatutCandidature.Retiree },
        [StatutCandidature.EntretienPlanifie] = new[] { StatutCandidature.Acceptee, StatutCandidature.Refusee, StatutCandidature.Retiree },
        [StatutCandidature.Acceptee] = Array.Empty<StatutCandidature>(),
        [StatutCandidature.Refusee] = Array.Empty<StatutCandidature>(),
        [StatutCandidature.Retiree] = Array.Empty<StatutCandidature>(),
    };

    public static bool TransitionAutorisee(StatutCandidature actuel, StatutCandidature nouveau)
        => Transitions[actuel].Contains(nouveau);

    public static IReadOnlyList<StatutCandidature> StatutsSuivants(StatutCandidature actuel) => Transitions[actuel];

    public async Task<ResultatOperation<Candidature>> PostulerAsync(int offreId, string candidatId, int cvId, string? lettreMotivation)
    {
        var offre = await _db.Offres.FindAsync(offreId);
        if (offre is null)
            return ResultatOperation<Candidature>.Echec("Offre introuvable.");
        if (!offre.EstOuverte)
            return ResultatOperation<Candidature>.Echec("Cette offre n'accepte plus de candidatures.");

        var cvValide = await _db.Cvs.AnyAsync(c => c.Id == cvId && c.CandidatId == candidatId);
        if (!cvValide)
            return ResultatOperation<Candidature>.Echec("Le CV sélectionné est invalide.");

        var dejaPostule = await _db.Candidatures.AnyAsync(c => c.OffreEmploiId == offreId && c.CandidatId == candidatId);
        if (dejaPostule)
            return ResultatOperation<Candidature>.Echec("Vous avez déjà postulé à cette offre.");

        var candidature = new Candidature
        {
            OffreEmploiId = offreId,
            CandidatId = candidatId,
            CvId = cvId,
            LettreMotivation = lettreMotivation?.Trim(),
            DateCandidature = DateTime.Now,
            Statut = StatutCandidature.Soumise
        };
        _db.Candidatures.Add(candidature);
        await _db.SaveChangesAsync();
        return ResultatOperation<Candidature>.Ok(candidature);
    }

    public async Task<ResultatOperation> ChangerStatutAsync(int candidatureId, StatutCandidature nouveauStatut, string? commentaire)
    {
        var candidature = await _db.Candidatures.FindAsync(candidatureId);
        if (candidature is null)
            return ResultatOperation.Echec("Candidature introuvable.");

        if (!TransitionAutorisee(candidature.Statut, nouveauStatut))
            return ResultatOperation.Echec($"Passage de « {candidature.Statut.Libelle()} » à « {nouveauStatut.Libelle()} » non autorisé.");

        // Le statut « Entretien planifié » est posé automatiquement par EntretienService
        if (nouveauStatut == StatutCandidature.EntretienPlanifie)
            return ResultatOperation.Echec("Planifiez un entretien pour passer à ce statut.");

        candidature.Statut = nouveauStatut;
        if (!string.IsNullOrWhiteSpace(commentaire))
            candidature.CommentaireRh = commentaire.Trim();

        await _db.SaveChangesAsync();
        return ResultatOperation.Ok();
    }

    public async Task<ResultatOperation> RetirerAsync(int candidatureId, string candidatId)
    {
        var candidature = await _db.Candidatures.FirstOrDefaultAsync(c => c.Id == candidatureId && c.CandidatId == candidatId);
        if (candidature is null)
            return ResultatOperation.Echec("Candidature introuvable.");
        if (!TransitionAutorisee(candidature.Statut, StatutCandidature.Retiree))
            return ResultatOperation.Echec("Cette candidature est déjà clôturée.");

        candidature.Statut = StatutCandidature.Retiree;
        await _db.SaveChangesAsync();
        return ResultatOperation.Ok();
    }
}
