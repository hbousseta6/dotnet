using GestionCandidaturesRH.Web.Models;

namespace GestionCandidaturesRH.Tests;

public class EvaluationTests
{
    [Fact]
    public void LesPoidsDesCriteres_ValentUnAuTotal()
        => Assert.Equal(1.0, Evaluation.PoidsTechnique + Evaluation.PoidsExperience
                           + Evaluation.PoidsCommunication + Evaluation.PoidsMotivation, precision: 10);

    [Theory]
    [InlineData(5, 5, 5, 5, 5.00)]
    [InlineData(0, 0, 0, 0, 0.00)]
    [InlineData(4, 3, 5, 2, 3.65)] // 1,60 + 0,75 + 1,00 + 0,30
    public void CalculerNoteGlobale_AppliqueLaPonderation(int tech, int exp, int comm, int motiv, double attendu)
    {
        var ev = new Evaluation { NoteTechnique = tech, NoteExperience = exp, NoteCommunication = comm, NoteMotivation = motiv };
        Assert.Equal(attendu, ev.CalculerNoteGlobale(), precision: 2);
    }

    [Fact]
    public void OffreEmploi_EstOuverte_SeulementSiActiveEtNonExpiree()
    {
        Assert.True(new OffreEmploi { EstActive = true, DateLimite = DateTime.Today }.EstOuverte);
        Assert.False(new OffreEmploi { EstActive = true, DateLimite = DateTime.Today.AddDays(-1) }.EstOuverte);
        Assert.False(new OffreEmploi { EstActive = false, DateLimite = DateTime.Today.AddDays(5) }.EstOuverte);
    }
}
