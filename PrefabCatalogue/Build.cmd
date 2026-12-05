@echo off
cd /d "%~dp0"
dotnet build PrefabCatalogue.csproj -c Release
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)
echo Build complete: bin\Release\net472\PrefabCatalogue.dll
pause
