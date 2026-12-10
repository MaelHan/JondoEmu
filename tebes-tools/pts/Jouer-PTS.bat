@echo off
setlocal EnableExtensions DisableDelayedExpansion
if not exist "%~dp0PTS-Joueurs\Lancer-PTS.cmd" (
  echo Le kit PTS-Joueurs est introuvable dans le dossier du projet.
  pause
  exit /b 1
)
call "%~dp0PTS-Joueurs\Lancer-PTS.cmd"
exit /b %ERRORLEVEL%
