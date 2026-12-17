using System;
using System.IO;

namespace TwinDragon {
    sealed partial class Companion {
        void VerifyDesktop(string wd){
            var source=Directory.CreateDirectory(Path.Combine(wd,"portable")).FullName;
            var target=Directory.CreateDirectory(Path.Combine(wd,"desktop")).FullName;
            string legacy=Path.Combine(source,Preferences.Name), current=Path.Combine(target,Preferences.Name);
            string options=Path.Combine(target,"options.txt"), companion=Path.Combine(target,"companion.txt");
            var q=new Companion(null,target);
            try{
                Require(DesktopApp.Manual().Contains("导入旧版设置"),"embedded guide");
                Require(!DesktopApp.Installed&&!DesktopApp.ReadStartup()&&!DesktopApp.SetStartup(true),"portable startup isolation");
                File.WriteAllText(legacy,"unrelated file");
                Require(!DesktopApp.ImportBeside(source,target)&&!File.Exists(current),"invalid migration");
                var layout=new Preferences{Zoom=60,X=106,Y=688,Large=true,Top=true,Mode=Rest,Effects=true};
                Require(!layout.Write(legacy),"protect foreign preferences");
                File.Delete(legacy);
                Require(layout.Write(legacy)&&DesktopApp.ImportBeside(source,target),"legacy migration");
                q.ApplySavedLayout(Preferences.Load(current));
                var state=q.Snapshot();
                Require(state.Big&&state.Zoom==60&&state.Top&&state.Mode==Rest&&state.Effects,"restored settings");
                q.PanelCommand("zoom",110);q.PanelCommand("big",0);
                q.PanelCommand("mode",Work);q.PanelCommand("pause",1);
                state=q.Snapshot();
                Require(state.Paused&&state.Zoom==110&&state.Mode==Work&&!state.Big,"panel to player");
                q.PanelCommand("pause",0);q.PanelCommand("zoom",300);
                Require(q.Snapshot().Zoom==180&&!q.Snapshot().Paused,"scale limits");
                q.Save();
                Require(!DesktopApp.ImportBeside(source,target)&&Preferences.Load(current).Zoom==180&&Preferences.Load(legacy).Zoom==60,"keep current layout");
                Require(!DesktopApp.PriorData(target),"layout is not consent");
                q.ReadCareSettings(target);
                Require(q.LocalOnly&&!q.day.Enabled&&File.Exists(options)&&File.Exists(companion),"offline defaults");
                q.day.Flags=DayOption.All;
                Require(q.day.Write(companion),"save opt-in");
                File.WriteAllLines(options,new[]{"chatgpt","off","quiet",""});
                q.ReadCareSettings(target);
                Require(q.day.Enabled&&!q.LocalOnly&&!q.UsingApi&&!q.Murmur&&!q.AutoAct,"legacy choices");
                File.Delete(options);File.WriteAllText(companion,"corrupt");
                q.ReadCareSettings(target);
                Require(!q.day.Enabled&&q.LocalOnly&&!File.Exists(options),"partial data, no implicit consent");
                Console.WriteLine("Desktop: guide, controller, portable isolation, preferences, opt-in and partial migration passed.");
            }finally{
                q.Close();
                foreach(var f in new[]{legacy,current,options,companion})if(File.Exists(f))File.Delete(f);
                Directory.Delete(source);Directory.Delete(target);
            }
        }
    }
}