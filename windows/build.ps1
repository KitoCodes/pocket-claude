# Builds Pocket-Claude.exe. Needs the .NET SDK.
#   ./windows/build.ps1        the app, in build\windows\Pocket-Claude.exe
#   ./windows/build.ps1 test   the rules, without touching your PC
param([string]$What = 'app')
$ErrorActionPreference = 'Stop'
$out = Join-Path $PSScriptRoot '..\build\windows'
function Build($project, $to) {
    dotnet build "$PSScriptRoot\$project" -c Release -o "$out\$to" --nologo -v minimal
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
Build 'App\PocketClaude.csproj' 'app'
Copy-Item "$out\app\Pocket-Claude.exe" "$out\Pocket-Claude.exe" -Force
if ($What -eq 'test') {
    Build 'Tests\Tests.csproj' 'tests'
    Build 'FakeClaude\FakeClaude.csproj' 'fake'
    & "$out\tests\Tests.exe"
    exit $LASTEXITCODE
}
