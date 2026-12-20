@echo off
cd /d "%~dp0"
echo Execution des tests unitaires...
dotnet test --logger "console;verbosity=normal" > resultats_tests.txt 2>&1
type resultats_tests.txt
pause
