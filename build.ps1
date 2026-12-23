param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "src\Aerocode\Aerocode.csproj"
$dist = Join-Path $root "dist"

function Test-DotnetSdk([string]$path) {
    if (-not $path -or -not (Test-Path $path)) { return $false }
    try {
        $sdks = & $path --list-sdks 2>$null
        return ($LASTEXITCODE -eq 0) -and ($sdks -and ($sdks | Where-Object { $_ -match '^\d+\.\d+' }))
    } catch {
        return $false
    }
}

$dotnet = $null
$candidates = @()
$cmd = Get-Command dotnet -ErrorAction SilentlyContinue
if ($cmd) { $candidates += $cmd.Source }
$candidates += @(
    (Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"),
    (Join-Path $env:LOCALAPPDATA "Microsoft\dotnet\dotnet.exe"),
    "D:\dotnet8\dotnet.exe"
)
foreach ($candidate in $candidates) {
    if (Test-DotnetSdk $candidate) { $dotnet = $candidate; break }
}

if (-not $dotnet) {
    throw ".NET SDK 8.0+ was not found. Install it from https://dotnet.microsoft.com/download"
}

& $dotnet build $project -c $Configuration -v minimal
if ($LASTEXITCODE -ne 0) {
    throw "Build failed."
}

$outDir = Join-Path $root "src\Aerocode\bin\$Configuration\net48"
if (Test-Path $dist) {
    Get-ChildItem -LiteralPath $dist -Force -ErrorAction SilentlyContinue | ForEach-Object {
        try { Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction Stop } catch { }
    }
}
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$releaseName = "aerocode-lite-win7-11.exe"
Copy-Item (Join-Path $outDir "Aerocode.exe") (Join-Path $dist $releaseName)
Copy-Item (Join-Path $outDir "Newtonsoft.Json.dll") $dist
$config = Join-Path $outDir "Aerocode.exe.config"
if (Test-Path $config) { Copy-Item $config (Join-Path $dist ($releaseName + ".config")) }

Write-Host ""
Write-Host "Done: $(Join-Path $dist $releaseName)"
Get-ChildItem $dist | ForEach-Object { Write-Host ("  {0}  ({1:N0} bytes)" -f $_.Name, $_.Length) }
