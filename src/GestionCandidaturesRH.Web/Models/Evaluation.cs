using System.ComponentModel.DataAnnotations;

namespace GestionCandidaturesRH.Web.Models;

/// <summary>Évaluation d'un entretien (relation 1–1 avec Entretien). Chaque critère est noté de 0 à 5.</summary>
public class Evaluation
{
    // Pondération des critères pour la note globale (somme = 1)
    public const double PoidsTechnique = 0.40;
    public const double PoidsExperience = 0.25;
    public const double PoidsCommunication = 0.20;
    public const double PoidsMotivation = 0.15;

    public int Id { get; set; }

    public int EntretienId { get; set; }
    public Entretien? Entretien { get; set; }

    [Range(0, 5), Display(Name = "Compétences techniques")]
    public int NoteTechnique { get; set; }

    [Range(0, 5), Display(Name = "Expérience")]
    public int NoteExperience { get; set; }

    [Range(0, 5), Display(Name = "Communication")]
    public int NoteCommunication { get; set; }

    [Range(0, 5), Display(Name = "Motivation")]
    public int NoteMotivation { get; set; }

    /// <summary>Note pondérée sur 5, calculée par CalculerNoteGlobale() puis stockée pour pouvoir trier en SQL.</summary>
    [Display(Name = "Note globale")]
    public double NoteGlobale { get; set; }

    public Recommandation Recommandation { get; set; }

    [StringLength(2000)]
    public string? Commentaire { get; set; }

    [Display(Name = "Évaluée le")]
    public DateTime DateEvaluation { get; set; } = DateTime.Now;

    public string? EvaluateurId { get; set; }
    public ApplicationUser? Evaluateur { get; set; }

    public double CalculerNoteGlobale() => Math.Round(
        NoteTechnique * PoidsTechnique +
        NoteExperience * PoidsExperience +
        NoteCommunication * PoidsCommunication +
        NoteMotivation * PoidsMotivation, 2);
}
