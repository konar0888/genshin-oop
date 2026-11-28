# Збирає консольну і графічну версії в готові до запуску zip-архіви.
# Запуск з кореня репозиторію:
#   powershell -ExecutionPolicy Bypass -File build.ps1

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$out = Join-Path $root "publish"

if (Test-Path $out) { Remove-Item $out -Recurse -Force }

Write-Host "== Тести ==" -ForegroundColor Cyan
dotnet test (Join-Path $root "oop.sln") -c Release
if ($LASTEXITCODE -ne 0) { throw "Тести не пройшли, збірку зупинено." }

$common = @("-c", "Release", "-r", "win-x64", "--self-contained", "true",
            "-p:PublishSingleFile=true", "-p:DebugType=none")

Write-Host "== Консольна версія ==" -ForegroundColor Cyan
dotnet publish (Join-Path $root "UI/UI.csproj") @common -o (Join-Path $out "cli")
if ($LASTEXITCODE -ne 0) { throw "Не вдалося зібрати UI." }

Write-Host "== Графічна версія ==" -ForegroundColor Cyan
dotnet publish (Join-Path $root "Gui/Gui.csproj") @common "-p:IncludeNativeLibrariesForSelfExtract=true" -o (Join-Path $out "gui")
if ($LASTEXITCODE -ne 0) { throw "Не вдалося зібрати Gui." }

Write-Host "== Архіви ==" -ForegroundColor Cyan
Compress-Archive -Path (Join-Path $out "cli/*") -DestinationPath (Join-Path $out "GenshinCatalog-cli-win-x64.zip")
Compress-Archive -Path (Join-Path $out "gui/*") -DestinationPath (Join-Path $out "GenshinCatalog-gui-win-x64.zip")

Write-Host ""
Write-Host "Готово. Архіви лежать у $out" -ForegroundColor Green
Get-ChildItem $out -Filter *.zip | ForEach-Object { "{0}  {1:N1} MB" -f $_.Name, ($_.Length / 1MB) }
