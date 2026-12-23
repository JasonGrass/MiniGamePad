[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PublishDir,
    [string]$IsccPath = "$env:ProgramFiles\Inno Setup 7\ISCC.exe"
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publish = (Resolve-Path -LiteralPath $PublishDir).Path
$work = (New-Item -ItemType Directory -Path "$root\artifacts\upgrade-$([guid]::NewGuid().ToString('N'))").FullName
# Use the production cleanup code and files, with no uninstall registration, shortcuts or application launch.
$script = Get-Content "$root\build\GamePad.iss" -Encoding UTF8 -Raw
$script = $script -replace '(?s)\[Icons\].*?\[Code\]', '[Code]'
$script = $script -replace '(?m)^AppId=.*$', 'AppId=GamePadUpgradeTest'
$script = $script -replace '(?m)^SetupIconFile=.*$', ''
$script = $script -replace '(?m)^OutputBaseFilename=.*$', 'OutputBaseFilename=UpgradeTest'
$script = $script -replace '(?m)^OutputDir=.*$', "OutputDir=.`nUninstallable=no`nCreateUninstallRegKey=no`nUsePreviousAppDir=no`nCloseApplications=no"
$script | Set-Content "$work\Test.iss" -Encoding utf8
& $IsccPath /Qp "/DPublishDir=$publish" "$work\Test.iss"
if ($LASTEXITCODE) { throw "Test packaging failed ($LASTEXITCODE)" }

function Invoke-UpgradeTest([string]$Name, [string]$Dir, [switch]$ExpectFailure) {
    $log = "$work\$Name.log"
    $argsList = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /NOICONS /DIR=`"$Dir`" /LOG=`"$log`""
    $proc = Start-Process -FilePath "$work\UpgradeTest.exe" -ArgumentList $argsList -WindowStyle Hidden -Wait -PassThru
    if (($proc.ExitCode -ne 0) -ne [bool]$ExpectFailure) { throw "Unexpected exit $($proc.ExitCode). See $log" }
}

$dir = (New-Item -ItemType Directory "$work\GamePad").FullName
Set-Content "$dir\unrelated.exe" 'other'
Invoke-UpgradeTest Fresh $dir
if (!(Test-Path "$dir\unrelated.exe") -or !(Test-Path "$dir\GamePad.App.dll")) { throw 'Fresh install failed' }
# Model the previous self-contained layout, including satellite assemblies and a separate emulator.
$keep = 'unins000.exe','unins000.dat','games\sample.nes','Mesen\Mesen.exe','gamepad.toml'
$old = @('unrelated.exe','coreclr.dll','hostfxr.DLL','hostpolicy.dll','createdump.exe','zh-Hans\WindowsBase.resources.dll')
$old += 1..250 | ForEach-Object { "System.Test$_.dll" }
foreach ($file in ($keep + $old)) {
    [IO.Directory]::CreateDirectory((Split-Path -Parent "$dir\$file")) | Out-Null
    [IO.File]::WriteAllText("$dir\$file", 'fixture')
}
$lock = [IO.File]::Open("$dir\zh-Hans\WindowsBase.resources.dll", 'Open', 'Read', 'None')
try { Invoke-UpgradeTest Locked $dir -ExpectFailure } finally { $lock.Dispose() }
foreach ($file in $old) {
    if ([IO.File]::ReadAllText("$dir\$file") -ne 'fixture') { throw "Rollback lost $file" }
}
if (!(Test-Path "$dir\GamePad.App.exe")) { throw 'Rollback lost GamePad' }
Invoke-UpgradeTest Upgrade $dir
foreach ($file in $old) {
    if (Test-Path -LiteralPath "$dir\$file") { throw "Old binary left behind: $file" }
}
foreach ($file in $keep) {
    if ([IO.File]::ReadAllText("$dir\$file") -ne 'fixture') { throw "Changed $file" }
}
foreach ($file in Get-ChildItem -LiteralPath $publish -File -Recurse) {
    $installed = Join-Path $dir $file.FullName.Substring($publish.Length+1)
    if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $installed).Hash) {
        throw "Published file mismatch: $installed"
    }
}
if (Get-ChildItem $dir -Filter '*.gamepad-previous' -Recurse) { throw 'Unexpected backup files' }
Write-Output "PASS fresh install, locked file rollback, upgrade ($($old.Count) old binaries), preserved data. Logs: $work"
