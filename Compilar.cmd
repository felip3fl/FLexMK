@echo off
cd /d "%~dp0"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "APPDATA=%CD%\obj\profile"
dotnet build WinUiInterface.csproj
if errorlevel 1 (
 pause
 exit /b 1
)
start "" "bin\Debug\net11.0-windows10.0.26100.0\win-x64\Placar.exe"
