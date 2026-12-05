@echo off
cd /d "%~dp0"
dotnet build ExampleMod.csproj -c Release
if errorlevel 1 exit /b 1
echo Build complete: bin\Release\net472\SubnauticaModelTools.Example.dll
