$ErrorActionPreference = 'SilentlyContinue'

function Test-Game($p) {
    if (-not $p) { return $false }
    return (Test-Path (Join-Path $p 'Wrath.exe'))
}

function Find-Game {
    $roots = @()
    $a = (Get-ItemProperty 'HKCU:\Software\Valve\Steam').SteamPath
    if ($a) { $roots += $a }
    $a = (Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam').InstallPath
    if ($a) { $roots += $a }
    $a = (Get-ItemProperty 'HKLM:\SOFTWARE\Valve\Steam').InstallPath
    if ($a) { $roots += $a }

    $libs = @()
    foreach ($r in $roots) {
        $libs += $r
        foreach ($vn in @('steamapps\libraryfolders.vdf', 'config\libraryfolders.vdf')) {
            $v = Join-Path $r $vn
            if (Test-Path $v) {
                foreach ($line in (Get-Content $v)) {
                    if ($line -match '"path"\s+"(.+?)"') {
                        $libs += ($matches[1] -replace '\\\\', '\')
                    }
                }
            }
        }
    }
    $libs = @($libs | Select-Object -Unique)
    foreach ($l in $libs) { Write-Host "Steam library: $l" }

    $names = @('Pathfinder Second Adventure', 'Pathfinder Wrath of the Righteous')
    foreach ($l in $libs) {
        $acf = Join-Path $l 'steamapps\appmanifest_1184370.acf'
        if (Test-Path $acf) {
            $raw = Get-Content $acf -Raw
            if ($raw -match '"installdir"\s+"(.+?)"') {
                $names += ($matches[1] -replace '\\\\', '\')
            }
        }
    }

    foreach ($l in $libs) {
        foreach ($n in $names) {
            $p = Join-Path $l "steamapps\common\$n"
            if (Test-Game $p) { return $p }
        }
    }

    $drives = @((Get-PSDrive -PSProvider FileSystem).Root)
    $subs = @('Steam', 'SteamLibrary', 'Games\Steam', 'Games\SteamLibrary', 'Program Files (x86)\Steam', 'Program Files\Steam')
    foreach ($d in $drives) {
        foreach ($s in $subs) {
            foreach ($n in $names) {
                $p = Join-Path $d "$s\steamapps\common\$n"
                if (Test-Game $p) { return $p }
            }
        }
    }

    foreach ($key in (Get-ChildItem 'HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games')) {
        $pp = (Get-ItemProperty $key.PSPath).path
        if (Test-Game $pp) { return $pp }
    }

    Write-Host 'Not found in known locations. Deep search on all drives, please wait...'
    foreach ($d in $drives) {
        foreach ($top in (Get-ChildItem $d -Directory)) {
            if ($top.Name -in @('Windows', 'ProgramData', '$Recycle.Bin', 'System Volume Information')) { continue }
            $hit = Get-ChildItem $top.FullName -Recurse -Depth 5 -Filter 'Wrath.exe' -File | Select-Object -First 1
            if ($hit) { return $hit.DirectoryName }
        }
    }
    return $null
}

Write-Host 'Searching for Pathfinder: Wrath of the Righteous...'
$game = Find-Game

if (-not $game) {
    Write-Host 'Game not found automatically.'
    $game = Read-Host 'Enter full path to the Pathfinder Wrath of the Righteous folder'
    $game = ($game -replace '"', '').Trim()
}

if (-not (Test-Game $game)) {
    Write-Host "ERROR: Wrath.exe not found in: $game"
    exit 1
}

$umm = Join-Path $game 'Wrath_Data\Managed\UnityModManager\UnityModManager.dll'
if (-not (Test-Path $umm)) { $umm = Join-Path $game 'Wrath_Data\Managed\UnityModManager.dll' }
if (-not (Test-Path $umm)) {
    Write-Host 'ERROR: UnityModManager.dll not found. Install Unity Mod Manager into WotR first.'
    exit 1
}

Write-Host "Game: $game"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host 'ERROR: dotnet not found. Install .NET SDK 8 or newer.'
    exit 1
}

$csproj = Join-Path $PSScriptRoot 'PortraitPackLocalizer.csproj'
if (-not (Test-Path $csproj)) {
    Write-Host "ERROR: project file not found: $csproj"
    exit 1
}

Write-Host 'Building... please wait.'
$ErrorActionPreference = 'Continue'
$log = Join-Path $PSScriptRoot 'build_log.txt'
& dotnet build $csproj -c Release "-p:WrathPath=$game" 2>&1 | Tee-Object -FilePath $log
if ($LASTEXITCODE -ne 0) {
    Write-Host ''
    Write-Host 'BUILD FAILED. See build_log.txt'
    exit 1
}
Write-Host ''
Write-Host "DONE. Mod installed to: $game\Mods\PortraitPackLocalizer"