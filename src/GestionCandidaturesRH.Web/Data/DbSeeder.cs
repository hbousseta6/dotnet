using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GestionCandidaturesRH.Web.Data;

/// <summary>
/// Initialise la base au démarrage : schéma (migrations ou EnsureCreated), rôles,
/// comptes de démonstration et quelques offres/candidatures pour la soutenance.
/// </summary>
public static class DbSeeder
{
    public const string EmailRh = "rh@recrutpro.ma";
    public const string MotDePasseRh = "Rh@12345";
    public const string EmailCandidat = "candidat@recrutpro.ma";
    public const string MotDePasseCandidat = "Candidat@123";

    public static async Task InitialiserAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var config = services.GetRequiredService<IConfiguration>();

        // Si des migrations existent (Add-Migration), on les applique ; sinon on crée le schéma directement.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { Roles.RH, Roles.Candidat })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var rh = await CreerUtilisateurAsync(userManager, EmailRh, MotDePasseRh, "Alaoui", "Nadia", Roles.RH);

        if (!config.GetValue("SeedDemoData", true) || await db.Offres.AnyAsync())
            return;

        var candidat = await CreerUtilisateurAsync(userManager, EmailCandidat, MotDePasseCandidat, "Bennani", "Youssef", Roles.Candidat);
        var candidate2 = await CreerUtilisateurAsync(userManager, "salma@recrutpro.ma", MotDePasseCandidat, "Idrissi", "Salma", Roles.Candidat);

        var offres = new List<OffreEmploi>
        {
            new() { Titre = "Développeur .NET Full Stack", Departement = "Informatique", Lieu = "Casablanca",
                    TypeContrat = TypeContrat.CDI, DateLimite = DateTime.Today.AddDays(30), CreeParId = rh.Id,
                    Description = "Conception et développement d'applications web ASP.NET Core MVC et API REST pour nos clients.",
                    ProfilRecherche = "Bac+5 en informatique, C#, Entity Framework Core, SQL Server, Git." },
            new() { Titre = "Stagiaire Data Analyst (PFE)", Departement = "Data", Lieu = "Rabat",
                    TypeContrat = TypeContrat.Stage, DateLimite = DateTime.Today.AddDays(20), CreeParId = rh.Id,
                    Description = "Mise en place de tableaux de bord RH et analyse des indicateurs de recrutement.",
                    ProfilRecherche = "Étudiant(e) en dernière année, Python/pandas, SQL, Power BI." },
            new() { Titre = "Ingénieur Cybersécurité", Departement = "Sécurité", Lieu = "Casablanca",
                    TypeContrat = TypeContrat.CDI, DateLimite = DateTime.Today.AddDays(45), CreeParId = rh.Id,
                    Description = "Audit de sécurité, gestion des vulnérabilités et sensibilisation des équipes.",
                    ProfilRecherche = "3 ans d'expérience, réseaux, SOC, ISO 27001 apprécié." },
            new() { Titre = "Chargé(e) de recrutement", Departement = "Ressources humaines", Lieu = "Tanger",
                    TypeContrat = TypeContrat.CDD, DateLimite = DateTime.Today.AddDays(-3), CreeParId = rh.Id,
                    Description = "Sourcing, présélection et organisation des entretiens.",
                    ProfilRecherche = "Bac+3/5 en GRH, aisance relationnelle." }
        };
        db.Offres.AddRange(offres);
        await db.SaveChangesAsync();

        // CV de démonstration (petit PDF généré) pour les deux candidats
        var options = services.GetRequiredService<IOptions<CvStorageOptions>>().Value;
        var env = services.GetRequiredService<IWebHostEnvironment>();
        var dossier = Path.IsPathRooted(options.Dossier) ? options.Dossier : Path.Combine(env.ContentRootPath, options.Dossier);
        Directory.CreateDirectory(dossier);

        Cv CreerCvDemo(ApplicationUser u)
        {
            var nom = $"{Guid.NewGuid():N}.pdf";
            File.WriteAllBytes(Path.Combine(dossier, nom), PdfMinimal($"CV - {u.NomComplet}"));
            return new Cv { CandidatId = u.Id, NomFichierOriginal = $"CV_{u.Prenom}_{u.Nom}.pdf",
                            NomFichierStocke = nom, TypeContenu = "application/pdf", TailleOctets = 600 };
        }
        var cv1 = CreerCvDemo(candidat);
        var cv2 = CreerCvDemo(candidate2);
        db.Cvs.AddRange(cv1, cv2);
        await db.SaveChangesAsync();

        db.Candidatures.AddRange(
            new Candidature { OffreEmploiId = offres[0].Id, CandidatId = candidat.Id, CvId = cv1.Id,
                              Statut = StatutCandidature.EnEtude, DateCandidature = DateTime.Now.AddDays(-4),
                              LettreMotivation = "Passionné par l'écosystème .NET, je souhaite rejoindre votre équipe." },
            new Candidature { OffreEmploiId = offres[0].Id, CandidatId = candidate2.Id, CvId = cv2.Id,
                              Statut = StatutCandidature.Preselectionnee, DateCandidature = DateTime.Now.AddDays(-6),
                              LettreMotivation = "Mon stage chez un éditeur logiciel m'a permis de maîtriser EF Core." },
            new Candidature { OffreEmploiId = offres[2].Id, CandidatId = candidate2.Id, CvId = cv2.Id,
                              Statut = StatutCandidature.Soumise, DateCandidature = DateTime.Now.AddDays(-1) });
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> CreerUtilisateurAsync(UserManager<ApplicationUser> um,
        string email, string motDePasse, string nom, string prenom, string role)
    {
        var user = await um.FindByEmailAsync(email);
        if (user is not null) return user;

        user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, Nom = nom, Prenom = prenom };
        var res = await um.CreateAsync(user, motDePasse);
        if (!res.Succeeded)
            throw new InvalidOperationException(string.Join("; ", res.Errors.Select(e => e.Description)));
        await um.AddToRoleAsync(user, role);
        return user;
    }

    /// <summary>Génère un PDF d'une page contenant un titre (utilisé uniquement pour les données de démo).</summary>
    private static byte[] PdfMinimal(string texte)
    {
        var contenu = $"BT /F1 24 Tf 72 720 Td ({texte}) Tj ET";
        var objets = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {contenu.Length} >>\nstream\n{contenu}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        };
        var sb = new System.Text.StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (int i = 0; i < objets.Length; i++)
        {
            offsets.Add(sb.Length);
            sb.Append($"{i + 1} 0 obj\n{objets[i]}\nendobj\n");
        }
        var xref = sb.Length;
        sb.Append($"xref\n0 {objets.Length + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {objets.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");
        return System.Text.Encoding.ASCII.GetBytes(sb.ToString());
    }
}
