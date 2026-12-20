using System.ComponentModel.DataAnnotations;
using GestionCandidaturesRH.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionCandidaturesRH.Web.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "L'e-mail est obligatoire."), EmailAddress, Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire."), DataType(DataType.Password), Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [Display(Name = "Se souvenir de moi")]
    public bool SeSouvenir { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required, StringLength(60)]
    public string Nom { get; set; } = string.Empty;

    [Required, StringLength(60), Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required, EmailAddress, Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Phone, Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "8 caractères minimum."),
     DataType(DataType.Password), Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [DataType(DataType.Password), Display(Name = "Confirmation"),
     Compare(nameof(MotDePasse), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmationMotDePasse { get; set; } = string.Empty;
}

public class OffresIndexViewModel
{
    public string? Recherche { get; set; }
    public TypeContrat? TypeContrat { get; set; }
    public string? Lieu { get; set; }
    public bool InclureFermees { get; set; }
    public List<OffreEmploi> Offres { get; set; } = new();
    public List<string> Lieux { get; set; } = new();
    public HashSet<int> OffresDejaPostulees { get; set; } = new();
}

public class PostulerViewModel
{
    public int OffreId { get; set; }
    public string OffreTitre { get; set; } = string.Empty;

    [Display(Name = "CV existant")]
    public int? CvId { get; set; }

    [Display(Name = "Ou déposer un nouveau CV")]
    public IFormFile? NouveauCv { get; set; }

    [StringLength(4000), Display(Name = "Lettre de motivation")]
    public string? LettreMotivation { get; set; }

    public SelectList? CvsDisponibles { get; set; }
}

public class CandidaturesIndexViewModel
{
    public int? OffreId { get; set; }
    public StatutCandidature? Statut { get; set; }
    public SelectList? Offres { get; set; }
    public List<Candidature> Candidatures { get; set; } = new();
}

public class PlanifierEntretienViewModel
{
    public int CandidatureId { get; set; }
    public string CandidatNom { get; set; } = string.Empty;
    public string OffreTitre { get; set; } = string.Empty;

    [Required, Display(Name = "Date et heure")]
    public DateTime DateHeure { get; set; } = DateTime.Today.AddDays(2).AddHours(10);

    [Range(15, 240), Display(Name = "Durée (min)")]
    public int DureeMinutes { get; set; } = 45;

    public TypeEntretien Type { get; set; } = TypeEntretien.Visioconference;

    [Required(ErrorMessage = "Indiquez un lieu ou un lien."), StringLength(250), Display(Name = "Lieu / lien")]
    public string LieuOuLien { get; set; } = string.Empty;
}

public class EvaluationViewModel
{
    public int EntretienId { get; set; }
    public string CandidatNom { get; set; } = string.Empty;
    public string OffreTitre { get; set; } = string.Empty;
    public DateTime DateEntretien { get; set; }

    [Range(0, 5), Display(Name = "Compétences techniques (40 %)")]
    public int NoteTechnique { get; set; } = 3;

    [Range(0, 5), Display(Name = "Expérience (25 %)")]
    public int NoteExperience { get; set; } = 3;

    [Range(0, 5), Display(Name = "Communication (20 %)")]
    public int NoteCommunication { get; set; } = 3;

    [Range(0, 5), Display(Name = "Motivation (15 %)")]
    public int NoteMotivation { get; set; } = 3;

    public Recommandation Recommandation { get; set; } = Recommandation.ListeAttente;

    [StringLength(2000)]
    public string? Commentaire { get; set; }
}

public class DashboardViewModel
{
    public int OffresActives { get; set; }
    public int TotalCandidatures { get; set; }
    public int CandidaturesCetteSemaine { get; set; }
    public int EntretiensAVenir { get; set; }
    public double? NoteMoyenne { get; set; }
    public Dictionary<StatutCandidature, int> ParStatut { get; set; } = new();
    public List<(string Offre, int Nombre)> TopOffres { get; set; } = new();
    public List<Entretien> ProchainsEntretiens { get; set; } = new();
    public List<Candidature> DernieresCandidatures { get; set; } = new();
}
