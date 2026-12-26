@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:WiFiPasswordViewer.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll App.cs Profiles.cs Wlan.cs QrCode.cs
if errorlevel 1 (echo Build failed. & pause & exit /b 1)
echo Built WiFiPasswordViewer.exe
