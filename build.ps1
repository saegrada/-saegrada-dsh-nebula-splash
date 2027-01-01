param(
    [string]$Python = 'python',
    [switch]$Test,
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 for Windows x64.' }
    $out = Join-Path $PSScriptRoot 'build'
    New-Item -ItemType Directory -Path $out -Force | Out-Null
    & $Python 'tools\pack_frames.py' 'assets\dsh_boot_1080p.mp4' 'build\frames.dsh'
    if ($LASTEXITCODE -ne 0) { throw 'Frame packing failed.' }

    $common = @('/nologo','/codepage:65001','/optimize+','/target:winexe','/platform:x64',
        '/win32manifest:src\boot.manifest','/r:System.dll','/r:System.Windows.Forms.dll')
    $wpf = @('/resource:build\frames.dsh,Animation','/r:System.Drawing.dll','/r:System.Xaml.dll',
        "/r:$framework\WPF\PresentationCore.dll","/r:$framework\WPF\PresentationFramework.dll",
        "/r:$framework\WPF\WindowsBase.dll")
    $src = @('src\HarnessBoot.cs','src\Artwork.cs','src\ClientArea.cs','src\LayoutTest.cs')

    function Test-SplashCommand([string]$File, [string]$Option) {
        $p = Start-Process -FilePath (Join-Path $out $File) -ArgumentList $Option -WindowStyle Hidden -PassThru -Wait
        if ($p.ExitCode -ne 0) { throw "$File $Option failed with exit code $($p.ExitCode)." }
        Write-Output "$File $Option OK"
    }

    & $compiler @common @wpf '/out:build\HarnessBoot.exe' @src
    if ($LASTEXITCODE -ne 0) { throw 'Launcher compilation failed.' }
    & $compiler @common '/out:build\BootOptions.exe' 'src\BootOptions.cs'
    if ($LASTEXITCODE -ne 0) { throw 'Shortcut manager compilation failed.' }
    Copy-Item -LiteralPath 'tools\Preview.cmd','QUICKSTART.txt' -Destination $out -Force
    Test-SplashCommand 'HarnessBoot.exe' '--verify'

    if ($Test) {
        & $compiler @common @wpf '/define:METRICS' '/out:build\HarnessBootTest.exe' @src
        if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
        Test-SplashCommand 'HarnessBootTest.exe' '--samples'
        Test-SplashCommand 'HarnessBootTest.exe' '--follow-test'
    }

    if ($Package) {
        New-Item -ItemType Directory -Path 'downloads' -Force | Out-Null
        $zipPath = 'downloads\DSH-Nebula-Splash-3.0.0-win-x64.zip'
        # Always package an explicit allowlist. Never include personal shortcut backups.
        Compress-Archive -LiteralPath 'build\HarnessBoot.exe','build\BootOptions.exe',
            'build\Preview.cmd','build\QUICKSTART.txt' -DestinationPath $zipPath -Force
        Get-FileHash -LiteralPath $zipPath -Algorithm SHA256
    }
} finally {
    Pop-Location
}
