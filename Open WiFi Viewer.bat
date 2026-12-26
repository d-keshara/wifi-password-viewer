@echo off
start "WiFi Viewer" /min powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -File "%~dp0WiFiViewer.ps1"
