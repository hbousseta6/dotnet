using System.ComponentModel.DataAnnotations;

namespace GestionCandidaturesRH.Web.Models;

/// <summary>
/// Métadonnées d'un CV. Le fichier lui-même est stocké sur disque (dossier CvStorage:Dossier)
/// sous un nom généré (GUID) pour éviter les collisions et l'accès direct par URL.
/// </summary>
public class Cv
{
    public int Id { get; set; }

    [Required, StringLength(255), Display(Name = "Fichier")]
    public string NomFichierOriginal { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string NomFichierStocke { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string TypeContenu { get; set; } = "application/pdf";

    public long TailleOctets { get; set; }

    [Display(Name = "Déposé le")]
    public DateTime DateDepot { get; set; } = DateTime.Now;

    [Required]
    public string CandidatId { get; set; } = string.Empty;
    public ApplicationUser? Candidat { get; set; }

    public ICollection<Candidature> Candidatures { get; set; } = new List<Candidature>();
}
