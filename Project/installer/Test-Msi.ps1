# Read-only validation. Never opens an install session or executes setup actions.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$AppPath,
    [Parameter(Mandatory=$true)][string]$GuidePath,
    [Parameter(Mandatory=$true)][string]$IconPath,
    [Parameter(Mandatory=$true)][string]$OutputPath,
    [string]$Version='4.0.0'
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$AppPath=(Get-Item -LiteralPath $AppPath).FullName
$GuidePath=(Get-Item -LiteralPath $GuidePath).FullName
$IconPath=(Get-Item -LiteralPath $IconPath).FullName
$OutputPath=(Get-Item -LiteralPath $OutputPath).FullName
if (-not ('XiaoShaLong.CheckMsi' -as [type])) {
    Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;
namespace XiaoShaLong {
    public static class CheckMsi {
        [DllImport("msi.dll", CharSet=CharSet.Unicode)] static extern int MsiOpenDatabase(string path,IntPtr persist,out uint db);
        [DllImport("msi.dll", CharSet=CharSet.Unicode)] static extern int MsiDatabaseOpenView(uint db,string query,out uint view);
        [DllImport("msi.dll")] static extern int MsiViewExecute(uint view,uint fields);
        [DllImport("msi.dll")] static extern int MsiViewFetch(uint view,out uint record);
        [DllImport("msi.dll")] static extern int MsiRecordReadStream(uint record,uint field,byte[] data,ref uint count);
        [DllImport("msi.dll", CharSet=CharSet.Unicode)] static extern int MsiRecordGetString(uint record,uint field,StringBuilder text,ref uint count);
        [DllImport("msi.dll")] static extern int MsiCloseHandle(uint handle);
        static void Validate(int result,string task){
            if(result!=0)throw new InvalidDataException(task+" failed, Windows Installer error "+result);
        }
        public static string[] Query(string path,string sql,string file){
            uint db=0,view=0,record=0;
            var output=new List<string>();
            try{
                Validate(MsiOpenDatabase(path,IntPtr.Zero,out db),"Read MSI");
                Validate(MsiDatabaseOpenView(db,sql,out view),sql);
                Validate(MsiViewExecute(view,0),sql);
                while(true){
                    int result=MsiViewFetch(view,out record);
                    if(result==259)break;
                    Validate(result,sql);
                    if(String.IsNullOrEmpty(file)){
                        var text=new StringBuilder(8192);uint size=8192;
                        Validate(MsiRecordGetString(record,1,text,ref size),sql);
                        output.Add(text.ToString());
                    } else {
                        using(var s=File.Open(file,FileMode.CreateNew,FileAccess.Write)){
                            var buffer=new byte[65536];
                            for(;;){
                                uint count=(uint)buffer.Length;
                                Validate(MsiRecordReadStream(record,1,buffer,ref count),sql);
                                if(count==0)break;
                                s.Write(buffer,0,(int)count);
                            }
                        }
                        output.Add(file);
                    }
                    MsiCloseHandle(record);record=0;
                }
                return output.ToArray();
            }finally{
                if(record!=0)MsiCloseHandle(record);
                if(view!=0)MsiCloseHandle(view);
                if(db!=0)MsiCloseHandle(db);
            }
        }
    }
}
"@
}
function Get-Column([string]$column,[string]$table,[string]$filter=''){
    $sql='SELECT '+[char]96+$column+[char]96+' FROM '+[char]96+$table+[char]96
    if($filter){$sql+=' WHERE '+$filter}
    [XiaoShaLong.CheckMsi]::Query($OutputPath,$sql,$null)
}
function Assert-Msi([bool]$test,[string]$reason){if(!$test){throw "Invalid installer: $reason"}}
function Get-PackageData([string]$field,[string]$name,[string]$dest){
    $sql='SELECT '+[char]96+'Data'+[char]96+' FROM '+[char]96+$field+[char]96+' WHERE '+[char]96+'Name'+[char]96+" = '$name'"
    $data=[XiaoShaLong.CheckMsi]::Query($OutputPath,$sql,$dest)
    Assert-Msi ($data.Length -eq 1) "missing stream $name"
}
function Test-Hash([string]$a,[string]$b){
    Assert-Msi ((Get-FileHash -LiteralPath $a).Hash -eq (Get-FileHash -LiteralPath $b).Hash) "mismatch $b"
}
function Get-PackageProperty([string]$key){
    Get-Column Value Property ("{0}Property{0} = '{1}'" -f [char]96,$key)
}
$parent=Split-Path -Parent $OutputPath
$tmp=Join-Path $parent ('msi-check-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($tmp)
try{
    $installer=$summary=$null
    try{
        $installer=New-Object -ComObject WindowsInstaller.Installer
        $summary=$installer.GetType().InvokeMember('SummaryInformation','GetProperty',$null,$installer,@([string]$OutputPath,0))
        $cp=$summary.GetType().InvokeMember('Property','GetProperty',$null,$summary,@(1))
        $platform=$summary.GetType().InvokeMember('Property','GetProperty',$null,$summary,@(7))
        $wordCount=$summary.GetType().InvokeMember('Property','GetProperty',$null,$summary,@(15))
        Assert-Msi ($cp -eq 936 -and $platform -eq 'Intel;2052') 'Chinese installer summary'
        Assert-Msi ($wordCount -eq 10) 'elevation or cabinet flags'
    }finally{
        if($null -ne $summary){[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($summary)}
        if($null -ne $installer){[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($installer)}
    }
    $tables=Get-Column Name _Tables
    foreach($required in 'Signature','CompLocator','IniLocator','DrLocator','RegLocator','AppSearch','Dialog','Control','ControlEvent','ControlCondition','TextStyle','ActionText','EventMapping','Binary','InstallUISequence'){
        Assert-Msi ($tables -contains $required) "missing required table $required"
    }
    Assert-Msi (!(Get-Column Signature Signature)) 'raw StartupCommand app search must not have file signatures'
    Assert-Msi ((Get-Column Type RegLocator) -eq '2') 'expected a raw registry search'
    Assert-Msi ((Get-PackageProperty ProductName) -ceq '小傻龙') 'installer language'
    Assert-Msi ((Get-PackageProperty ProductVersion) -ceq $Version) 'product version'
    Assert-Msi ((Get-PackageProperty ProductCode) -match '^\{[0-9A-F-]{36}\}$') 'product ID'
    Assert-Msi (!(Get-PackageProperty ALLUSERS)) 'unexpected machine installation'
    Assert-Msi ((Get-PackageProperty SetupMarker) -like 'Software\XiaoShaLong\Installer\*') 'marker'
    Assert-Msi ((Get-PackageProperty MSIRESTARTMANAGERCONTROL) -eq 'DisableShutdown') 'restart policy'
    Assert-Msi ((Get-Column Directory_Parent Directory ([char]96+'Directory'+[char]96+" = 'ProgramsRoot'")) -eq 'LocalAppDataFolder') 'installation scope'
    Assert-Msi ((Get-Column Root Registry | Where-Object {$_ -ne '1'} | Measure-Object).Count -eq 0) 'non-user registry value'
    Assert-Msi ((Get-Column Key Registry | Where-Object {$_ -like '*\Run'} | Measure-Object).Count -eq 0) 'unexpected autostart'
    Assert-Msi (((Get-Column Directory_ Shortcut | Sort-Object) -join ',') -ceq 'DesktopFolder,ProgramMenuFolder') 'shortcuts'
    Assert-Msi (((Get-Column File File|Sort-Object) -join ',') -ceq 'PetExe,UserGuide') 'unexpected payload'
    Assert-Msi ((Get-Column FileName File) -contains 'XSL.EXE|小傻龙.exe') 'executable name'
    Assert-Msi ((Get-Column FileName File) -contains 'GUIDE.TXT|使用说明.txt') 'guide name'
    Assert-Msi ((Get-Column Cabinet Media) -eq '#Pet.cab') 'external media'
    Assert-Msi (((Get-Column ActionProperty Upgrade|Sort-Object) -join ',') -ceq 'NEWRELEASE,OLDRELEASE') 'upgrade and downgrade detection'
    $guard=Get-Column Condition InstallExecuteSequence ([char]96+'Action'+[char]96+" = 'SelectStartup'")
    Assert-Msi ($guard -eq 'REMOVE~="ALL" AND NOT UPGRADINGPRODUCTCODE AND RECORDEDSTARTUP AND RECORDEDSTARTUP ~= ExpectedStartup') 'unexpected Run value cleanup'
    Assert-Msi ((Get-Column Target CustomAction ([char]96+'Action'+[char]96+" = 'PrepareStartup'")) -ceq '"[INSTALLFOLDER]小傻龙.exe" --startup') 'unexpected startup command'
    $seq=Get-Column Action InstallExecuteSequence
    foreach($item in @('InstallInitialize','InstallFiles','RemoveFiles','CreateShortcuts','RemoveShortcuts','InstallFinalize','RegisterProduct','PublishProduct','RemoveExistingProducts')){
        Assert-Msi ($seq -contains $item) "missing $item"
    }
    foreach($dlg in (Get-Column Dialog Dialog)){
        $query=([char]96+'Dialog'+[char]96+" = '$dlg'")
        $controlQuery=([char]96+'Dialog_'+[char]96+" = '$dlg'")
        $all=Get-Column Control Control $controlQuery
        foreach($first in 'Control_First','Control_Default','Control_Cancel'){
            $name=Get-Column $first Dialog $query
            if($name){Assert-Msi ($all -contains $name) "missing $name in $dlg"}
        }
        foreach($button in (Get-Column Control_ ControlEvent $controlQuery)){
            Assert-Msi ($all -contains $button) "missing button $button in $dlg"
        }
    }
    $cab=Join-Path $tmp 'Pet.cab'
    $ico=Join-Path $tmp 'Dragon.ico'
    $banner=Join-Path $tmp 'Header.bmp'
    Get-PackageData '_Streams' 'Pet.cab' $cab
    Get-PackageData 'Icon' 'Dragon.ico' $ico
    Get-PackageData 'Binary' 'Brand' $banner
    Test-Hash $IconPath $ico
    $log=& "$env:SystemRoot\System32\expand.exe" '-F:*' $cab $tmp 2>&1
    if($LASTEXITCODE){throw "Invalid cabinet. $log"}
    Test-Hash $AppPath (Join-Path $tmp 'PetExe')
    Test-Hash $GuidePath (Join-Path $tmp 'UserGuide')
    Write-Output ("MSI verified. Product "+(Get-PackageProperty ProductCode)+", SHA256 "+(Get-FileHash -LiteralPath $OutputPath).Hash)
}finally{
    if((Split-Path -Parent $tmp) -eq $parent -and [IO.Path]::GetFileName($tmp) -match '^msi-check-[a-f0-9]{32}$'){
        Get-ChildItem -LiteralPath $tmp -File | ForEach-Object {Remove-Item -LiteralPath $_.FullName -Force}
        [IO.Directory]::Delete($tmp,$false)
    }
}
