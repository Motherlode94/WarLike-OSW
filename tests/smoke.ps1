# Test de l'interface sur un vrai Windows : lance l'application, vérifie la fenêtre,
# les listes et la recherche via UI Automation, puis enregistre une capture d'écran.
# À lancer avec Windows PowerShell :  powershell -File tests\smoke.ps1 -Exe chemin\WarLikeOSW.exe
param(
    [Parameter(Mandatory)][string]$Exe,
    [string]$Screenshot = 'smoke.png'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing

$AE = [System.Windows.Automation.AutomationElement]
$Scope = [System.Windows.Automation.TreeScope]
$Type = [System.Windows.Automation.ControlType]

function Find-ByName($root, [string]$name) {
    $condition = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $name)
    return $root.FindFirst($Scope::Descendants, $condition)
}

function Wait-Until([scriptblock]$test, [string]$what, [int]$seconds = 15) {
    $deadline = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $deadline) {
        if (& $test) { Write-Host "OK    $what"; return }
        Start-Sleep -Milliseconds 300
    }
    throw "ÉCHEC $what"
}

function Count-Items($list) {
    $condition = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $Type::ListItem)
    return $list.FindAll($Scope::Children, $condition).Count
}

function Save-Screenshot([string]$path) {
    try {
        $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
        $bitmap = New-Object System.Drawing.Bitmap($bounds.Width, $bounds.Height)
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $graphics.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
        $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
        $graphics.Dispose(); $bitmap.Dispose()
        Write-Host "Capture : $path"
    }
    catch { Write-Host "Capture impossible : $_" }
}

if (-not (Test-Path $Exe)) { throw "Introuvable : $Exe" }
$process = Start-Process -FilePath $Exe -PassThru
try {
    Wait-Until {
        $process.Refresh()
        if ($process.HasExited) { throw "L'application s'est arrêtée au démarrage (code $($process.ExitCode))." }
        $process.MainWindowHandle -ne [IntPtr]::Zero
    } 'la fenêtre principale apparaît' 60

    $window = $AE::FromHandle($process.MainWindowHandle)
    Wait-Until { $window.Current.Name -eq 'WarLike OSW' } 'le titre est « WarLike OSW »'

    $services = $null
    Wait-Until { $script:services = Find-ByName $window 'Services WarLike'; $null -ne $script:services } 'la liste des services existe'
    Wait-Until { (Count-Items $script:services) -ge 5 } 'la liste des services est remplie'
    Wait-Until { $null -ne (Find-ByName $window 'Applications Windows') } 'la liste des applications existe'

    $search = Find-ByName $window 'Rechercher un service ou une application'
    if ($null -eq $search) { throw 'ÉCHEC le champ de recherche est introuvable' }
    $value = $search.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)

    Save-Screenshot $Screenshot

    $value.SetValue('radïo')
    Wait-Until { (Count-Items $script:services) -eq 1 } 'la recherche « radïo » (avec accent) garde un seul service'
    Wait-Until { $null -ne (Find-ByName $script:services 'WarLike Radio') } 'ce service est WarLike Radio'

    $value.SetValue('zzzz-introuvable')
    Wait-Until { $null -ne (Find-ByName $window 'Aucun service ne correspond.') } 'une recherche sans résultat affiche le message vide'

    $value.SetValue('')
    Wait-Until { (Count-Items $script:services) -ge 5 } 'effacer la recherche rétablit la liste'

    $process.Refresh()
    if ($process.HasExited) { throw "ÉCHEC l'application s'est arrêtée pendant le test" }
    Write-Host 'Test de l''interface réussi.'
}
catch {
    Save-Screenshot ($Screenshot -replace '\.png$', '-echec.png')
    throw
}
finally {
    if (-not $process.HasExited) {
        $null = $process.CloseMainWindow()
        if (-not $process.WaitForExit(5000)) { $process.Kill() }
    }
}
