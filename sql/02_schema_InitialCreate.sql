-- 2) Schéma complet généré par EF Core (migration InitialCreate)
-- Facultatif : Update-Database ou le démarrage de l'application produisent le même résultat.
USE [GestionCandidaturesRH_DB];
GO
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [Nom] nvarchar(60) NOT NULL,
    [Prenom] nvarchar(60) NOT NULL,
    [DateInscription] datetime2 NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Cvs] (
    [Id] int NOT NULL IDENTITY,
    [NomFichierOriginal] nvarchar(255) NOT NULL,
    [NomFichierStocke] nvarchar(100) NOT NULL,
    [TypeContenu] nvarchar(100) NOT NULL,
    [TailleOctets] bigint NOT NULL,
    [DateDepot] datetime2 NOT NULL,
    [CandidatId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_Cvs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Cvs_AspNetUsers_CandidatId] FOREIGN KEY ([CandidatId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Offres] (
    [Id] int NOT NULL IDENTITY,
    [Titre] nvarchar(150) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [ProfilRecherche] nvarchar(max) NULL,
    [Departement] nvarchar(80) NOT NULL,
    [Lieu] nvarchar(80) NOT NULL,
    [TypeContrat] nvarchar(20) NOT NULL,
    [DatePublication] datetime2 NOT NULL,
    [DateLimite] datetime2 NOT NULL,
    [EstActive] bit NOT NULL,
    [CreeParId] nvarchar(450) NULL,
    CONSTRAINT [PK_Offres] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Offres_AspNetUsers_CreeParId] FOREIGN KEY ([CreeParId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Candidatures] (
    [Id] int NOT NULL IDENTITY,
    [OffreEmploiId] int NOT NULL,
    [CandidatId] nvarchar(450) NOT NULL,
    [CvId] int NOT NULL,
    [LettreMotivation] nvarchar(4000) NULL,
    [DateCandidature] datetime2 NOT NULL,
    [Statut] nvarchar(30) NOT NULL,
    [CommentaireRh] nvarchar(1000) NULL,
    CONSTRAINT [PK_Candidatures] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Candidatures_AspNetUsers_CandidatId] FOREIGN KEY ([CandidatId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Candidatures_Cvs_CvId] FOREIGN KEY ([CvId]) REFERENCES [Cvs] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Candidatures_Offres_OffreEmploiId] FOREIGN KEY ([OffreEmploiId]) REFERENCES [Offres] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Entretiens] (
    [Id] int NOT NULL IDENTITY,
    [CandidatureId] int NOT NULL,
    [DateHeure] datetime2 NOT NULL,
    [DureeMinutes] int NOT NULL,
    [Type] nvarchar(20) NOT NULL,
    [LieuOuLien] nvarchar(250) NOT NULL,
    [Statut] nvarchar(20) NOT NULL,
    [RecruteurId] nvarchar(450) NULL,
    CONSTRAINT [PK_Entretiens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Entretiens_AspNetUsers_RecruteurId] FOREIGN KEY ([RecruteurId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Entretiens_Candidatures_CandidatureId] FOREIGN KEY ([CandidatureId]) REFERENCES [Candidatures] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Evaluations] (
    [Id] int NOT NULL IDENTITY,
    [EntretienId] int NOT NULL,
    [NoteTechnique] int NOT NULL,
    [NoteExperience] int NOT NULL,
    [NoteCommunication] int NOT NULL,
    [NoteMotivation] int NOT NULL,
    [NoteGlobale] float NOT NULL,
    [Recommandation] nvarchar(20) NOT NULL,
    [Commentaire] nvarchar(2000) NULL,
    [DateEvaluation] datetime2 NOT NULL,
    [EvaluateurId] nvarchar(450) NULL,
    CONSTRAINT [PK_Evaluations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Evaluations_AspNetUsers_EvaluateurId] FOREIGN KEY ([EvaluateurId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Evaluations_Entretiens_EntretienId] FOREIGN KEY ([EntretienId]) REFERENCES [Entretiens] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;

CREATE INDEX [IX_Candidatures_CandidatId] ON [Candidatures] ([CandidatId]);

CREATE INDEX [IX_Candidatures_CvId] ON [Candidatures] ([CvId]);

CREATE UNIQUE INDEX [IX_Candidatures_OffreEmploiId_CandidatId] ON [Candidatures] ([OffreEmploiId], [CandidatId]);

CREATE INDEX [IX_Cvs_CandidatId] ON [Cvs] ([CandidatId]);

CREATE INDEX [IX_Entretiens_CandidatureId] ON [Entretiens] ([CandidatureId]);

CREATE INDEX [IX_Entretiens_RecruteurId] ON [Entretiens] ([RecruteurId]);

CREATE UNIQUE INDEX [IX_Evaluations_EntretienId] ON [Evaluations] ([EntretienId]);

CREATE INDEX [IX_Evaluations_EvaluateurId] ON [Evaluations] ([EvaluateurId]);

CREATE INDEX [IX_Offres_CreeParId] ON [Offres] ([CreeParId]);

CREATE INDEX [IX_Offres_EstActive_DateLimite] ON [Offres] ([EstActive], [DateLimite]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261220095529_InitialCreate', N'10.0.15');

COMMIT;
GO

