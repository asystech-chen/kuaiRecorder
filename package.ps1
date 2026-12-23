param(
    [ValidateSet("none","bundled","both")][string]$Ffmpeg = "both",
    [switch]$SkipBuild
)
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    & (Join-Path $PSScriptRoot "third_party\asys-common\scripts\package-winforms.ps1") -AppKey asysmic -Project AsysMic.csproj -Nsi installer.nsi -Ffmpeg $Ffmpeg -SkipBuild:$SkipBuild
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally { Pop-Location }
