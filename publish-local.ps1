# Publishes the AILin packages from your own PC to GitHub Packages (when GitHub Actions is not available).
# Needs a GitHub token with write:packages:  $env:GITHUB_PACKAGES_TOKEN = "ghp_..."
# Run in PowerShell in this folder:           .\publish-local.ps1
$ErrorActionPreference = "Stop"
if (-not $env:GITHUB_PACKAGES_TOKEN) { throw "Bitte zuerst `$env:GITHUB_PACKAGES_TOKEN setzen (Token mit write:packages)." }
dotnet test AILin.slnx --configuration Release
if ($LASTEXITCODE -ne 0) { throw "Tests fehlgeschlagen" }
dotnet pack AILin.slnx --configuration Release --output artifacts
if ($LASTEXITCODE -ne 0) { throw "Pack fehlgeschlagen" }
Get-ChildItem artifacts\*.nupkg | ForEach-Object {
    dotnet nuget push $_.FullName --source "https://nuget.pkg.github.com/EhsanHn-code/index.json" --api-key $env:GITHUB_PACKAGES_TOKEN --skip-duplicate
}
