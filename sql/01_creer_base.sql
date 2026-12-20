-- 1) Création de la base (à exécuter dans SSMS, connecté au serveur hebba)
IF DB_ID(N'GestionCandidaturesRH_DB') IS NULL
    CREATE DATABASE [GestionCandidaturesRH_DB];
GO
