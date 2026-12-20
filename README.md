# RecrutPro – Système de gestion des candidatures RH

Application ASP.NET Core MVC (.NET 10) + Entity Framework Core 10 + SQL Server (base GestionCandidaturesRH_DB, gérée dans SSMS).
Projet .NET – 4IIR EMSI 2026-2027 : Bousseta Hiba, Hajari Ihssan, Rachki Houda, Rachki Hiba.

## Prérequis
- Visual Studio 2026 (ou SDK .NET 10) avec la charge « Développement web et ASP.NET »
- SQL Server (instance `hebba`) et SQL Server Management Studio (SSMS)

## Lancer le projet
1. Ouvrir `GestionCandidaturesRH.sln`.
2. Clic droit sur la solution > **Restaurer les packages NuGet**, puis **Régénérer la solution** (0 erreur).
3. Dans SSMS, se connecter au serveur `hebba` et exécuter `sql/01_creer_base.sql`
   (crée la base vide `GestionCandidaturesRH_DB`).
4. Vérifier la chaîne de connexion dans `src/GestionCandidaturesRH.Web/appsettings.json` :
   `Data Source=hebba;Initial Catalog=GestionCandidaturesRH_DB;Trusted_Connection=True;...`
   (sur un autre PC, remplacer `hebba` par le nom du serveur affiché dans SSMS).
5. Console du Gestionnaire de package (projet par défaut : GestionCandidaturesRH.Web) :
   `Update-Database` → crée les tables à partir de la migration `InitialCreate`
   (l'application l'applique aussi automatiquement au démarrage).
6. F5 (profil **http** ou **https**). L'application s'ouvre sur `http://localhost:5230`.

En ligne de commande :
```
dotnet restore
dotnet run --project src/GestionCandidaturesRH.Web --launch-profile http
dotnet test
```

## Comptes de démonstration (créés au premier démarrage)
| Rôle | E-mail | Mot de passe |
|---|---|---|
| Recruteur RH | rh@recrutpro.ma | Rh@12345 |
| Candidat | candidat@recrutpro.ma | Candidat@123 |
| Candidat | salma@recrutpro.ma | Candidat@123 |

Mettre `"SeedDemoData": false` dans appsettings.json pour démarrer sans données de démo
(le compte RH est toujours créé).

## Paramètres (appsettings.json)
| Clé | Rôle |
|---|---|
| `ConnectionStrings:DefaultConnection` | Base SQL Server |
| `CvStorage:Dossier` | Dossier de stockage des CV (hors wwwroot) |
| `CvStorage:TailleMaxMo` | Taille maximale d'un CV |
| `CvStorage:ExtensionsAutorisees` | Formats acceptés |
| `SeedDemoData` | Données de démonstration |
