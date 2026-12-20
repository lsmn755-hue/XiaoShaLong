$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot\..")
$root=(Get-Location).Path
$fontPath='https://raw.githubusercontent.com/notofonts/noto-cjk/f8d157532fbfaeda587e826d4cd5b21a49186f7c/Sans/OTF/SimplifiedChinese/NotoSansCJKsc-'
# The runner may have no CJK language pack. Use private fonts for this job.
foreach($weight in 'Regular','Bold'){
    & curl.exe -fsSL --retry 3 ($fontPath+$weight+'.otf') -o "$weight.otf"
    if ($LASTEXITCODE) { throw 'Font download failed' }
}
. "$root\Project\Build.ps1"
Push-Location -LiteralPath "$root\Project"
try {
    $copies=New-Item -ItemType Directory -Path 'build\recording' -Force
    $files=foreach($src in $runtime){
        $body=[IO.File]::ReadAllText((Join-Path $pwd.Path $src))
        # Keep animation time and profile isolated from the machine running the capture.
        if($src -eq 'source\Companion.cs'){
            $body=$body.Replace('double Now { get {return clock.Elapsed.TotalSeconds;} }','double captureTime; double Now { get {return captureTime;} }')
        }
        if($src -eq 'source\ChatLink.cs'){
            $body=$body.Replace('ReadCareSettings(DesktopApp.PerUser);','ReadCareSettings(Path.GetDirectoryName(file));')
        }
        if($src -eq 'source\Stage.cs' -or $src -eq 'source\Closet.cs'){
            $face='new FontFamily(new Uri(AppDomain.CurrentDomain.BaseDirectory), "./#Noto Sans CJK SC")'
            $body=$body.Replace('new FontFamily("Microsoft YaHei UI")',$face).Replace('new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI")',$face)
        }
        $dest=Join-Path $copies.FullName (Split-Path -Leaf $src)
        [IO.File]::WriteAllText($dest,$body)
        $dest
    }
    & $csc @lib /target:exe "/out:$root\WindowRecorder.exe" @resources @files "$root\demo-tools\WindowRecorder.cs"
    if ($LASTEXITCODE) { throw 'Window recorder compilation failed' }
} finally {Pop-Location}
& "$root\WindowRecorder.exe"
if ($LASTEXITCODE) { throw 'Window recording failed' }
python demo-tools/music.py
if ($LASTEXITCODE) { throw 'Audio generation failed' }
Copy-Item -LiteralPath 'demo-tools\finish.py' -Destination 'capture\finish.py'
