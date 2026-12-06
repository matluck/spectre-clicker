# Builds the program (publish\SpectreClicker.exe) and, if Inno Setup 6 is installed, the installer (dist\).
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

dotnet publish src\MouseRecorder.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish --nologo
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $iscc) {
    Write-Warning 'Inno Setup 6 nicht gefunden - Installer wurde nicht gebaut. Installation: winget install --id JRSoftware.InnoSetup -e'
    return
}

& $iscc installer\MouseRecorder.iss
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed' }
Write-Host "Installer: $(Resolve-Path dist)"
