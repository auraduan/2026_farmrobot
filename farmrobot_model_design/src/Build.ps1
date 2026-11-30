param([string]$InstallRoot)
$ErrorActionPreference = 'Stop'
if (!$InstallRoot) {
    $InstallRoot = (Get-ItemProperty 'HKLM:\SOFTWARE\SolidWorks\SOLIDWORKS 2026\Setup').'SolidWorks Folder'
}
$interop = Join-Path $InstallRoot 'api\redist\SolidWorks.Interop.sldworks.dll'
Add-Type -Path $interop
$root = Split-Path $PSScriptRoot -Parent
Add-Type -Path (Join-Path $PSScriptRoot 'Robot.cs') -ReferencedAssemblies @($interop, (Join-Path $PSHOME "ref/System.Collections.dll"))
$config = Get-Content (Join-Path $root 'config\parameters.json') -Raw | ConvertFrom-Json -AsHashtable
$parameters = [System.Collections.Generic.Dictionary[string,double]]::new()
foreach ($key in $config.Keys) { $parameters.Add($key, [double]$config[$key]) }
$builder = [Robot]::new($root, $parameters)
$builder.Build()
$builder.Audit()
foreach ($name in 'Isometric','Front','Side','Rear') {
    $bmp = Join-Path $root "exports\$name.bmp"
    & "$PSScriptRoot\SavePng.ps1" $bmp (Join-Path $root "exports\$name.png")
    Remove-Item -LiteralPath $bmp
}

