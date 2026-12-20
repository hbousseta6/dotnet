@echo off
cd /d "%~dp0"
echo Lancement de RecrutPro sur http://localhost:5230 ...
dotnet run --project src\GestionCandidaturesRH.Web --launch-profile http
pause
