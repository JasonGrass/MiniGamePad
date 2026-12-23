[CmdletBinding()]
param(
    [ValidateSet('Debug','Release')][string]$Configuration = 'Debug',
    [switch]$Offline,
    [switch]$Package,
    [string]$IsccPath
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$restore = @()
if ($Offline) { $restore = @('--ignore-failed-sources','-p:NuGetAudit=false') }

if (!$Package) {
    dotnet build "$root/GamePad.App.slnx" -c $Configuration @restore
    if ($LASTEXITCODE) { throw "Build failed ($LASTEXITCODE)" }
    return
}

if (!$IsccPath) {
    $IsccPath = @(
        (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
        "$env:ProgramFiles\Inno Setup 7\ISCC.exe"
        "${env:ProgramFiles(x86)}\Inno Setup 7\ISCC.exe"
        "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe"
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
}
if (!$IsccPath) { throw "Install Inno Setup 7 or specify -IsccPath." }

# Publish into a fresh directory so older builds and user files can never be bundled.
$publish = Join-Path $root ("artifacts/publish/win-x64-" + [Guid]::NewGuid().ToString("N"))
dotnet publish "$root/src/GamePad.App/GamePad.App.csproj" -c Release -r win-x64 --self-contained false `
    -p:DebugType=None -p:DebugSymbols=false -o $publish @restore
if ($LASTEXITCODE) { throw "Publish failed ($LASTEXITCODE)" }
$runtime = (Get-Content -LiteralPath "$publish/GamePad.App.runtimeconfig.json" -Raw | ConvertFrom-Json).runtimeOptions
if ($runtime.includedFrameworks -or $runtime.frameworks.name -notcontains 'Microsoft.WindowsDesktop.App') {
    throw "Expected a framework-dependent WPF publish."
}
& $IsccPath /Qp "/DPublishDir=$publish" "$PSScriptRoot/GamePad.iss"
if ($LASTEXITCODE) { throw "Inno Setup failed ($LASTEXITCODE)" }
Write-Output "Desktop: $publish"
Write-Output "Installer: $root\artifacts\installer"
