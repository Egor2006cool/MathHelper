@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -File "%~dp0Rewrite-GitHistory.ps1"
