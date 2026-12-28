@echo off
cd /d "%~dp0"
py -3 preview_web.py
if errorlevel 1 pause
