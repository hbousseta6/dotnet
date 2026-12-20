using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace GestionCandidaturesRH.Web.Models;

/// <summary>
/// Utilisateur de l'application (recruteur RH ou candidat).
/// Hérite d'IdentityUser : e-mail, mot de passe haché, rôles… sont gérés par ASP.NET Core Identity.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(60)]
    public string Nom { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Prenom { get; set; } = string.Empty;

    public DateTime DateInscription { get; set; } = DateTime.Now;

    [NotMapped]
    public string NomComplet => $"{Prenom} {Nom}";

    public ICollection<Cv> Cvs { get; set; } = new List<Cv>();
    public ICollection<Candidature> Candidatures { get; set; } = new List<Candidature>();
}
