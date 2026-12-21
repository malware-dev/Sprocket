<#
    Runs the test of Sprocket's clock across an update (#128) on a local dedicated server: a world the published build saved, with a
    delay part way through, loaded by the mod as built from this repository.
    1. Refuses to run outside the test lease, and unless the dedicated server is on the Steam branch the game is tested on.
    2. Builds the test plugin and packs the mod from this repository. The published build is -Published, the stable Workshop
       item as Steam downloaded it, copied into the run's folder.
    3. Twice, once on the published build's own clock and once with that clock made to wrap past its 32 bits first: puts back
       the clean test world, puts the published build over the server's copy of the mod and starts the server, whose plugin
       starts Sprocket Long Delay's delay and saves the world part way through it; then puts this build over the copy and starts
       the server again on that save, whose plugin checks when the delay ends.
    4. Prints the reports. The exit code is 0 when every check passed.
    The published build must be one whose clock is 32 bits, as 1.2.4's is: once a build with the 64-bit clock is published,
    -Published names a copy of 1.2.4 instead.
    The run is started through the machine's test lease, which refuses while another run holds it, and beside any game or
    server it did not start; every process the run started ends with it:
        Mal.SeWorkbench.exe lease --project Sprocket --mode server --session <session> [--wait <minutes>] -- powershell -NoProfile -File Run-ConversionTests.ps1 <arguments>
#>
param(
    [string]$Instance = 'E:\Data\sprocket-ds-test',
    [string]$Server = 'E:\Steam\steamapps\common\SpaceEngineersDedicatedServer',
    [string]$Branch = 'steamctg',
    # The published build: the stable Workshop item, Sprocket Automation, as Steam downloaded it.
    [string]$Published = 'E:\Steam\steamapps\workshop\content\244850\3841033860',
    [int]$TimeoutSeconds = 300,
    [string]$Workbench = 'D:\Space Engineers\Tools\Mal.SeWorkbench\Binaries\Mal.SeWorkbench.exe'
)
$ErrorActionPreference = 'Stop'
$repo = Resolve-Path "$PSScriptRoot\..\.."
$work = Join-Path $Instance 'run'
New-Item -ItemType Directory -Force $work | Out-Null

# 1. Inside the lease.
if (-not $env:SE_TEST_LEASE) {
    throw "Run it through the lease: & '$Workbench' lease --project Sprocket --mode server --session NAME -- powershell -NoProfile -File $($MyInvocation.MyCommand.Path)"
}

$manifest = Join-Path (Split-Path (Split-Path $Server)) 'appmanifest_298740.acf'
$installed = (Select-String $manifest -Pattern '"BetaKey"\s+"([^"]*)"' | Select-Object -First 1).Matches.Groups[1].Value
if ($installed -ne $Branch) { throw "The dedicated server is on branch '$installed', not '$Branch'." }

# 2. The plugin, this build and the published one, each packed as the game would load it.
dotnet build "$repo\tests\Sprocket.GameTests" -v q -p:MdkBuildConfiguration=none | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'The test plugin did not build.' }
$packer = "$env:USERPROFILE\.nuget\packages\mal.mdk2.modpackager\2.3.0\tools\win-x64\mdk.exe"

function Pack([string]$source, [string]$to) {
    if (Test-Path $to) { Remove-Item $to -Recurse -Force }
    & $packer pack "$source\src\Sprocket.Host.SpaceEngineers\Sprocket.Host.SpaceEngineers.csproj" -output $to -configuration Debug -interactive DoNothing | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "The mod in $source did not pack." }
    $packed = Get-ChildItem $to -Directory | Select-Object -First 1
    if ($null -eq $packed) { throw "The pack of $source wrote no mod folder." }
    Named $packed.FullName
    return $packed.FullName
}

