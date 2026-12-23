@echo off
rem Deletes the old "content-api" section of the guide (it is "http-api" now), and then this file.
cd /d "%~dp0"

if not exist "guide\http-api\other-resources.md" (
  echo The new section "guide\http-api" is not found, nothing is deleted.
  pause
  exit /b 1
)

if exist "guide\content-api" rd /s /q "guide\content-api"
if exist "_site\guide\content-api" rd /s /q "_site\guide\content-api"

if exist "guide\content-api" (
  echo The folder "guide\content-api" is in use, close the programs that use it and run this file again.
  pause
  exit /b 1
)

echo Done.
(goto) 2>nul & del "%~f0"
