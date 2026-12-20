namespace GestionCandidaturesRH.Web.Services;

/// <summary>Résultat d'une opération métier : succès, ou échec avec un message affichable à l'utilisateur.</summary>
public record ResultatOperation(bool Succes, string? Erreur = null)
{
    public static ResultatOperation Ok() => new(true);
    public static ResultatOperation Echec(string erreur) => new(false, erreur);
}

public record ResultatOperation<T>(bool Succes, T? Valeur, string? Erreur = null)
{
    public static ResultatOperation<T> Ok(T valeur) => new(true, valeur);
    public static ResultatOperation<T> Echec(string erreur) => new(false, default, erreur);
}
