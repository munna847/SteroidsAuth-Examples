<#
.SYNOPSIS
  Push all SteroidsAuth example folders to individual GitHub repositories (or a single monorepo).
.EXAMPLE
  # After creating an org or account (e.g. SteroidsAuth) and installing `gh` CLI (`gh auth login`):
  .\push-to-github.ps1 -Owner "SteroidsAuth" -CreateWithGh
#>
param(
  [Parameter(Mandatory = $true)]
  [string]$Owner,
  [switch]$CreateWithGh,
  [switch]$SingleMonorepo
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

if ($SingleMonorepo) {
  Set-Location $root
  if (-not (Test-Path ".git")) { git init }
  git add .
  git commit -m "Initial Steroid Auth multi-language examples" | Out-Null
  git branch -M main
  if ($CreateWithGh) {
    gh repo create "$Owner/SteroidsAuth-Examples" --public --source=. --remote=origin --push
  } else {
    git remote remove origin -ErrorAction SilentlyContinue
    git remote add origin "https://github.com/$Owner/SteroidsAuth-Examples.git"
    git push -u origin main
  }
  Write-Host "Pushed monorepo to https://github.com/$Owner/SteroidsAuth-Examples"
  exit 0
}

$repos = Get-ChildItem -Path $root -Directory | Where-Object { $_.Name -like "SteroidsAuth-*" -or $_.Name -eq ".github" }
foreach ($dir in $repos) {
  Push-Location $dir.FullName
  try {
    if (-not (Test-Path ".git")) { git init | Out-Null }
    git add .
    git commit -m "Initial Steroid Auth example" 2>$null | Out-Null
    git branch -M main
    $remoteUrl = "https://github.com/$Owner/$($dir.Name).git"
    if ($CreateWithGh) {
      gh repo create "$Owner/$($dir.Name)" --public --source=. --remote=origin --push
    } else {
      git remote remove origin 2>$null
      git remote add origin $remoteUrl
      git push -u origin main
    }
    Write-Host "Pushed $($dir.Name) -> $remoteUrl"
  } finally {
    Pop-Location
  }
}
