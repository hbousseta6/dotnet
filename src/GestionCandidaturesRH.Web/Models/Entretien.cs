using System.ComponentModel.DataAnnotations;

namespace GestionCandidaturesRH.Web.Models;

public class Entretien
{
    public int Id { get; set; }

    public int CandidatureId { get; set; }
    public Candidature? Candidature { get; set; }

    [Display(Name = "Date et heure")]
    public DateTime DateHeure { get; set; }

    [Range(15, 240), Display(Name = "Durée (min)")]
    public int DureeMinutes { get; set; } = 45;

    public TypeEntretien Type { get; set; }

    [Required, StringLength(250), Display(Name = "Lieu / lien")]
    public string LieuOuLien { get; set; } = string.Empty;

    public StatutEntretien Statut { get; set; } = StatutEntretien.Planifie;

    public string? RecruteurId { get; set; }
    public ApplicationUser? Recruteur { get; set; }

    public Evaluation? Evaluation { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime DateFin => DateHeure.AddMinutes(DureeMinutes);
}
