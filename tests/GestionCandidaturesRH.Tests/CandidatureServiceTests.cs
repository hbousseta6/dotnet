using GestionCandidaturesRH.Tests.Outils;
using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.Services;

namespace GestionCandidaturesRH.Tests;

public class CandidatureServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly CandidatureService _service;

    public CandidatureServiceTests() => _service = new CandidatureService(_t.Db);
    public void Dispose() => _t.Dispose();

    [Fact]
    public async Task Postuler_OffreOuverte_CreeUneCandidatureSoumise()
    {
        var candidat = _t.AjouterUtilisateur();
        var offre = _t.AjouterOffre();
        var cv = _t.AjouterCv(candidat.Id);

        var resultat = await _service.PostulerAsync(offre.Id, candidat.Id, cv.Id, "Motivé");

        Assert.True(resultat.Succes);
        Assert.Equal(StatutCandidature.Soumise, resultat.Valeur!.Statut);
        Assert.Single(_t.Db.Candidatures);
    }

    [Fact]
    public async Task Postuler_DeuxFoisALaMemeOffre_EstRefuse()
    {
        var candidat = _t.AjouterUtilisateur();
        var offre = _t.AjouterOffre();
        var cv = _t.AjouterCv(candidat.Id);
        await _service.PostulerAsync(offre.Id, candidat.Id, cv.Id, null);

        var resultat = await _service.PostulerAsync(offre.Id, candidat.Id, cv.Id, null);

        Assert.False(resultat.Succes);
        Assert.Equal("Vous avez déjà postulé à cette offre.", resultat.Erreur);
        Assert.Single(_t.Db.Candidatures);
    }

    [Theory]
    [InlineData(true, -1)]   // date limite dépassée
    [InlineData(false, 10)]  // offre désactivée
    public async Task Postuler_OffreFermee_EstRefuse(bool active, int joursRestants)
    {
        var candidat = _t.AjouterUtilisateur();
        var offre = _t.AjouterOffre(active, joursRestants);
        var cv = _t.AjouterCv(candidat.Id);

        var resultat = await _service.PostulerAsync(offre.Id, candidat.Id, cv.Id, null);

        Assert.False(resultat.Succes);
        Assert.Empty(_t.Db.Candidatures);
    }

    [Fact]
    public async Task Postuler_AvecLeCvDUnAutreCandidat_EstRefuse()
    {
        var candidat = _t.AjouterUtilisateur();
        var autre = _t.AjouterUtilisateur("Autre");
        var cvAutre = _t.AjouterCv(autre.Id);

        var resultat = await _service.PostulerAsync(_t.AjouterOffre().Id, candidat.Id, cvAutre.Id, null);

        Assert.False(resultat.Succes);
        Assert.Equal("Le CV sélectionné est invalide.", resultat.Erreur);
    }

    [Theory]
    [InlineData(StatutCandidature.Soumise, StatutCandidature.EnEtude, true)]
    [InlineData(StatutCandidature.EnEtude, StatutCandidature.Preselectionnee, true)]
    [InlineData(StatutCandidature.EntretienPlanifie, StatutCandidature.Acceptee, true)]
    [InlineData(StatutCandidature.Soumise, StatutCandidature.Acceptee, false)]
    [InlineData(StatutCandidature.Refusee, StatutCandidature.EnEtude, false)]
    [InlineData(StatutCandidature.Acceptee, StatutCandidature.Retiree, false)]
    public void TransitionAutorisee_RespecteLeCycleDeVie(StatutCandidature de, StatutCandidature vers, bool attendu)
        => Assert.Equal(attendu, CandidatureService.TransitionAutorisee(de, vers));

    [Fact]
    public async Task ChangerStatut_TransitionInterdite_NeModifiePasLaCandidature()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Soumise);

        var resultat = await _service.ChangerStatutAsync(c.Id, StatutCandidature.Acceptee, null);

        Assert.False(resultat.Succes);
        Assert.Equal(StatutCandidature.Soumise, _t.Db.Candidatures.Single().Statut);
    }

    [Fact]
    public async Task ChangerStatut_TransitionValide_EnregistreLeCommentaire()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Soumise);

        var resultat = await _service.ChangerStatutAsync(c.Id, StatutCandidature.EnEtude, "  Profil intéressant ");

        Assert.True(resultat.Succes);
        var enBase = _t.Db.Candidatures.Single();
        Assert.Equal(StatutCandidature.EnEtude, enBase.Statut);
        Assert.Equal("Profil intéressant", enBase.CommentaireRh);
    }

    [Fact]
    public async Task Retirer_CandidatureDejaAcceptee_EstRefuse()
    {
        var c = _t.AjouterCandidature(StatutCandidature.Acceptee);

        var resultat = await _service.RetirerAsync(c.Id, c.CandidatId);

        Assert.False(resultat.Succes);
        Assert.Equal(StatutCandidature.Acceptee, _t.Db.Candidatures.Single().Statut);
    }
}
