# Windows PowerShell 5.1 or PowerShell 7 on Windows. No SDK or network required.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$AppPath,
    [Parameter(Mandatory=$true)][string]$GuidePath,
    [Parameter(Mandatory=$true)][string]$IconPath,
    [Parameter(Mandatory=$true)][string]$OutputPath,
    [ValidatePattern('^[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,5}$')][string]$Version='4.0.0'
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$AppPath=(Get-Item -LiteralPath $AppPath -ErrorAction Stop).FullName
$GuidePath=(Get-Item -LiteralPath $GuidePath -ErrorAction Stop).FullName
$IconPath=(Get-Item -LiteralPath $IconPath -ErrorAction Stop).FullName
$OutputPath=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
if([IO.Path]::GetExtension($OutputPath) -ne '.msi'){throw 'Expected an .msi output path'}
$ver=[version]$Version
if($ver.Major -gt 255 -or $ver.Minor -gt 255 -or $ver.Build -gt 65535){throw 'Invalid Windows Installer version'}
$Version=$ver.ToString(3)
$folder=[IO.Path]::GetDirectoryName($OutputPath)
[void][IO.Directory]::CreateDirectory($folder)
$tempDir=Join-Path $folder ('package-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($tempDir)
$target=Join-Path $tempDir 'XiaoShaLong.msi'
$upgrade='{A8055F86-0F37-4D53-A27E-D7C4ABFB5B03}'
# Stable for the release, different from every earlier and later major-upgrade package.
$product='{C4287A39-9BA2-4D55-9D70-58B9'+$ver.Major.ToString('X2')+$ver.Minor.ToString('X2')+$ver.Build.ToString('X4')+'}'
$package=[Guid]::NewGuid().ToString('B').ToUpperInvariant()
$encoding=[Text.Encoding]::GetEncoding(936,[Text.EncoderFallback]::ExceptionFallback,[Text.DecoderFallback]::ExceptionFallback)
function Invoke-Msi([object]$instance,[string]$name,[object[]]$values=@(),[string]$mode='InvokeMethod') {
    $instance.GetType().InvokeMember($name,$mode,$null,$instance,$values)
}
function Close-Msi([object]$instance){
    if($null -ne $instance -and [Runtime.InteropServices.Marshal]::IsComObject($instance)){
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($instance)
    }
}
# Import schema with explicit types. ^ separates columns here, tab in the IDT.
function Add-MsiTable([string]$table,[string]$columns,[string]$types,[string]$keys,[string[]]$rows=@()){
    $names=$columns.Split(' ')
    if($names.Count -ne $types.Split(' ').Count){throw "Invalid schema for $table"}
    $lines=[Collections.Generic.List[string]]::new()
    $lines.Add($columns.Replace(' ',[char]9))
    $lines.Add($types.Replace(' ',[char]9))
    $lines.Add(($table+' '+$keys).Replace(' ',[char]9))
    foreach($entry in $rows){
        if($entry.Split('^').Count -ne $names.Count){throw "Invalid $table row: $entry"}
        $lines.Add($entry.Replace('^',[char]9))
    }
    $name=$table+'.idt'
    $file=Join-Path $tempDir $name
    [IO.File]::WriteAllText($file,($lines -join [Environment]::NewLine)+[Environment]::NewLine,$encoding)
    try{Invoke-Msi $db 'Import' @([string]$tempDir,[string]$name)}
    catch{throw "Cannot import $table. $($_.Exception.Message)"}
}
function Add-MsiStream([string]$table,[string]$name,[string]$path){
    $sql='INSERT INTO '+[char]96+$table+[char]96+' ('+[char]96+'Name'+[char]96+', '+[char]96+'Data'+[char]96+') VALUES (?, ?)'
    $view=Invoke-Msi $db OpenView @([string]$sql)
    $record=Invoke-Msi $installer CreateRecord @(2)
    try{
        Invoke-Msi $record StringData @(1,[string]$name) SetProperty
        Invoke-Msi $record SetStream @(2,[string]$path)
        Invoke-Msi $view Execute @($record)
        Invoke-Msi $view Close
    }finally{Close-Msi $record;Close-Msi $view}
}
function New-PackageBanner([string]$path) {
    # Rasterize the setup header, including the same icon as the application.
    Add-Type -AssemblyName System.Drawing
    $image=New-Object Drawing.Bitmap 1140,204,([Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $canvas=[Drawing.Graphics]::FromImage($image)
    $resources=[Collections.Generic.List[IDisposable]]::new()
    try {
        $bounds=New-Object Drawing.Rectangle 0,0,1140,204
        $fill=New-Object Drawing.Drawing2D.LinearGradientBrush $bounds,([Drawing.Color]::FromArgb(68,46,129)),([Drawing.Color]::FromArgb(144,112,214)),20.0
        $resources.Add($fill)
        $canvas.FillRectangle($fill,$bounds)
        $canvas.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $canvas.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $canvas.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
        $light=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(241,232,255))
        $resources.Add($light)
        $orb=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(31,255,255,255))
        $resources.Add($orb)
        $ring=New-Object Drawing.Pen ([Drawing.Color]::FromArgb(90,255,255,255)),1.8
        $resources.Add($ring)
        foreach($r in 106,147,202,269){$canvas.DrawEllipse($ring,(962-$r),(102-$r),($r*2),($r*2))}
        $canvas.FillEllipse($orb,855,-5,214,214)
        $rng=[Random]::new(140)
        for($i=0;$i -lt 39;$i++){
            $x=$rng.Next(421,1140);$y=$rng.Next(4,201);$r=$rng.Next(2,6)
            $canvas.FillEllipse($light,$x,$y,$r,$r)
        }
        $title=[Drawing.Font]::new('Microsoft YaHei UI',64,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
        $detail=[Drawing.Font]::new('Microsoft YaHei UI',29,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
        $resources.Add($title);$resources.Add($detail)
        $canvas.DrawString('小傻龙',$title,[Drawing.Brushes]::White,48.0,27.0)
        $canvas.DrawString("桌面伙伴    /    $Version",$detail,$light,56.0,121.0)
        $raw=[IO.File]::ReadAllBytes($IconPath)
        $entry=6
        for($i=0;$i -lt [BitConverter]::ToUInt16($raw,4);$i++){
            if($raw[6+16*$i] -eq 0){$entry=6+16*$i;break}
        }
        $offset=[BitConverter]::ToInt32($raw,$entry+12)
        if($raw[$offset] -eq 137){
            $avatar=[IO.MemoryStream]::new($raw,$offset,[BitConverter]::ToInt32($raw,$entry+8),$false)
            $resources.Add($avatar)
            $logo=[Drawing.Image]::FromStream($avatar);$resources.Add($logo)
            $canvas.DrawImage($logo,864,4,196,196)
        }else{
            $icon=[Drawing.Icon]::new($IconPath,256,256);$resources.Add($icon)
            $canvas.DrawIcon($icon,[Drawing.Rectangle]::new(864,4,196,196))
        }
        $image.Save($path,[Drawing.Imaging.ImageFormat]::Bmp)
    }finally{
        foreach($item in $resources){$item.Dispose()}
        $canvas.Dispose();$image.Dispose()
    }
}
$installer=$db=$summary=$null
Push-Location -LiteralPath $tempDir
try{
    Copy-Item -LiteralPath $AppPath -Destination '.\PetExe'
    Copy-Item -LiteralPath $GuidePath -Destination '.\UserGuide'
    $ddf=@(
        '.OPTION EXPLICIT','.Set Cabinet=ON','.Set Compress=ON','.Set CompressionType=MSZIP',
        '.Set CabinetNameTemplate=Pet.cab','.Set DiskDirectoryTemplate=.','.Set MaxDiskSize=0',
        '.Set MaxCabinetSize=0','.Set MaxDiskFileCount=0','.Set MaxErrors=1',
        '.Set RptFileName=Pet.rpt','.Set InfFileName=Pet.inf','PetExe','UserGuide'
    )
    [IO.File]::WriteAllLines((Join-Path $tempDir 'Pet.ddf'),$ddf,[Text.Encoding]::ASCII)
    $cabOut=& "$env:SystemRoot\System32\makecab.exe" /F Pet.ddf 2>&1
    if($LASTEXITCODE -or !(Test-Path -LiteralPath '.\Pet.cab')){throw ("makecab failed. "+($cabOut -join ' '))}
    $bannerPath=Join-Path $tempDir 'Header.bmp'
    New-PackageBanner $bannerPath
    $installer=New-Object -ComObject WindowsInstaller.Installer
    $db=Invoke-Msi $installer 'OpenDatabase' @([string]$target,3)
    $crlf=[Environment]::NewLine
    [IO.File]::WriteAllText((Join-Path $tempDir 'lang.idt'),$crlf+$crlf+"936"+[char]9+"_ForceCodepage"+$crlf,[Text.Encoding]::ASCII)
    Invoke-Msi $db 'Import' @([string]$tempDir,'lang.idt')
    $summary=Invoke-Msi $db 'SummaryInformation' @(15) 'GetProperty'
    foreach($n in @(1,2,3,4,5,6,7,9,14,15,18,19)){
        $value=@{1=[int16]936;2='Installation Database';3='小傻龙';4='小傻龙桌宠';5='Installer,MSI';6='安装小傻龙桌面伙伴';7='Intel;2052';9=$package;14=[int]500;15=[int]10;18='XiaoShaLong Installer';19=[int]2}[$n]
        Invoke-Msi $summary 'Property' @($n,$value) 'SetProperty'
    }
    Invoke-Msi $summary 'Persist'
    Close-Msi $summary;$summary=$null
    $exeSize=(Get-Item -LiteralPath $AppPath).Length
    $guideSize=(Get-Item -LiteralPath $GuidePath).Length
    $fileVer=[Diagnostics.FileVersionInfo]::GetVersionInfo($AppPath)
    $fv='{0}.{1}.{2}.{3}' -f $fileVer.FileMajorPart,$fileVer.FileMinorPart,$fileVer.FileBuildPart,$fileVer.FilePrivatePart
    Add-MsiTable Property 'Property Value' 's72 l0' 'Property' @(
        'ProductName^小傻龙',"ProductVersion^$Version",'Manufacturer^小傻龙桌宠','ProductLanguage^2052',
        "ProductCode^$product","UpgradeCode^$upgrade",'INSTALLLEVEL^1','ARPPRODUCTICON^Dragon.ico',
        'ARPCOMMENTS^双形态桌面伙伴，支持换装、互动、陪伴和对话。','DefaultUIFont^Normal',
        'SecureCustomProperties^OLDRELEASE;NEWRELEASE','MSIRESTARTMANAGERCONTROL^DisableShutdown','REBOOT^ReallySuppress',
        'SetupMarker^Software\XiaoShaLong\Installer\ShellRegistration'
    )
    Add-MsiTable Directory 'Directory Directory_Parent DefaultDir' 's72 S72 l255' 'Directory' @(
        'TARGETDIR^^SourceDir','LocalAppDataFolder^TARGETDIR^.','ProgramsRoot^LocalAppDataFolder^Programs',
        'INSTALLFOLDER^ProgramsRoot^XSLONG|XiaoShaLong','DesktopFolder^TARGETDIR^.','ProgramMenuFolder^TARGETDIR^.'
    )
    Add-MsiTable Component 'Component ComponentId Directory_ Attributes Condition KeyPath' 's72 S38 s72 i2 S255 S72' 'Component' @(
        'MainProgram^{94CD81F7-62B0-43AF-8765-F5937D89894C}^INSTALLFOLDER^4^^InstalledVersion',
        'StartItems^{3AF4857E-12AA-497E-A4F0-89C4A7F2CB48}^INSTALLFOLDER^4^^InstalledShortcuts'
    )
    Add-MsiTable Feature 'Feature Feature_Parent Title Description Display Level Directory_ Attributes' 's38 S38 L64 L255 I2 i2 S72 i2' 'Feature' @(
        'DesktopPet^^小傻龙^安装小傻龙和使用说明^1^1^INSTALLFOLDER^8'
    )
    Add-MsiTable FeatureComponents 'Feature_ Component_' 's38 s72' 'Feature_ Component_' @('DesktopPet^MainProgram','DesktopPet^StartItems')
    Add-MsiTable File 'File Component_ FileName FileSize Version Language Attributes Sequence' 's72 s72 l255 i4 S72 S20 I2 i2' 'File' @(
        "PetExe^MainProgram^XSL.EXE|小傻龙.exe^$exeSize^$fv^^16896^1",
        "UserGuide^MainProgram^GUIDE.TXT|使用说明.txt^$guideSize^^^16896^2"
    )
    Add-MsiTable Media 'DiskId LastSequence DiskPrompt Cabinet VolumeLabel Source' 'i2 i2 L64 S255 S32 S72' 'DiskId' @('1^2^^#Pet.cab^^')
    Add-MsiTable Shortcut 'Shortcut Directory_ Name Component_ Target Arguments Description Hotkey Icon_ IconIndex ShowCmd WkDir' 's72 s72 l128 s72 s72 S255 L255 I2 S72 I2 I2 S72' 'Shortcut' @(
        'DesktopLink^DesktopFolder^XSL|小傻龙^StartItems^[#PetExe]^^启动小傻龙^^Dragon.ico^0^1^INSTALLFOLDER',
        'StartLink^ProgramMenuFolder^XSL|小傻龙^StartItems^[#PetExe]^^启动小傻龙^^Dragon.ico^0^1^INSTALLFOLDER'
    )
    Add-MsiTable RemoveFile 'FileKey Component_ FileName DirProperty InstallMode' 's72 s72 L255 s72 i2' 'FileKey' @(
        'EmptyFolder^MainProgram^^INSTALLFOLDER^2'
    )
    # On install or repair this is a harmless marker in our private installer key.
    # Only a matching, quoted --startup command changes the uninstall target.
    # The Run key itself is never created or deleted by this package.
    Add-MsiTable Registry 'Registry Root Key Name Value Component_' 's72 i2 l255 L255 L0 s72' 'Registry' @(
        'InstalledVersion^1^Software\XiaoShaLong\Installer^Version^[ProductVersion]^MainProgram',
        'InstalledShortcuts^1^Software\XiaoShaLong\Installer^Path^[INSTALLFOLDER]^StartItems',
        'SetupLifecycle^1^Software\XiaoShaLong\Installer\ShellRegistration^*^^StartItems',
        'ManagedStartup^1^[SetupMarker]^XiaoShaLong^Installed^StartItems'
    )
    # AppSearch probes all locator classes and joins Signature even when a
    # RegLocator row explicitly requests a raw value. Empty tables are real
    # schema dependencies, but a Signature record would request a file search.
    Add-MsiTable Signature 'Signature FileName MinVersion MaxVersion MinSize MaxSize MinDate MaxDate Languages' 's72 s255 S20 S20 I4 I4 I4 I4 S255' 'Signature'
    Add-MsiTable CompLocator 'Signature_ ComponentId Type' 's72 s38 I2' 'Signature_'
    Add-MsiTable IniLocator 'Signature_ FileName Section Key Field Type' 's72 l255 s96 s128 I2 I2' 'Signature_'
    Add-MsiTable DrLocator 'Signature_ Parent Path Depth' 's72 S72 L255 I2' 'Signature_ Parent Path'
    Add-MsiTable RegLocator 'Signature_ Root Key Name Type' 's72 i2 s255 S255 I2' 'Signature_' @(
        'StartupCommand^1^Software\Microsoft\Windows\CurrentVersion\Run^XiaoShaLong^2'
    )
    Add-MsiTable AppSearch 'Property Signature_' 's72 s72' 'Property Signature_' @(
        'RECORDEDSTARTUP^StartupCommand'
    )
    Add-MsiTable Upgrade 'UpgradeCode VersionMin VersionMax Language Attributes Remove ActionProperty' 's38 S20 S20 S255 i4 S255 s72' 'UpgradeCode VersionMin VersionMax Language Attributes' @(
        "$upgrade^0.0.0^$Version^^256^^OLDRELEASE","$upgrade^$Version^^^2^^NEWRELEASE"
    )
    Add-MsiTable LaunchCondition 'Condition Description' 's255 l255' 'Condition' @(
        'NOT NEWRELEASE OR Installed^已安装较新的小傻龙，请使用同版本或更新的安装包。',
        'NOT ALLUSERS OR Installed^本软件只为当前用户安装，请直接双击安装包。'
    )
    Add-MsiTable CustomAction 'Action Type Source Target' 's72 i2 S72 S255' 'Action' @(
        'RememberPath^51^ARPINSTALLLOCATION^[INSTALLFOLDER]',
        'PrepareStartup^51^ExpectedStartup^"[INSTALLFOLDER]小傻龙.exe" --startup',
        'SelectStartup^51^SetupMarker^Software\Microsoft\Windows\CurrentVersion\Run',
        'LaunchPet^210^PetExe^'
    )
    $seq=@(
        'FindRelatedProducts^NOT Installed^25','AppSearch^^50','LaunchConditions^^100',
        'CostInitialize^^800','FileCost^^900','CostFinalize^^1000'
    )
    Add-MsiTable InstallExecuteSequence 'Action Condition Sequence' 's72 S255 I2' 'Action' ($seq+@(
        'RememberPath^^1010','InstallValidate^^1400','InstallInitialize^^1500',
        'RemoveExistingProducts^OLDRELEASE^1501','ProcessComponents^^1600','UnpublishFeatures^^1800',
        'PrepareStartup^REMOVE~="ALL" AND NOT UPGRADINGPRODUCTCODE^2100',
        'SelectStartup^REMOVE~="ALL" AND NOT UPGRADINGPRODUCTCODE AND RECORDEDSTARTUP AND RECORDEDSTARTUP ~= ExpectedStartup^2150',
        'RemoveRegistryValues^^2600','RemoveShortcuts^^3200','RemoveFiles^^3500','InstallFiles^^4000',
        'CreateShortcuts^^4500','WriteRegistryValues^^5000','RegisterUser^^6000','RegisterProduct^^6100',
        'PublishFeatures^^6300','PublishProduct^^6400','InstallFinalize^^6600'
    ))
    Add-MsiTable InstallUISequence 'Action Condition Sequence' 's72 S255 I2' 'Action' ($seq+@(
        'Welcome^NOT Installed AND NOT REMOVE^1100',
        'Service^Installed AND NOT REMOVE AND NOT REINSTALL AND NOT ADDLOCAL AND NOT UPGRADINGPRODUCTCODE^1110',
        'Working^^1200','ExecuteAction^^1300','Complete^^-1','Failed^^-3'
    ))
    Add-MsiTable TextStyle 'TextStyle FaceName Size Color StyleBits' 's72 s32 i2 I4 I2' 'TextStyle' @(
        'Normal^Microsoft YaHei UI^9^^0','Headline^Microsoft YaHei UI^13^8278858^1','Hint^Microsoft YaHei UI^9^8156009^0'
    )
    Add-MsiTable Dialog 'Dialog HCentering VCentering Width Height Attributes Title Control_First Control_Default Control_Cancel' 's72 i2 i2 i2 i2 I4 L128 s50 S50 S50' 'Dialog' @(
        'Welcome^50^50^380^226^7^小傻龙安装向导^Install^Install^Cancel',
        'Service^50^50^380^226^7^小傻龙维护向导^Repair^Repair^Cancel',
        'Working^50^50^380^226^5^正在处理小傻龙^Cancel^^Cancel',
        'Complete^50^50^380^226^7^小傻龙安装向导^Finish^Finish^Finish',
        'Failed^50^50^380^226^7^小傻龙安装向导^Finish^Finish^Finish'
    )
    $controls=foreach($dlg in 'Welcome','Service','Working','Complete','Failed'){
        "$dlg^Header^Bitmap^0^0^380^68^1^^Brand^^"
        "$dlg^Rule^Line^0^185^380^1^1^^^^"
    }
    Add-MsiTable Control 'Dialog_ Control Type X Y Width Height Attributes Property Text Control_Next Help' 's72 s50 s20 i2 i2 i2 i2 I4 S50 L0 S50 L50' 'Dialog_ Control' ($controls+@(
        'Welcome^Title^Text^19^80^340^21^3^^{&Headline}欢迎安装小傻龙^^',
        'Welcome^Info^Text^20^107^341^25^3^^仅为当前用户安装。你可以从桌面或开始菜单打开她。^^',
        'Welcome^Location^Text^20^132^341^26^3^^{&Hint}安装位置    [INSTALLFOLDER]^^',
        'Welcome^Note^Text^20^160^341^19^3^^升级前请先退出正在运行的小傻龙。^^',
        'Welcome^Install^PushButton^208^195^73^21^3^^安装(&I)^Cancel^',
        'Welcome^Cancel^PushButton^289^195^73^21^3^^取消(&C)^Install^',
        'Service^Title^Text^19^80^340^21^3^^{&Headline}管理已安装的小傻龙^^',
        'Service^Info^Text^20^107^340^33^3^^修复可恢复程序文件和快捷方式。卸载会移除本软件及其快捷方式，保留个人设置、密钥和聊天存档。^^',
        'Service^Note^Text^20^152^340^20^3^^{&Hint}继续前请先从系统托盘退出小傻龙。^^',
        'Service^Repair^PushButton^127^195^73^21^3^^修复(&R)^Remove^',
        'Service^Remove^PushButton^208^195^73^21^3^^卸载(&U)^Cancel^',
        'Service^Cancel^PushButton^289^195^73^21^3^^取消(&C)^Repair^',
        'Working^Title^Text^19^80^340^21^3^^{&Headline}正在处理，请稍候^^',
        'Working^Activity^Text^20^113^340^20^3^^正在准备文件…^^',
        'Working^Progress^ProgressBar^20^143^340^12^65539^^^^',
        'Working^Cancel^PushButton^289^195^73^21^3^^取消(&C)^Cancel^',
        'Complete^Title^Text^19^80^340^21^3^^{&Headline}操作已完成^^',
        'Complete^Info^Text^20^111^341^52^3^^从桌面或开始菜单启动小傻龙。单击头部摸摸她，双击变身，右键打开菜单。^^',
        'Complete^Removed^Text^20^111^341^52^2^^小傻龙已卸载。个人设置和聊天存档仍保存在本机。^^',
        'Complete^Launch^PushButton^194^195^87^21^3^^启动小傻龙(&L)^Finish^',
        'Complete^Finish^PushButton^289^195^73^21^3^^完成(&F)^Launch^',
        'Failed^Title^Text^19^80^340^21^3^^{&Headline}未能完成操作^^',
        'Failed^Info^Text^20^111^340^49^3^^请先退出小傻龙，检查磁盘空间和当前账户的写入权限，再重新运行安装包。^^',
        'Failed^Finish^PushButton^289^195^73^21^3^^关闭(&C)^Finish^'
    ))
    Add-MsiTable ControlEvent 'Dialog_ Control_ Event Argument Condition Ordering' 's72 s50 s50 l255 S255 I2' 'Dialog_ Control_ Event Argument Condition' @(
        'Welcome^Install^EndDialog^Return^1^1','Welcome^Cancel^EndDialog^Exit^1^1',
        'Service^Cancel^EndDialog^Exit^1^1','Service^Repair^ReinstallMode^amus^1^1','Service^Repair^Reinstall^ALL^1^2',
        'Service^Repair^EndDialog^Return^1^3','Service^Remove^Remove^ALL^1^1','Service^Remove^EndDialog^Return^1^2',
        'Working^Cancel^EndDialog^Exit^1^1',
        'Complete^Launch^DoAction^LaunchPet^NOT REMOVE^1','Complete^Launch^EndDialog^Return^1^2',
        'Complete^Finish^EndDialog^Return^1^1','Failed^Finish^EndDialog^Return^1^1'
    )
    Add-MsiTable ControlCondition 'Dialog_ Control_ Action Condition' 's72 s50 s50 s255' 'Dialog_ Control_ Action' @(
        'Complete^Launch^Hide^REMOVE','Complete^Info^Hide^REMOVE','Complete^Removed^Show^REMOVE'
    )
    Add-MsiTable EventMapping 'Dialog_ Control_ Event Attribute' 's72 s50 s50 s50' 'Dialog_ Control_ Event' @(
        'Working^Activity^ActionText^Text','Working^Progress^SetProgress^Progress'
    )
    Add-MsiTable ActionText 'Action Description Template' 's72 L0 L0' 'Action' @(
        'InstallFiles^正在安装小傻龙…^','RemoveFiles^正在移除原文件…^',
        'CreateShortcuts^正在创建快捷方式…^','RemoveShortcuts^正在移除快捷方式…^','InstallFinalize^正在完成操作…^'
    )
    Add-MsiTable Icon 'Name Data' 's72 v0' 'Name'
    Add-MsiTable Binary 'Name Data' 's72 v0' 'Name'
    Add-MsiStream 'Icon' 'Dragon.ico' $IconPath
    Add-MsiStream 'Binary' 'Brand' $bannerPath
    Add-MsiStream '_Streams' 'Pet.cab' (Join-Path $tempDir 'Pet.cab')
    Invoke-Msi $db 'Commit'
    Close-Msi $db;$db=$null
    [IO.File]::Copy($target,$OutputPath,$true)
    Write-Output "MSI $Version $product $OutputPath"
}finally{
    Close-Msi $summary;Close-Msi $db;Close-Msi $installer
    Pop-Location
    if((Split-Path -Parent $tempDir) -eq $folder -and [IO.Path]::GetFileName($tempDir) -match '^package-[a-f0-9]{32}$'){
        Get-ChildItem -LiteralPath $tempDir -File | ForEach-Object {Remove-Item -LiteralPath $_.FullName -Force}
        [IO.Directory]::Delete($tempDir,$false)
    }
}
