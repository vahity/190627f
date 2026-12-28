param([ValidateSet("maps","build","verify","draft","render","all")][string]$Mode="verify",[string]$Views="123456789")
$ErrorActionPreference="Stop"
$root=(Resolve-Path "$PSScriptRoot\..\..").Path
if ($root -ne 'D:\Projet\190627f\ArtSource') {throw 'Art root mismatch'}
for ($p=Get-Item $root; $null -ne $p; $p=$p.Parent) {
    if ($p.Attributes -band [IO.FileAttributes]::ReparsePoint) {throw $p.FullName}
}
if (Get-ChildItem $root -Force -Recurse -Attributes ReparsePoint) { throw 'Unexpected link' }
$vars=@{TEMP="$root\Temp"; TMP="$root\Temp"; BLENDER_USER_RESOURCES="$root\Temp\ENV01"; BLENDER_USER_EXTENSIONS="$root\Temp\ENV01\extensions"}
$old=@{}
try {
    foreach ($k in $vars.Keys) {
        $old[$k]=[Environment]::GetEnvironmentVariable($k,'Process')
        [Environment]::SetEnvironmentVariable($k,$vars[$k],'Process')
    }
    $jobs=if ($Mode -eq "all") { @("maps","build","verify","render") } else { @($Mode) }
    foreach ($job in $jobs) {
        $log="$root\Logs\ENV01-$job.log"
        $script=if ($job -eq "draft") {"render"} else {$job}
        & 'D:\app\Blender\blender.exe' -b --factory-startup --disable-autoexec --python-exit-code 1 -P "$PSScriptRoot\$script.py" -- $job $Views *> $log
        $code=$LASTEXITCODE
        Get-Content $log -Tail 15
        if ($code -ne 0) {throw "See $log"}
    }
} finally {
    foreach ($k in $old.Keys) {[Environment]::SetEnvironmentVariable($k,$old[$k],'Process')}
}
