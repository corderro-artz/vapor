# Installs vapor, or brings it up to date. It downloads one file from vapor's release, checks it
# against the SHA-256 below, and runs `vapor setup`. The README says how to start it.
& {
    $ErrorActionPreference = 'Stop'
    # The progress bar makes downloads in Windows PowerShell many times slower.
    $ProgressPreference = 'SilentlyContinue'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    $version = '@VERSION@'
    # The registry says what Windows runs on, also when this PowerShell was built for something else.
    $processor = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment').PROCESSOR_ARCHITECTURE
    switch ($processor) {
        'AMD64' { $platform = 'win-x64'; $sha256 = '@SHA256_WIN_X64@' }
        'ARM64' { $platform = 'win-arm64'; $sha256 = '@SHA256_WIN_ARM64@' }
        default { throw "vapor was not installed: there is no build for Windows on $processor." }
    }
    $name = "vapor-$version-$platform"
    $from = if ($env:VAPOR_DOWNLOADS) { $env:VAPOR_DOWNLOADS } else { "https://github.com/vaporsoft-dev/vapor/releases/download/v$version" }
    $temp = Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName())
    New-Item -ItemType Directory $temp | Out-Null
    try {
        Invoke-WebRequest "$from/$name.zip" -OutFile "$temp\$name.zip" -UseBasicParsing
        if ((Get-FileHash "$temp\$name.zip" -Algorithm SHA256).Hash -ne $sha256) {
            throw 'vapor was not installed: the download is not the file of this release.'
        }
        Expand-Archive "$temp\$name.zip" $temp
        & "$temp\$name\vapor.exe" setup --sha256 $sha256
        if ($LASTEXITCODE) { throw "vapor setup ended with $LASTEXITCODE." }
    }
    finally {
        Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue
    }
}
