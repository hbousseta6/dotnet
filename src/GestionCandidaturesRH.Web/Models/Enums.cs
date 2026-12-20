using System.ComponentModel.DataAnnotations;

namespace GestionCandidaturesRH.Web.Models;

public enum TypeContrat
{
    CDI,
    CDD,
    Stage,
    Alternance,
    Freelance
}

/// <summary>Cycle de vie d'une candidature (voir CandidatureService.TransitionAutorisee).</summary>
public enum StatutCandidature
{
    [Display(Name = "Soumise")] Soumise,
    [Display(Name = "En étude")] EnEtude,
    [Display(Name = "Présélectionnée")] Preselectionnee,
    [Display(Name = "Entretien planifié")] EntretienPlanifie,
    [Display(Name = "Acceptée")] Acceptee,
    [Display(Name = "Refusée")] Refusee,
    [Display(Name = "Retirée")] Retiree
}

public enum TypeEntretien
{
    [Display(Name = "Téléphonique")] Telephonique,
    [Display(Name = "Visioconférence")] Visioconference,
    [Display(Name = "Présentiel")] Presentiel
}

public enum StatutEntretien
{
    [Display(Name = "Planifié")] Planifie,
    [Display(Name = "Réalisé")] Realise,
    [Display(Name = "Annulé")] Annule
}

public enum Recommandation
{
    [Display(Name = "Recruter")] Recruter,
    [Display(Name = "Liste d'attente")] ListeAttente,
    [Display(Name = "Ne pas retenir")] NePasRetenir
}

public static class Roles
{
    public const string RH = "RH";
    public const string Candidat = "Candidat";
}
