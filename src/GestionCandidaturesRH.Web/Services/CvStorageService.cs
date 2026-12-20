using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using Microsoft.Extensions.Options;

namespace GestionCandidaturesRH.Web.Services;

/// <summary>Paramètres de la section « CvStorage » d'appsettings.json.</summary>
public class CvStorageOptions
{
    public string Dossier { get; set; } = "App_Data/cvs";
    public int TailleMaxMo { get; set; } = 5;
    public string[] ExtensionsAutorisees { get; set; } = { ".pdf", ".doc", ".docx" };
}

public interface ICvStorageService
{
    string? Valider(IFormFile? fichier);
    Task<Cv> EnregistrerAsync(IFormFile fichier, string candidatId);
    string CheminComplet(Cv cv);
    void SupprimerFichier(Cv cv);
}

/// <summary>Validation et stockage des fichiers CV sur disque (hors de wwwroot, donc non accessibles par URL).</summary>
public class CvStorageService : ICvStorageService
{
    private readonly ApplicationDbContext _db;
    private readonly CvStorageOptions _options;
    private readonly string _dossierAbsolu;

    public CvStorageService(ApplicationDbContext db, IOptions<CvStorageOptions> options, IWebHostEnvironment env)
    {
        _db = db;
        _options = options.Value;
        _dossierAbsolu = Path.IsPathRooted(_options.Dossier)
            ? _options.Dossier
            : Path.Combine(env.ContentRootPath, _options.Dossier);
        Directory.CreateDirectory(_dossierAbsolu);
    }

    /// <returns>null si le fichier est valide, sinon le message d'erreur.</returns>
    public string? Valider(IFormFile? fichier)
    {
        if (fichier is null || fichier.Length == 0)
            return "Veuillez sélectionner un fichier.";

        var extension = Path.GetExtension(fichier.FileName).ToLowerInvariant();
        if (!_options.ExtensionsAutorisees.Contains(extension))
            return $"Format non accepté. Formats autorisés : {string.Join(", ", _options.ExtensionsAutorisees)}.";

        if (fichier.Length > _options.TailleMaxMo * 1024L * 1024L)
            return $"Le fichier dépasse la taille maximale de {_options.TailleMaxMo} Mo.";

        return null;
    }

    public async Task<Cv> EnregistrerAsync(IFormFile fichier, string candidatId)
    {
        var erreur = Valider(fichier);
        if (erreur is not null) throw new InvalidOperationException(erreur);

        var extension = Path.GetExtension(fichier.FileName).ToLowerInvariant();
        var nomStocke = $"{Guid.NewGuid():N}{extension}";

        await using (var flux = File.Create(Path.Combine(_dossierAbsolu, nomStocke)))
        {
            await fichier.CopyToAsync(flux);
        }

        var cv = new Cv
        {
            NomFichierOriginal = Path.GetFileName(fichier.FileName),
            NomFichierStocke = nomStocke,
            TypeContenu = string.IsNullOrEmpty(fichier.ContentType) ? "application/octet-stream" : fichier.ContentType,
            TailleOctets = fichier.Length,
            DateDepot = DateTime.Now,
            CandidatId = candidatId
        };
        _db.Cvs.Add(cv);
        await _db.SaveChangesAsync();
        return cv;
    }

    public string CheminComplet(Cv cv) => Path.Combine(_dossierAbsolu, cv.NomFichierStocke);

    public void SupprimerFichier(Cv cv)
    {
        var chemin = CheminComplet(cv);
        if (File.Exists(chemin)) File.Delete(chemin);
    }
}
