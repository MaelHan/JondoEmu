@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
set "PTS_SCRIPT=%~dp0Maintenance\PTS\pts-control.ps1"
if not exist "%PTS_SCRIPT%" set "PTS_SCRIPT=%~dp0pts-control.ps1"
if not exist "%PTS_SCRIPT%" goto missing
if /I "%~1"=="--help" goto help

:menu
cls
echo ==========================================
echo       Dofus Infinite - Serveur PTS
echo ==========================================
echo.
echo   1. Demarrer et ouvrir le PTS
echo   2. Arreter le serveur de jeu
echo   3. Redemarrer le PTS
echo   4. Voir l'etat
echo   5. Ouvrir le portail de l'hebergeur
echo   0. Quitter
echo.
choice /C 123450 /N /M "Votre choix : "
set "PTS_CHOICE=%ERRORLEVEL%"
if "%PTS_CHOICE%"=="6" exit /b 0
if "%PTS_CHOICE%"=="5" goto portal
if "%PTS_CHOICE%"=="1" set "PTS_ACTION=Start"
if "%PTS_CHOICE%"=="2" set "PTS_ACTION=Stop"
if "%PTS_CHOICE%"=="3" set "PTS_ACTION=Restart"
if "%PTS_CHOICE%"=="4" set "PTS_ACTION=Status"
if not defined PTS_ACTION goto menu
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%PTS_SCRIPT%" -Action "%PTS_ACTION%"
set "PTS_ACTION="
echo.
pause
goto menu

:portal
start "" "https://www.customercontrolpanel.de/start.php"
goto menu

:help
echo Menu PTS : demarrer, arreter, redemarrer et afficher l'etat du VPS.
echo Le script utilise la cle SSH existante et verifie l'identite du VPS.
exit /b 0

:missing
echo Outil manquant : Maintenance\PTS\pts-control.ps1
pause
exit /b 1
