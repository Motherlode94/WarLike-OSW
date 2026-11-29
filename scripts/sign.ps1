# Signe des fichiers avec un certificat de signature de code (Authenticode).
# Utilisé par la CI uniquement quand les secrets SIGN_PFX_BASE64 et SIGN_PFX_PASSWORD existent.
# Le certificat (.pfx) est fourni encodé en base64 ; il est effacé du disque après usage.
param([Parameter(Mandatory)][string[]]$Files)

$ErrorActionPreference = 'Stop'
if (-not $env:SIGN_PFX_BASE64) { throw 'SIGN_PFX_BASE64 est vide.' }

$signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" -ErrorAction SilentlyContinue |
    Sort-Object FullName -Descending | Select-Object -First 1
if (-not $signtool) { throw 'signtool.exe est introuvable (Windows SDK manquant).' }

$folder = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }
$pfx = Join-Path $folder 'osw-signature.pfx'
[IO.File]::WriteAllBytes($pfx, [Convert]::FromBase64String($env:SIGN_PFX_BASE64))
try {
    $resolved = $Files | ForEach-Object { (Resolve-Path $_).Path }
    & $signtool.FullName sign /f $pfx /p $env:SIGN_PFX_PASSWORD /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 @resolved
    if ($LASTEXITCODE -ne 0) { throw "signtool a échoué (code $LASTEXITCODE)." }
}
finally {
    Remove-Item $pfx -Force -ErrorAction SilentlyContinue
}
