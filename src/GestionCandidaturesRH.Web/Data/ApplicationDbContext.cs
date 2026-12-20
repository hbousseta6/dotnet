using GestionCandidaturesRH.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GestionCandidaturesRH.Web.Data;

/// <summary>
/// Contexte EF Core. Hérite d'IdentityDbContext pour inclure les tables d'Identity
/// (AspNetUsers, AspNetRoles, AspNetUserRoles…) en plus des tables métier.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<OffreEmploi> Offres => Set<OffreEmploi>();
    public DbSet<Cv> Cvs => Set<Cv>();
    public DbSet<Candidature> Candidatures => Set<Candidature>();
    public DbSet<Entretien> Entretiens => Set<Entretien>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // obligatoire pour les tables Identity

        builder.Entity<OffreEmploi>(e =>
        {
            e.Property(o => o.TypeContrat).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(o => new { o.EstActive, o.DateLimite });
            e.HasOne(o => o.CreePar).WithMany()
             .HasForeignKey(o => o.CreeParId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Cv>(e =>
        {
            e.HasOne(c => c.Candidat).WithMany(u => u.Cvs)
             .HasForeignKey(c => c.CandidatId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Candidature>(e =>
        {
            e.Property(c => c.Statut).HasConversion<string>().HasMaxLength(30);

            // Règle métier garantie par la base : un candidat ne postule qu'une fois à une offre
            e.HasIndex(c => new { c.OffreEmploiId, c.CandidatId }).IsUnique();

            e.HasOne(c => c.Offre).WithMany(o => o.Candidatures)
             .HasForeignKey(c => c.OffreEmploiId).OnDelete(DeleteBehavior.Cascade);

            // Restrict : évite les « multiple cascade paths » refusés par SQL Server
            e.HasOne(c => c.Candidat).WithMany(u => u.Candidatures)
             .HasForeignKey(c => c.CandidatId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.Cv).WithMany(cv => cv.Candidatures)
             .HasForeignKey(c => c.CvId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Entretien>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Statut).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Candidature).WithMany(c => c.Entretiens)
             .HasForeignKey(x => x.CandidatureId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Recruteur).WithMany()
             .HasForeignKey(x => x.RecruteurId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Evaluation>(e =>
        {
            e.Property(x => x.Recommandation).HasConversion<string>().HasMaxLength(20);
            // Relation 1–1 : un entretien a au plus une évaluation
            e.HasOne(x => x.Entretien).WithOne(en => en.Evaluation)
             .HasForeignKey<Evaluation>(x => x.EntretienId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.EntretienId).IsUnique();
            e.HasOne(x => x.Evaluateur).WithMany()
             .HasForeignKey(x => x.EvaluateurId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
