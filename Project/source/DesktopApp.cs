using System;
using System.IO;
using System.Globalization;
using System.Reflection;
using System.Diagnostics;
using System.Text;
using Microsoft.Win32;

namespace TwinDragon {
    static class DesktopApp {
        internal const string Release="4.0.0";
        internal const string Product="小傻龙";
        internal const string FolderName="XiaoShaLong";
        internal const string Single=@"Local\XiaoShaLong_DuoMotion_202612";
        internal const string Live=@"Local\XiaoShaLong_Desktop_4";
        const string StartupKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static string PerUser{
            get{
                string root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if(String.IsNullOrEmpty(root))throw new IOException();
                return Path.Combine(root,FolderName,"TwinDragon");
            }
        }
        internal static string ProgramFile{get{return Assembly.GetExecutingAssembly().Location;}}
        internal static bool Installed {
            get{
                string path=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if(String.IsNullOrEmpty(path))return false;
                return String.Equals(Path.GetFullPath(ProgramFile),Path.Combine(path,"Programs",FolderName,Product+".exe"),StringComparison.OrdinalIgnoreCase);
            }
        }
        static string StartupLine{get{return "\""+ProgramFile+"\" --startup";}}
        static bool Matches(string line){return String.Equals(line,StartupLine,StringComparison.OrdinalIgnoreCase);}
        internal static bool ReadStartup(){
            if(!Installed)return false;
            try{
                using(var k=Registry.CurrentUser.OpenSubKey(StartupKey,false))
                    return k!=null&&Matches(k.GetValue(FolderName) as string);
            }catch{return false;}
        }
        internal static bool SetStartup(bool enabled){
            if(!Installed||StartupLine.Length>260)return false;
            try{
                using(var k=Registry.CurrentUser.CreateSubKey(StartupKey)){
                    if(k==null)return false;
                    object value=k.GetValue(FolderName,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if(value!=null&&!Matches(value as string))return false;
                    if(enabled)k.SetValue(FolderName,StartupLine,RegistryValueKind.String);
                    else if(value!=null)k.DeleteValue(FolderName,false);
                }
                return ReadStartup()==enabled;
            }catch{return false;}
        }
        internal static string Manual(){
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Guide.txt")){
                if(s==null)return "小傻龙\n\n开始使用\n  请查看安装目录中的使用说明.txt。";
                using(var r=new StreamReader(s,Encoding.UTF8,true))return r.ReadToEnd();
            }
        }
        internal static bool PriorData(string folder){
            foreach(string f in new[]{"options.txt","companion.txt","wardrobe.txt","notebook.v1.bin","api.v1.bin"})
                if(File.Exists(Path.Combine(folder,f)))return true;
            return false;
        }
        internal static bool ImportBeside(string source,string destination){
            string oldFile=Path.Combine(source,Preferences.Name);
            string newFile=Path.Combine(destination,Preferences.Name);
            if(File.Exists(newFile)||!File.Exists(oldFile))return false;
            var settings=Preferences.Load(oldFile);
            return settings.Placed&&settings.Write(newFile);
        }
        // Diagnostic values are deliberately limited to types and error codes.
        internal static void Record(Exception error){
            try{
                if(error==null)return;
                var dir=PerUser;Directory.CreateDirectory(dir);
                var path=Path.Combine(dir,"desktop-errors.log");
                if(File.Exists(path)&&(new FileInfo(path).Attributes&FileAttributes.ReparsePoint)!=0)return;
                string line=DateTimeOffset.Now.ToString("o",CultureInfo.InvariantCulture)+" "+Release+" "+
                    error.GetType().Name+" "+error.HResult.ToString("X8",CultureInfo.InvariantCulture)+Environment.NewLine;
                if(File.Exists(path)&&new FileInfo(path).Length>32768)File.WriteAllText(path,line);
                else File.AppendAllText(path,line);
            }catch{}
        }
    }
}