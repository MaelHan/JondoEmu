@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
set "LOCAL_LAUNCHER=%~dp0Dofus\Dofus.bat"
if /I "%~1"=="--help" goto help
if not exist "%LOCAL_LAUNCHER%" goto missing
if not "%~2"=="" goto usage
if "%~1"=="" goto menu
call :run "%~1"
exit /b %ERRORLEVEL%

:menu
cls
title Dofus Infinite - Serveur local
echo ==========================================
echo      Dofus Infinite - Serveur LOCAL
echo ==========================================
echo.
echo   1. Demarrer le serveur local
echo   2. Arreter le serveur local
echo   3. Redemarrer le serveur local
echo   4. Voir l'etat
echo   0. Fermer ce menu
echo.
choice /C 12340 /N /M "Votre choix : "
set "LOCAL_CHOICE=%ERRORLEVEL%"
if "%LOCAL_CHOICE%"=="5" exit /b 0
set "LOCAL_ACTION="
if "%LOCAL_CHOICE%"=="1" set "LOCAL_ACTION=start"
if "%LOCAL_CHOICE%"=="2" set "LOCAL_ACTION=stop"
if "%LOCAL_CHOICE%"=="3" set "LOCAL_ACTION=restart"
if "%LOCAL_CHOICE%"=="4" set "LOCAL_ACTION=status"
if not defined LOCAL_ACTION goto menu
echo.
call :run "%LOCAL_ACTION%"
echo.
pause
goto menu

:run
if /I "%~1"=="start" goto run_start
if /I "%~1"=="stop" goto run_stop
if /I "%~1"=="restart" goto run_restart
if /I "%~1"=="status" goto run_status
goto usage

:run_start
call "%LOCAL_LAUNCHER%" server
exit /b %ERRORLEVEL%

:run_stop
call "%LOCAL_LAUNCHER%" stop
exit /b %ERRORLEVEL%

:run_restart
call "%LOCAL_LAUNCHER%" stop
if not "%ERRORLEVEL%"=="0" exit /b %ERRORLEVEL%
call "%LOCAL_LAUNCHER%" server
exit /b %ERRORLEVEL%

:run_status
call "%LOCAL_LAUNCHER%" status
exit /b %ERRORLEVEL%

:help
echo Serveur local Dofus Infinite : demarrer, arreter, redemarrer et voir l'etat.
echo Double-cliquer sur ce fichier pour ouvrir le menu.
echo Fermer le menu laisse le serveur dans son etat actuel.
echo L'arret et le redemarrage deconnectent les joueurs du serveur local.
echo.
echo Usage : Serveur-Local.bat [start^|stop^|restart^|status^|--help]
exit /b 0

:usage
echo Usage : Serveur-Local.bat [start^|stop^|restart^|status^|--help]
exit /b 2

:missing
echo Controleur introuvable : "%LOCAL_LAUNCHER%"
echo Placer Serveur-Local.bat dans le dossier DofusInfinite.
if "%~1"=="" pause
exit /b 1
