using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Services;

public interface IEntretienService
{
    Task<ResultatOperation<Entretien>> PlanifierAsync(Entretien entretien);
    Task<ResultatOperation> AnnulerAsync(int entretienId);
    Task<ResultatOperation<Evaluation>> EvaluerAsync(Evaluation evaluation);
}

/// <summary>Planification des entretiens et saisie des évaluations.</summary>
public class EntretienService : IEntretienService
{
    private readonly ApplicationDbContext _db;
    private readonly TimeProvider _horloge;

    public EntretienService(ApplicationDbContext db, TimeProvider? horloge = null)
    {
        _db = db;
        _horloge = horloge ?? TimeProvider.System;
    }

    public async Task<ResultatOperation<Entretien>> PlanifierAsync(Entretien entretien)
    {
        var candidature = await _db.Candidatures.FindAsync(entretien.CandidatureId);
        if (candidature is null)
            return ResultatOperation<Entretien>.Echec("Candidature introuvable.");

        if (candidature.Statut is not (StatutCandidature.Preselectionnee or StatutCandidature.EntretienPlanifie))
            return ResultatOperation<Entretien>.Echec("Seule une candidature présélectionnée peut recevoir un entretien.");

        if (entretien.DateHeure <= _horloge.GetLocalNow().DateTime)
            return ResultatOperation<Entretien>.Echec("La date de l'entretien doit être dans le futur.");

        // Conflit d'agenda : le recruteur a-t-il déjà un entretien qui chevauche ce créneau ?
        if (entretien.RecruteurId is not null)
        {
            var debut = entretien.DateHeure;
            var fin = entretien.DateHeure.AddMinutes(entretien.DureeMinutes);
            var entretiensDuJour = await _db.Entretiens
                .Where(e => e.RecruteurId == entretien.RecruteurId
                         && e.Statut == StatutEntretien.Planifie
                         && e.DateHeure.Date == debut.Date)
                .ToListAsync();
            if (entretiensDuJour.Any(e => e.DateHeure < fin && debut < e.DateFin))
                return ResultatOperation<Entretien>.Echec("Vous avez déjà un entretien sur ce créneau.");
        }

        entretien.Statut = StatutEntretien.Planifie;
        _db.Entretiens.Add(entretien);
        candidature.Statut = StatutCandidature.EntretienPlanifie;
        await _db.SaveChangesAsync();
        return ResultatOperation<Entretien>.Ok(entretien);
    }

    public async Task<ResultatOperation> AnnulerAsync(int entretienId)
    {
        var entretien = await _db.Entretiens.FindAsync(entretienId);
        if (entretien is null) return ResultatOperation.Echec("Entretien introuvable.");
        if (entretien.Statut != StatutEntretien.Planifie)
            return ResultatOperation.Echec("Seul un entretien planifié peut être annulé.");

        entretien.Statut = StatutEntretien.Annule;
        await _db.SaveChangesAsync();
        return ResultatOperation.Ok();
    }

    public async Task<ResultatOperation<Evaluation>> EvaluerAsync(Evaluation evaluation)
    {
        var entretien = await _db.Entretiens
            .Include(e => e.Evaluation)
            .FirstOrDefaultAsync(e => e.Id == evaluation.EntretienId);

        if (entretien is null)
            return ResultatOperation<Evaluation>.Echec("Entretien introuvable.");
        if (entretien.Statut == StatutEntretien.Annule)
            return ResultatOperation<Evaluation>.Echec("Impossible d'évaluer un entretien annulé.");
        if (entretien.Evaluation is not null)
            return ResultatOperation<Evaluation>.Echec("Cet entretien a déjà été évalué.");

        int[] notes = { evaluation.NoteTechnique, evaluation.NoteExperience, evaluation.NoteCommunication, evaluation.NoteMotivation };
        if (notes.Any(n => n < 0 || n > 5))
            return ResultatOperation<Evaluation>.Echec("Chaque note doit être comprise entre 0 et 5.");

        evaluation.NoteGlobale = evaluation.CalculerNoteGlobale();
        evaluation.DateEvaluation = _horloge.GetLocalNow().DateTime;
        entretien.Statut = StatutEntretien.Realise;

        _db.Evaluations.Add(evaluation);
        await _db.SaveChangesAsync();
        return ResultatOperation<Evaluation>.Ok(evaluation);
    }
}
