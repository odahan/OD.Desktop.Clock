<#
.SYNOPSIS
    Compile et publie l'horloge en un exécutable autonome.

.DESCRIPTION
    Produit Clock.exe dans le dossier Publish à la racine du dépôt.
    L'exécutable embarque le runtime .NET : aucun prérequis à installer.
#>

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$project = Join-Path $root 'Clock\Clock.csproj'
$publishDir = Join-Path $root 'Publish'
$stagingDir = $null
$exitCode = 0

try {
    if (-not (Test-Path -LiteralPath $project)) {
        throw "Projet introuvable : $project"
    }

    if ($null -eq (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw "La commande 'dotnet' est introuvable. Installez le SDK .NET 10 ou ajoutez-le au PATH."
    }

    Write-Host "Compilation et publication de l'horloge..." -ForegroundColor Cyan
    Write-Host "  Projet : $project"
    Write-Host "  Sortie : $publishDir"
    Write-Host ""

    $stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ("ClockPublish_" + [Guid]::NewGuid().ToString('N'))

    & dotnet publish $project `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        --nologo `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=embedded `
        --output $stagingDir

    if ($LASTEXITCODE -ne 0) {
        throw "La compilation a echoue (code $LASTEXITCODE)."
    }

    $stagedExe = Join-Path $stagingDir 'Clock.exe'
    if (-not (Test-Path -LiteralPath $stagedExe)) {
        throw "L'executable attendu est introuvable : $stagedExe"
    }

    # Remplacer le dossier de publication uniquement une fois la compilation
    # réussie, pour ne pas perdre l'exe précédent en cas d'erreur.
    if (Test-Path -LiteralPath $publishDir) {
        Remove-Item -LiteralPath $publishDir -Recurse -Force
    }

    New-Item -ItemType Directory -Path $publishDir -Force | Out-Null
    Copy-Item -Path (Join-Path $stagingDir '*') -Destination $publishDir -Recurse -Force

    $exe = Join-Path $publishDir 'Clock.exe'
    $sizeMb = [math]::Round((Get-Item -LiteralPath $exe).Length / 1MB, 1)

    $files = @(Get-ChildItem -LiteralPath $publishDir -File)
    if ($files.Count -gt 1) {
        Write-Warning "Le dossier Publish contient $($files.Count) fichiers au lieu d'un seul exe."
    }

    Write-Host ""
    Write-Host "Publication reussie." -ForegroundColor Green
    Write-Host "  $exe ($sizeMb Mo)"
}
catch {
    Write-Host ""
    Write-Host "ERREUR : $($_.Exception.Message)" -ForegroundColor Red
    $exitCode = 1
}
finally {
    if ($stagingDir -and (Test-Path -LiteralPath $stagingDir)) {
        Remove-Item -LiteralPath $stagingDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

exit $exitCode
