using System;
using System.Windows;
using System.IO;
using System.Diagnostics;
using System.Windows.Threading;
using Microsoft.Win32;
namespace TwinDragon {
    sealed partial class Companion {
        internal bool FirstVisit=false,OpenPanelAtLaunch=false;
        PetTray tray;
        ControlCenter panel;
        GuideWindow guide;
        bool tucked,importing;
        bool ViewingOptions {get{return panel!=null&&panel.IsActive||guide!=null&&guide.IsActive;}}
        bool BlockDesktop {get{return closed||apiOpen||closetOpen||importing||down;}}
        void BeginDesktop(){
            if(wake==null)return;
            tray=new PetTray(TrayCommand);
            if(!tray.Start()){tray.Dispose();tray=null;}
            else ShowInTaskbar=false;
            RefreshDesktop();
            if(FirstVisit||OpenPanelAtLaunch)
                Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(OpenCenter));
        }
        void StopDesktop(){
            if(tray!=null){tray.Dispose();tray=null;}
            if(guide!=null)guide.Close();
            if(panel!=null)panel.Close();
        }
        PanelState Snapshot(){
            var profile=CurrentApi;
            return new PanelState{
                Big=pref.Large,Top=pref.Top,Effects=pref.Effects,Murmur=Murmur,AutoAct=AutoAct,
                AutoStart=DesktopApp.ReadStartup(),Day=day.Enabled,Hidden=tucked||dayHidden,Paused=paused,
                Tray=tray!=null,Installed=DesktopApp.Installed,Zoom=pref.Zoom,Mode=mode,Dress=chosen,
                Version=DesktopApp.Release,
                Connection=LocalOnly?"仅本地互动":!UsingApi?"ChatGPT 账号":profile==null?"API 待配置":profile.Name+" · "+profile.Model
            };
        }
        void RefreshDesktop(){
            if(closed)return;
            if(tray!=null)tray.Update(tucked||dayHidden,paused,pref.Large);
            if(panel!=null&&panel.IsVisible)panel.Refresh(Snapshot());
        }
        void OpenCenter(){
            if(BlockDesktop)return;
            clickDelay.Stop();
            if(panel==null){
                panel=new ControlCenter(Snapshot(),PanelCommand);
                panel.Closed+=delegate{panel=null;};
                panel.Activated+=delegate{RefreshDesktop();};
            }
            RaiseWindow(panel);
        }
        static void RaiseWindow(Window win){
            if(!win.IsVisible)win.Show();
            if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
            win.Activate();
        }
        void ShowGuide(){
            if(guide==null){
                guide=new GuideWindow(DesktopApp.Manual());
                guide.Closed+=delegate{guide=null;};
            }
            RaiseWindow(guide);
        }
        void SetHidden(bool hide){
            if(hide){
                if(tray==null||tucked||dayHidden)return;
                clickDelay.Stop();tucked=true;StopFrames();Hide();
            }else{
                dayAllowHide=Now+30;tucked=false;dayHidden=false;
                if(WindowState!=WindowState.Normal)WindowState=WindowState.Normal;
                if(!IsVisible)Show();
                last=Now;figure.InvalidateVisual();Frames();
            }
            RefreshDesktop();
        }
        void TrayCommand(string action){
            if(BlockDesktop)return;
            int value=0;
            if(action=="hide")value=tucked||dayHidden?0:1;
            if(action=="pause")value=paused?0:1;
            if(action=="big")value=pref.Large?0:1;
            PanelCommand(action,value);
        }
        void PanelCommand(string action,int value){
            if(BlockDesktop)return;
            bool yes=value!=0;
            clickDelay.Stop();
            try{
                switch(action){
                    case "panel":OpenCenter();break;
                    case "hide":SetHidden(yes);break;
                    case "home":BringBack();break;
                    case "big":if(yes!=pref.Large)Switch(yes);break;
                    case "zoom":Zoom(value);break;
                    case "mode":if(value>=Roam&&value<=East){if(tucked||dayHidden)SetHidden(false);SelectMode(value,true);}break;
                    case "pause":if(paused!=yes)Pause();break;
                    case "top":Topmost=pref.Top=yes;if(desk!=null)desk.Topmost=yes;Queue();break;
                    case "effects":pref.Effects=yes;if(!yes)journey.Select(pref.Large,true);figure.InvalidateVisual();Queue();break;
                    case "murmur":Murmur=yes;break;
                    case "autoact":AutoAct=yes;break;
                    case "day":if(day.Enabled!=yes)ToggleDay(DayOption.On);break;
                    case "startup":
                        if(!DesktopApp.SetStartup(yes))MessageBox.Show("未能修改开机启动。请使用安装版，并检查当前账户的启动项权限。","小傻龙");
                        break;
                    case "chat":case "memory":OpenDesk(action=="memory");break;
                    case "api":ApiSettings(panel!=null&&panel.IsVisible?(Window)panel:this);break;
                    case "closet":OpenWardrobe();break;
                    case "folder":
                        Directory.CreateDirectory(homeDir);
                        Process.Start(new ProcessStartInfo(homeDir){UseShellExecute=true,Verb="open"});break;
                    case "guide":ShowGuide();break;
                    case "import":ImportDesktop();break;
                    case "exit":Close();break;
                }
            }catch(Exception ex){
                DesktopApp.Record(ex);
                MessageBox.Show("操作未完成。请重试或重新启动小傻龙。\n错误类型  "+ex.GetType().Name,"小傻龙",MessageBoxButton.OK,MessageBoxImage.Information);
            }finally{RefreshDesktop();}
        }
        void ImportDesktop(){
            if(panel==null||!panel.IsVisible)return;
            importing=true;
            try{
                var dlg=new OpenFileDialog{Title="选择旧版小傻龙动画.ini",CheckFileExists=true,
                    Filter="小傻龙旧版设置 (*.ini)|*.ini",Multiselect=false};
                if(dlg.ShowDialog(panel)!=true)return;
                var prior=Preferences.Load(dlg.FileName);
                if(!prior.Placed){
                    MessageBox.Show(panel,"未识别这份设置。请在旧程序旁选择「小傻龙动画.ini」。","导入旧版设置");
                    return;
                }
                if(MessageBox.Show(panel,"将恢复"+(prior.Large?"正常版":"Q 版")+"、"+prior.Zoom+"% 大小、位置、动作、星光和置顶。\n聊天、密钥和衣橱不受影响。现在应用吗？",
                    "导入旧版设置",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
                ApplySavedLayout(prior);
                Save();
            }finally{importing=false;RefreshDesktop();}
        }
        void ApplySavedLayout(Preferences prior){
            pref.Zoom=prior.Zoom;pref.Top=prior.Top;pref.Effects=prior.Effects;
            Topmost=pref.Top;if(desk!=null)desk.Topmost=pref.Top;
            pref.Large=prior.Large;journey.Select(pref.Large,true);
            Place(new Point(prior.X,prior.Y));
            SelectMode(prior.Mode>Work?Rest:prior.Mode,false);
            if(changing){Commit();transition=0;}
            Tip("已恢复旧版桌面设置",2.3);Queue();
        }
    }
}