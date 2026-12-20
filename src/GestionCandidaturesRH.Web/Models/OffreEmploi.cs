using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionCandidaturesRH.Web.Models;

public class OffreEmploi
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire."), StringLength(150)]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La description est obligatoire.")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Profil recherché")]
    public string? ProfilRecherche { get; set; }

    [Required, StringLength(80), Display(Name = "Département")]
    public string Departement { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Lieu { get; set; } = string.Empty;

    [Display(Name = "Type de contrat")]
    public TypeContrat TypeContrat { get; set; }

    [Display(Name = "Publiée le"), DataType(DataType.Date)]
    public DateTime DatePublication { get; set; } = DateTime.Today;

    [Display(Name = "Date limite"), DataType(DataType.Date)]
    public DateTime DateLimite { get; set; } = DateTime.Today.AddMonths(1);

    [Display(Name = "Active")]
    public bool EstActive { get; set; } = true;

    public string? CreeParId { get; set; }
    public ApplicationUser? CreePar { get; set; }

    public ICollection<Candidature> Candidatures { get; set; } = new List<Candidature>();

    /// <summary>Une offre accepte des candidatures si elle est active et que la date limite n'est pas dépassée.</summary>
    [NotMapped]
    public bool EstOuverte => EstActive && DateLimite.Date >= DateTime.Today;
}
