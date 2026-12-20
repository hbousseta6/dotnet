using GestionCandidaturesRH.Tests.Outils;
using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.Services;

namespace GestionCandidaturesRH.Tests;

public class EntretienServiceTests : IDisposable
{
    private static readonly DateTime Maintenant = new(2026, 12, 15, 9, 0, 0);
    private readonly TestDb _t = new();
    private readonly EntretienService _service;

    public EntretienServiceTests() => _service = new EntretienService(_t.Db, new HorlogeFixe(Maintenant));
    public void Dispose() => _t.Dispose();

    private Entretien NouvelEntretien(int candidatureId, DateTime date, string? recruteurId = null) => new()
    {
        CandidatureId = candidatureId,
        DateHeure = date,
        DureeMinutes = 60,
        Type = TypeEntretien.Visioconference,
        LieuOuLien = "https://meet.example/abc",
        RecruteurId = recruteurId
    };

    [Fact]
    public async Task Planifier_CandidaturePreselectionnee_PasseEnEntretienPlanifie()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Preselectionnee);

        var resultat = await _service.PlanifierAsync(NouvelEntretien(c.Id, Maintenant.AddDays(1)));

        Assert.True(resultat.Succes);
        Assert.Equal(StatutCandidature.EntretienPlanifie, _t.Db.Candidatures.Single().Statut);
        Assert.Equal(StatutEntretien.Planifie, _t.Db.Entretiens.Single().Statut);
    }

    [Fact]
    public async Task Planifier_CandidatureNonPreselectionnee_EstRefuse()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Soumise);

        var resultat = await _service.PlanifierAsync(NouvelEntretien(c.Id, Maintenant.AddDays(1)));

        Assert.False(resultat.Succes);
        Assert.Empty(_t.Db.Entretiens);
    }

    [Fact]
    public async Task Planifier_DateDansLePasse_EstRefuse()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Preselectionnee);

        var resultat = await _service.PlanifierAsync(NouvelEntretien(c.Id, Maintenant.AddHours(-2)));

        Assert.False(resultat.Succes);
        Assert.Equal("La date de l'entretien doit être dans le futur.", resultat.Erreur);
    }

    [Fact]
    public async Task Planifier_CreneauQuiChevaucheUnAutreEntretienDuRecruteur_EstRefuse()
    {
        var recruteur = _t.AjouterUtilisateur("RH");
        var c1 = _t.AjouterCandidature(StatutCandidature.Preselectionnee);
        var c2 = _t.AjouterCandidature(StatutCandidature.Preselectionnee);
        var demain10h = Maintenant.Date.AddDays(1).AddHours(10);
        await _service.PlanifierAsync(NouvelEntretien(c1.Id, demain10h, recruteur.Id));          // 10:00–11:00

        var resultat = await _service.PlanifierAsync(NouvelEntretien(c2.Id, demain10h.AddMinutes(30), recruteur.Id)); // 10:30

        Assert.False(resultat.Succes);
        Assert.Equal("Vous avez déjà un entretien sur ce créneau.", resultat.Erreur);
    }

    [Fact]
    public async Task Planifier_CreneauJusteApres_EstAccepte()
    {
        var recruteur = _t.AjouterUtilisateur("RH");
        var c1 = _t.AjouterCandidature(StatutCandidature.Preselectionnee);
        var c2 = _t.AjouterCandidature(StatutCandidature.Preselectionnee);
        var demain10h = Maintenant.Date.AddDays(1).AddHours(10);
        await _service.PlanifierAsync(NouvelEntretien(c1.Id, demain10h, recruteur.Id));

        var resultat = await _service.PlanifierAsync(NouvelEntretien(c2.Id, demain10h.AddHours(1), recruteur.Id)); // 11:00

        Assert.True(resultat.Succes);
    }

    [Fact]
    public async Task Evaluer_CalculeLaNoteGlobalePonderee()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Preselectionnee);
        var e = (await _service.PlanifierAsync(NouvelEntretien(c.Id, Maintenant.AddDays(1)))).Valeur!;

        var resultat = await _service.EvaluerAsync(new Evaluation
        {
            EntretienId = e.Id,
            NoteTechnique = 5, NoteExperience = 4, NoteCommunication = 3, NoteMotivation = 2,
            Recommandation = Recommandation.Recruter
        });

        // 5×0,40 + 4×0,25 + 3×0,20 + 2×0,15 = 3,90
        Assert.True(resultat.Succes);
        Assert.Equal(3.90, resultat.Valeur!.NoteGlobale, precision: 2);
        Assert.Equal(StatutEntretien.Realise, _t.Db.Entretiens.Single().Statut);
    }

    [Fact]
    public async Task Evaluer_UnEntretienDejaEvalue_EstRefuse()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Preselectionnee);
        var e = (await _service.PlanifierAsync(NouvelEntretien(c.Id, Maintenant.AddDays(1)))).Valeur!;
        await _service.EvaluerAsync(new Evaluation { EntretienId = e.Id, NoteTechnique = 3 });

        var resultat = await _service.EvaluerAsync(new Evaluation { EntretienId = e.Id, NoteTechnique = 4 });

        Assert.False(resultat.Succes);
        Assert.Single(_t.Db.Evaluations);
    }

    [Fact]
    public async Task Evaluer_NoteHorsBornes_EstRefuse()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Preselectionnee);
        var e = (await _service.PlanifierAsync(NouvelEntretien(c.Id, Maintenant.AddDays(1)))).Valeur!;

        var resultat = await _service.EvaluerAsync(new Evaluation { EntretienId = e.Id, NoteTechnique = 7 });

        Assert.False(resultat.Succes);
        Assert.Empty(_t.Db.Evaluations);
    }
}
