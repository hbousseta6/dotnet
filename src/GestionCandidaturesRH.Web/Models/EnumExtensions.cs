using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace GestionCandidaturesRH.Web.Models;

public static class EnumExtensions
{
    /// <summary>Retourne le libellé [Display(Name=…)] d'une valeur d'énumération, ou son nom par défaut.</summary>
    public static string Libelle(this Enum valeur)
    {
        var membre = valeur.GetType().GetMember(valeur.ToString()).FirstOrDefault();
        return membre?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? valeur.ToString();
    }

    /// <summary>Classe Bootstrap du badge associé à un statut de candidature.</summary>
    public static string Badge(this StatutCandidature statut) => statut switch
    {
        StatutCandidature.Soumise => "bg-secondary",
        StatutCandidature.EnEtude => "bg-info text-dark",
        StatutCandidature.Preselectionnee => "bg-primary",
        StatutCandidature.EntretienPlanifie => "bg-warning text-dark",
        StatutCandidature.Acceptee => "bg-success",
        StatutCandidature.Refusee => "bg-danger",
        _ => "bg-light text-dark border"
    };
}
