using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Tests.Outils;

/// <summary>
/// Base SQLite en mémoire, recréée pour chaque test : les contraintes réelles
/// (clés étrangères, index unique) sont donc vérifiées, contrairement au provider InMemory.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connexion;
    public ApplicationDbContext Db { get; }

    public TestDb()
    {
        _connexion = new SqliteConnection("DataSource=:memory:");
        _connexion.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connexion).Options;
        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();
    }

    public ApplicationUser AjouterUtilisateur(string prenom = "Test", string nom = "Candidat")
    {
        var u = new ApplicationUser
        {
            UserName = $"{Guid.NewGuid():N}@test.ma",
            Email = $"{Guid.NewGuid():N}@test.ma",
            Prenom = prenom,
            Nom = nom
        };
        Db.Users.Add(u);
        Db.SaveChanges();
        return u;
    }

    public OffreEmploi AjouterOffre(bool active = true, int joursRestants = 10)
    {
        var o = new OffreEmploi
        {
            Titre = "Développeur .NET",
            Description = "Description",
            Departement = "IT",
            Lieu = "Rabat",
            TypeContrat = TypeContrat.CDI,
            EstActive = active,
            DateLimite = DateTime.Today.AddDays(joursRestants)
        };
        Db.Offres.Add(o);
        Db.SaveChanges();
        return o;
    }

    public Cv AjouterCv(string candidatId)
    {
        var cv = new Cv
        {
            CandidatId = candidatId,
            NomFichierOriginal = "cv.pdf",
            NomFichierStocke = $"{Guid.NewGuid():N}.pdf",
            TailleOctets = 1000
        };
        Db.Cvs.Add(cv);
        Db.SaveChanges();
        return cv;
    }

    public Candidature AjouterCandidature(StatutCandidature statut)
    {
        var candidat = AjouterUtilisateur();
        var c = new Candidature
        {
            OffreEmploiId = AjouterOffre().Id,
            CandidatId = candidat.Id,
            CvId = AjouterCv(candidat.Id).Id,
            Statut = statut
        };
        Db.Candidatures.Add(c);
        Db.SaveChanges();
        return c;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connexion.Dispose();
    }
}

/// <summary>Horloge figée pour rendre les tests sur les dates reproductibles.</summary>
public sealed class HorlogeFixe : TimeProvider
{
    private readonly DateTimeOffset _maintenant;
    public HorlogeFixe(DateTime maintenant) => _maintenant = new DateTimeOffset(maintenant, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => _maintenant;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
