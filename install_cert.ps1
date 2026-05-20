# Ce script doit être exécuté en tant qu'Administrateur pour approuver le certificat de test de NeoClicker.
# Faites un clic droit sur ce fichier et choisissez "Exécuter avec PowerShell" (ou lancez-le depuis une console Admin).

$pfxPath = Join-Path $PSScriptRoot "NeoClickerMsixPublish\devcert.pfx"
$msixPath = Join-Path $PSScriptRoot "NeoClicker_Setup.msix"

if (-not (Test-Path $pfxPath)) {
    Write-Error "Fichier certificat devcert.pfx introuvable à l'emplacement : $pfxPath"
    Pause
    exit
}

# Vérifier si la console est exécutée en tant qu'administrateur
$identity = [System.Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object System.Security.Principal.WindowsPrincipal($identity)
$isAdmin = $principal.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Warning "AVERTISSEMENT : Ce script doit être exécuté avec les droits Administrateur pour modifier le magasin de certificats de la machine."
    Write-Host "Tentative de relance du script en mode Administrateur..."
    Start-Process powershell -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    exit
}

try {
    $password = ConvertTo-SecureString "password" -AsPlainText -Force
    
    Write-Host "1. Importation du certificat de test dans la machine locale (Trusted People)..." -ForegroundColor Cyan
    Import-PfxCertificate -FilePath $pfxPath -CertStoreLocation Cert:\LocalMachine\TrustedPeople -Password $password | Out-Null
    
    Write-Host "2. Importation du certificat de test dans la machine locale (Root)..." -ForegroundColor Cyan
    Import-PfxCertificate -FilePath $pfxPath -CertStoreLocation Cert:\LocalMachine\Root -Password $password | Out-Null
    
    Write-Host "`n[SUCCÈS] Le certificat a été approuvé avec succès par le système." -ForegroundColor Green
    Write-Host "Installation de l'application MSIX en cours..." -ForegroundColor Cyan
    
    Add-AppxPackage -Path $msixPath
    Write-Host "`n[SUCCÈS] NeoClicker a été installé avec succès sur votre ordinateur !" -ForegroundColor Green
}
catch {
    Write-Error "Une erreur s'est produite lors de l'installation : $_"
}

Write-Host "`nAppuyez sur n'importe quelle touche pour fermer cette fenêtre..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
