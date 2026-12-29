# The one-line install as people run it, with the downloads served by this machine. Only for GitHub's
# machines, which are thrown away afterwards: it installs vapor and changes the PATH.
param([Parameter(Mandatory)][string]$Downloads)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw "This only runs on GitHub's machines." }

function Assert-Done([string]$What) { if ($LASTEXITCODE) { throw "$What ended with $LASTEXITCODE." } }
function Get-UserPath { [Environment]::GetEnvironmentVariable('Path', 'User') -split ';' }

$server = Start-Process python -ArgumentList '-m', 'http.server', '8123', '--bind', '127.0.0.1', '--directory', "`"$Downloads`"" -PassThru -WindowStyle Hidden
try {
    $env:VAPOR_DOWNLOADS = 'http://127.0.0.1:8123'
    for ($attempt = 0; ; $attempt++) {
        try { $script = Invoke-RestMethod "$env:VAPOR_DOWNLOADS/install.ps1"; break }
        catch { if ($attempt -ge 20) { throw }; Start-Sleep -Milliseconds 250 }
    }
    # What the one line does with the script it downloads.
    Invoke-Expression $script

    $bin = "$env:LOCALAPPDATA\vapor\bin"
    if ((Get-UserPath) -notcontains $bin) { throw 'The command folder is not on the PATH.' }
    # What a new terminal would have.
    $env:Path = "$env:Path;$bin"
    vaporsoft --version
    Assert-Done 'vaporsoft --version'
    vaporsoft setup --check
    Assert-Done 'vaporsoft setup --check'

    vaporsoft remove vapor --offline
    Assert-Done 'vaporsoft remove vapor'
    if ((Get-UserPath) -contains $bin) { throw 'The command folder is still on the PATH.' }
    if ((Test-Path "$bin\vapor.exe") -or (Test-Path "$bin\vaporsoft.exe")) { throw 'A command is still there.' }
}
finally {
    Stop-Process -Id $server.Id
}
