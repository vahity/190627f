[CmdletBinding()]
param(
    [ValidateSet('Verify','Draft','Rebuild')][string]$Mode = 'Verify',
    [string]$Blender = 'D:\app\Blender\blender.exe'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if ($root -ne 'D:\Projet\190627f\ArtSource') { throw 'Unexpected ArtSource root' }
for ($directory = Get-Item -LiteralPath $root; $null -ne $directory; $directory=$directory.Parent) {
    if ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw $directory.FullName }
}
foreach ($item in Get-ChildItem -LiteralPath $root -Recurse -Force) {
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw $item.FullName }
}
function Invoke-TitanBlender([string]$ScriptName,[string]$LogName,[string[]]$Options) {
    $log = Join-Path $root "Logs\$LogName.log"
    & $Blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P "$PSScriptRoot\$ScriptName.py" -- @Options *> $log
    if ($LASTEXITCODE -ne 0) { throw "Blender exited with $LASTEXITCODE. See $log" }
    Write-Output "Completed $ScriptName. See $log"
}
$settings = @{
    TEMP="$root\Temp"
    TMP="$root\Temp"
    BLENDER_USER_RESOURCES="$root\Temp\BlenderUser"
    BLENDER_USER_EXTENSIONS="$root\Temp\BlenderUser\extensions"
    PYTHONDONTWRITEBYTECODE='1'
}
$original = @{}
Push-Location -LiteralPath $root
try {
    foreach ($key in $settings.Keys) {
        $original[$key]=[Environment]::GetEnvironmentVariable($key,'Process')
        [Environment]::SetEnvironmentVariable($key,$settings[$key],'Process')
    }
    if ($Mode -eq 'Draft') {
        Invoke-TitanBlender 'build' 'draft' @('123','draft')
    } else {
        if ($Mode -eq 'Rebuild') {
            Invoke-TitanBlender 'surfaces' 'bake' @()
            Invoke-TitanBlender 'build' 'final' @('123')
        }
        Invoke-TitanBlender 'verify' 'verify' @()
        Get-Content -LiteralPath "$root\Logs\verify.log" | Select-String -Pattern 'PASS|ROUNDTRIP'
    }
} finally {
    foreach ($key in $original.Keys) {
        [Environment]::SetEnvironmentVariable($key,$original[$key],'Process')
    }
    Pop-Location
}
