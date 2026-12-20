using System.Text;
using GestionCandidaturesRH.Tests.Outils;
using GestionCandidaturesRH.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

namespace GestionCandidaturesRH.Tests;

public class CvStorageServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly string _dossier = Path.Combine(Path.GetTempPath(), "cvs-tests-" + Guid.NewGuid().ToString("N"));
    private readonly CvStorageService _service;

    public CvStorageServiceTests()
    {
        var options = Options.Create(new CvStorageOptions { Dossier = _dossier, TailleMaxMo = 1 });
        _service = new CvStorageService(_t.Db, options, new EnvFactice());
    }

    public void Dispose()
    {
        _t.Dispose();
        if (Directory.Exists(_dossier)) Directory.Delete(_dossier, recursive: true);
    }

    private static IFormFile Fichier(string nom, int taille, string type = "application/pdf")
    {
        var flux = new MemoryStream(Encoding.ASCII.GetBytes(new string('x', taille)));
        return new FormFile(flux, 0, taille, "fichier", nom) { Headers = new HeaderDictionary(), ContentType = type };
    }

    [Theory]
    [InlineData("cv.pdf")]
    [InlineData("CV_Final.DOCX")]
    public void Valider_FormatAutorise_RetourneNull(string nom)
        => Assert.Null(_service.Valider(Fichier(nom, 500)));

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("photo.png")]
    [InlineData("cv.pdf.js")]
    public void Valider_FormatInterdit_RetourneUneErreur(string nom)
        => Assert.StartsWith("Format non accepté", _service.Valider(Fichier(nom, 500)));

    [Fact]
    public void Valider_FichierTropVolumineux_RetourneUneErreur()
        => Assert.Equal("Le fichier dépasse la taille maximale de 1 Mo.", _service.Valider(Fichier("cv.pdf", 1024 * 1024 + 1)));

    [Fact]
    public void Valider_FichierVide_RetourneUneErreur()
        => Assert.Equal("Veuillez sélectionner un fichier.", _service.Valider(Fichier("cv.pdf", 0)));

    [Fact]
    public async Task Enregistrer_EcritLeFichierSousUnNomGenereEtSauvegardeLesMetadonnees()
    {
        var candidat = _t.AjouterUtilisateur();

        var cv = await _service.EnregistrerAsync(Fichier("Mon CV.pdf", 2048), candidat.Id);

        Assert.Equal("Mon CV.pdf", cv.NomFichierOriginal);
        Assert.NotEqual(cv.NomFichierOriginal, cv.NomFichierStocke);   // nom aléatoire (GUID)
        Assert.True(File.Exists(_service.CheminComplet(cv)));
        Assert.Equal(2048, new FileInfo(_service.CheminComplet(cv)).Length);
        Assert.Single(_t.Db.Cvs);
    }

    private sealed class EnvFactice : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Test";
    }
}
