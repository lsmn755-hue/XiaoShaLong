using System;
using System.IO;
using System.Threading;
using System.Windows;
namespace TwinDragon {
    static class Start {
        [STAThread] static int Main(string[] args) {
            bool startup=Array.Exists(args,s=>s=="--startup");
            try{
                bool first;
                using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,DesktopApp.Single,out first)){
                    if(!first){
                        if(startup)return 0;
                        wake.Set();
                        EventWaitHandle current;
                        if(EventWaitHandle.TryOpenExisting(DesktopApp.Live,out current))current.Dispose();
                        else MessageBox.Show("旧版小傻龙正在运行。请右键角色选择「退出小傻龙」，再从开始菜单启动新版。","小傻龙",MessageBoxButton.OK,MessageBoxImage.Information);
                        return 0;
                    }
                    using(var live=new EventWaitHandle(false,EventResetMode.ManualReset,DesktopApp.Live)){
                        AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){
                            DesktopApp.Record(e.ExceptionObject as Exception);
                        };
                        var folder=DesktopApp.PerUser;
                        Directory.CreateDirectory(folder);
                        bool firstLaunch=!File.Exists(Path.Combine(folder,Preferences.Name));
                        if(firstLaunch)DesktopApp.ImportBeside(AppDomain.CurrentDomain.BaseDirectory,folder);
                        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
                        var pet=new Companion(wake,folder);
                        pet.FirstVisit=firstLaunch&&!startup;
                        pet.OpenPanelAtLaunch=!startup&&Array.Exists(args,s=>s=="--settings");
                        return app.Run(pet);
                    }
                }
            }catch(Exception e){
                DesktopApp.Record(e);
                if(!startup)MessageBox.Show("小傻龙暂时无法启动。请检查当前用户的本地存档目录是否可写，或从安装包修复程序。\n错误类型  "+e.GetType().Name,"小傻龙",MessageBoxButton.OK,MessageBoxImage.Information);
                return 1;
            }
        }
    }
}