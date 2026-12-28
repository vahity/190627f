# Run from the TITAN project root with Unity closed.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath .).Path
if ($root -cne 'D:\Projet\190627f' -or $PSScriptRoot -cne $root) { throw 'Wrong root' }
foreach ($path in @('D:\','D:\Projet',$root,'Assets','ProjectSettings','Logs','Logs\TITAN-005','Builds')) {
    if ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Redirected $path" }
}
$editor = 'D:\Unity Data\6000.7.1f1\Editor\Unity.exe'
if ((Get-Item $editor).VersionInfo.ProductVersion -notlike '6000.7.1f1*' -or
    (Get-Content ProjectSettings\ProjectVersion.txt -First 1) -ne 'm_EditorVersion: 6000.7.1f1') { throw 'Editor version mismatch' }
$android = 'D:\Unity Data\6000.7.1f1\Editor\Data\PlaybackEngines\AndroidPlayer'
$inventory = foreach ($part in 'UnityEditor.Android.Extensions.dll','SDK\platforms','SDK\build-tools','NDK\source.properties','OpenJDK\bin\java.exe') {
    [PSCustomObject]@{ Component=$part; Installed=(Test-Path -LiteralPath (Join-Path $android $part)) }
}
$inventory | Format-Table | Out-String | Tee-Object Logs\TITAN-005\android-toolchain.txt
if ($inventory.Installed -contains $false) { throw 'Unity Hub 6000.7.1f1 needs Android Build Support, Android SDK & NDK Tools and OpenJDK' }
Get-ChildItem "$android\SDK\platforms","$android\SDK\build-tools" -Name
Get-Content "$android\NDK\source.properties","$android\OpenJDK\release" | Select-String 'Pkg.Revision|^JAVA_VERSION='
if (Test-Path Temp\UnityLockfile) { throw 'Check project lock before building' }
if (Test-Path Builds\TITAN-005) { throw 'Preserve the previous output' }
$job = Start-Process -FilePath $editor -WindowStyle Hidden -PassThru -ArgumentList "-batchmode -quit -projectPath $root -buildTarget Android -executeMethod Titan.Editor.QuestBuild.Build -logFile $root\Logs\TITAN-005\android.log"
$job.WaitForExit()
if ($job.ExitCode -ne 0 -or !(Test-Path Builds\TITAN-005\Quest3\TITAN-005.apk)) { throw 'Quest build failed. Inspect Logs\TITAN-005\android.log' }
Get-FileHash Builds\TITAN-005\Quest3\TITAN-005.apk
