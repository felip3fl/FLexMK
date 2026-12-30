@echo off
setlocal
cd /d "%~dp0"
set "exe=bin\Debug\net11.0-windows10.0.26100.0\win-x64\Placar.exe"
if not exist "%exe%" goto rebuild
if not exist "bin\Debug\net11.0-windows10.0.26100.0\win-x64\Placar.dll" goto rebuild
if not exist "%exe:Placar.exe=Core.dll%" goto rebuild
if not exist "%exe:Placar.exe=Infra.dll%" goto rebuild
start "" "%exe%"
exit /b
:rebuild
call "%~dp0Compilar.cmd"