# The world's storage for the mod is kept under its script folder's name, which differs by item and by branch, so both builds
# are given the one name.
function Named([string]$mod) {
    $scripts = Get-ChildItem (Join-Path $mod 'Data/Scripts') -Directory | Select-Object -First 1
    if ($null -ne $scripts -and $scripts.Name -ne 'Sprocket Automation (Bleeding Edge)') { Rename-Item $scripts.FullName 'Sprocket Automation (Bleeding Edge)' }
}

$publishedPack = Join-Path $work 'published'
if (Test-Path $publishedPack) { Remove-Item $publishedPack -Recurse -Force }
if (-not (Test-Path (Join-Path $Published 'Data/Scripts'))) { throw "$Published holds no mod." }
Copy-Item $Published $publishedPack -Recurse
Named $publishedPack
$thisPack = Pack $repo (Join-Path $work 'pack')

$blueprints = Join-Path $work 'blueprints'
dotnet run --project "$repo\src\Sprocket.Host.SpaceEngineers.Sim" -p:MdkBuildConfiguration=none -- --blueprint 'Sprocket Long Delay' $blueprints | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'The blueprint for Sprocket Long Delay was not written.' }

$plugin = "$repo\tests\Sprocket.GameTests\bin\Debug\net48\Sprocket.GameTests.dll"
$exe = Join-Path $Server 'DedicatedServer64\SpaceEngineersDedicated.exe'
$world = Join-Path $Instance 'Saves\Sprocket Test'
$env:SPROCKET_GAMETEST_BLUEPRINTS = $blueprints

function Serve([string]$mod, [string]$phase, [string]$report) {
    & $Workbench server-mod --instance $Instance --item 3807234771 --from $mod | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Putting $mod over the server's copy failed (server-mod $LASTEXITCODE)." }
    Remove-Item $report -ErrorAction SilentlyContinue
    $env:SPROCKET_GAMETEST_REPORT = $report
    $env:SPROCKET_GAMETEST_PHASE = $phase
    $process = Start-Process $exe -ArgumentList '-console', '-path', "`"$Instance`"", '-plugin', "`"$plugin`"" -WorkingDirectory (Split-Path $exe) -WindowStyle Minimized -PassThru
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        Stop-Process -Id $process.Id -Force
        "The server ($phase) did not finish within $TimeoutSeconds s."
    }
    & $Workbench server-mod --check --instance $Instance --item 3807234771 --from $mod | Out-Null
    if ($LASTEXITCODE -ne 0) {
        "The server's copy of Sprocket was not $mod (server-mod --check $LASTEXITCODE), so the $phase run ran the wrong mod."
        $script:clean = $false
    }
}

# 3. Each clock, the published build saving and this build loading.
$began = Get-Date
$clean = $true
$reports = @()
foreach ($wrap in @('0', '1')) {
    Get-ChildItem $world | Remove-Item -Recurse -Force
    Copy-Item (Join-Path $Instance 'WorldTemplate\*') $world -Recurse
    $env:SPROCKET_GAMETEST_WRAP = $wrap
    $before = Join-Path $work "report-before-$wrap.txt"
    $after = Join-Path $work "report-after-$wrap.txt"
    Serve $publishedPack 'before' $before
    Serve $thisPack 'after' $after
    $reports += $before, $after
}
Remove-Item Env:SPROCKET_GAMETEST_PHASE, Env:SPROCKET_GAMETEST_WRAP

# 4. The reports.
'{0:n0} s, published build of {1:u}, branch {2}' -f ((Get-Date) - $began).TotalSeconds, (Get-Item (Join-Path $Published 'metadata.mod')).LastWriteTime, $installed
foreach ($one in $reports) {
    "== $(Split-Path $one -Leaf)"
    if (Test-Path $one) { Get-Content $one } else { "No report was written to $one." }
    if (-not ((Test-Path $one) -and (Select-String $one -Pattern '^finished .*, 0 failed$' -Quiet))) { $clean = $false }
}
if ($clean) { exit 0 }
exit 1
