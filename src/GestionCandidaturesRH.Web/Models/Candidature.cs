using System.ComponentModel.DataAnnotations;

namespace GestionCandidaturesRH.Web.Models;

public class Candidature
{
    public int Id { get; set; }

    public int OffreEmploiId { get; set; }
    public OffreEmploi? Offre { get; set; }

    [Required]
    public string CandidatId { get; set; } = string.Empty;
    public ApplicationUser? Candidat { get; set; }

    public int CvId { get; set; }
    public Cv? Cv { get; set; }

    [StringLength(4000), Display(Name = "Lettre de motivation")]
    public string? LettreMotivation { get; set; }

    [Display(Name = "Date de candidature")]
    public DateTime DateCandidature { get; set; } = DateTime.Now;

    public StatutCandidature Statut { get; set; } = StatutCandidature.Soumise;

    [StringLength(1000), Display(Name = "Commentaire RH")]
    public string? CommentaireRh { get; set; }

    public ICollection<Entretien> Entretiens { get; set; } = new List<Entretien>();
}
