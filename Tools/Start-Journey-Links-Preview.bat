@echo off
setlocal
cd /d "%~dp0"
if exist "ForestPrototype.exe" (
 start "" "ForestPrototype.exe" --journey-links-preview
) else if exist "..\Builds\Current\ForestPrototype.exe" (
 cd /d "..\Builds\Current"
 start "" "ForestPrototype.exe" --journey-links-preview
) else (
 echo ForestPrototype.exe not found. Build Windows first.
 pause
)
