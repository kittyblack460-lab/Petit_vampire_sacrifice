@echo off
setlocal EnableExtensions
title Vampire Ascension - Windows 8 Portable

pushd "%~dp0"
if errorlevel 1 (
    echo.
    echo [ERROR] Could not open the game folder.
    echo Please EXTRACT the entire ZIP archive to a normal folder first.
    echo.
    pause
    exit /b 1
)

if not exist "game\index.html" (
    echo.
    echo [ERROR] Game files not found next to Play_VampireAscension.bat.
    echo Please EXTRACT the entire ZIP archive to a folder before running the game.
    echo (Do not double-click inside the ZIP preview window.)
    echo.
    popd
    pause
    exit /b 1
)

if not exist "server\local_server.ps1" (
    echo.
    echo [ERROR] server\local_server.ps1 is missing.
    echo Please re-extract the entire ZIP archive.
    echo.
    popd
    pause
    exit /b 1
)

set "PS_EXE=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS_EXE%" set "PS_EXE=powershell.exe"

echo ========================================================
echo   VAMPIRE ASCENSION - Windows 8 Portable Edition
echo ========================================================
echo.
echo Starting offline local server...
echo Keep this window open while playing. Close it when finished.
echo.

"%PS_EXE%" -NoLogo -NoProfile -ExecutionPolicy Bypass -File "server\local_server.ps1"
set "RC=%ERRORLEVEL%"

popd

if not "%RC%"=="0" (
    echo.
    echo [ERROR] The local server stopped with error code %RC%.
    echo Check the message above for details.
    echo.
    pause
)
exit /b %RC%
