@echo off
rem Builds the documentation into the "_site" folder, which is ready to be deployed.
setlocal
cd /d "%~dp0"

where docfx >nul 2>nul

if errorlevel 1 (
  echo DocFX isn't found, install it: dotnet tool install -g docfx
  pause
  exit /b 1
)

rem The generated folders are deleted, so the pages that don't exist anymore aren't deployed.
if exist "_site" rd /s /q "_site"
if exist "api" rd /s /q "api"

rem DocFX can be built for an older version of .NET than the installed one.
set DOTNET_ROLL_FORWARD=Major
docfx docfx.json

if errorlevel 1 (
  echo The documentation isn't built.
  pause
  exit /b 1
)

echo The documentation is in the "_site" folder.
pause
