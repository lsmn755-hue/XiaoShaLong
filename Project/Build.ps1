param([string]$FFmpeg = "", [switch]$Verify, [switch]$Installer)
$ErrorActionPreference = "Stop"
$fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath "$fx\csc.exe")) {
    $fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework\v4.0.30319'
}
$csc = Join-Path $fx 'csc.exe'
$lib = @(
    '/nologo', '/optimize+', '/codepage:65001', '/utf8output',
    "/r:$fx\WPF\PresentationCore.dll", "/r:$fx\WPF\PresentationFramework.dll",
    "/r:$fx\WPF\WindowsBase.dll", '/r:System.Xaml.dll', '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll', '/r:System.Security.dll'
)
Push-Location -LiteralPath $PSScriptRoot
try {
    [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'build'))
    [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'out'))
    # The runtime renders each outfit directly from these atlases. All three
    # targets need the same resources and pet logic, but separate entry points.
    $atlases = 'IdleQ', 'IdleN', 'WalkQ', 'WalkN', 'SleepQ', 'SleepN', 'Typing', 'Dresses'
    $resources = foreach ($atlas in $atlases) {
        "/resource:assets\$atlas.png,$atlas.png"
    }
    $resources += '/resource:Guide.txt,Guide.txt'
    $entryPoints = 'Start', 'Film', 'Export', 'Baker'
    $toolPattern = '^(QA|Check|Test|Probe|Demo|Preview)|(QA|Checks?|Tests?|Probe|Harness|Demo|Preview|Film)$'
    $runtime = @(Get-ChildItem -LiteralPath 'source' -Filter '*.cs' -File |
        Where-Object { $_.BaseName -notin $entryPoints -and $_.BaseName -notmatch $toolPattern } |
        Sort-Object -Property Name |
        ForEach-Object { 'source\' + $_.Name })
    $name = ([string][char]0x5c0f)+[char]0x50bb+[char]0x9f99+'.exe'
    & $csc @lib /target:winexe "/out:out\$name" /win32icon:source\Duo.ico @resources @runtime source\Start.cs
    if ($LASTEXITCODE) {throw 'Desktop app compilation failed'}
    $doc=([string][char]0x4f7f)+[char]0x7528+[char]0x8bf4+[char]0x660e+'.txt'
    Copy-Item -LiteralPath 'Guide.txt' -Destination "out\$doc" -Force
    if ($Verify) {
        $checks = @('source\Checks.cs', 'source\DayChecks.cs', 'source\ApiChecks.cs', 'source\ChatApiChecks.cs', 'source\DesktopChecks.cs')
        if (Test-Path -LiteralPath 'source\WardrobeChecks.cs' -PathType Leaf) {
            $checks += 'source\WardrobeChecks.cs'
        }
        & $csc @lib /target:exe /out:build\Checks.exe @resources @runtime @checks
        if ($LASTEXITCODE) {throw 'Test compilation failed'}
        & .\build\Checks.exe
        if ($LASTEXITCODE) {throw 'Validation failed'}
    }
    if ($Installer) {
        $target=Join-Path $PSScriptRoot 'out\XiaoShaLong-4.0.0.msi'
        $files=@{ AppPath=(Join-Path $PSScriptRoot "out\$name"); GuidePath=(Join-Path $PSScriptRoot "out\$doc"); IconPath=(Join-Path $PSScriptRoot 'source\Duo.ico'); OutputPath=$target }
        & (Join-Path $PSScriptRoot 'installer\Build-Msi.ps1') @files
        if ($Verify) { & (Join-Path $PSScriptRoot 'installer\Test-Msi.ps1') @files }
    }
    if ($FFmpeg) {
        if (-not (Test-Path -LiteralPath $FFmpeg -PathType Leaf)) {throw 'Provide an absolute path to ffmpeg.exe'}
        & $csc @lib /target:exe /out:build\Export.exe @resources @runtime source\Film.cs source\Export.cs
        if ($LASTEXITCODE) {throw 'Exporter compilation failed'}
        & .\build\Export.exe $FFmpeg 'out\Preview.mp4'
        if ($LASTEXITCODE) {throw 'Preview export failed'}
    }
    Write-Output (Join-Path $PSScriptRoot "out\$name")
} finally {
    Pop-Location
}
