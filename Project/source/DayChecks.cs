using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    sealed partial class Companion {
        void Replay(ForegroundKind k,double now,double idle,int hour=13,bool full=false){
            ConsiderDay(new DeskSample{Kind=k,Idle=idle,Fullscreen=full},now,new DateTime(2026,12,17,hour,0,0));
        }
        void VerifyDay(string path){
            // Replay the public timer inputs on an unshown instance with temporary
            // preferences. No real activity, system clock, conversation or desktop is used.
            dayPath=Path.Combine(path,"companion.txt");
            var sample=ForegroundKind.Other;
            SelectMode(Roam,false);
            if(changing)Commit();transition=0;hintEnd=0;
            dayGreetingUntil=20;
            Replay(sample,10,0);
            Require(dayScene==DayScene.Hello,"morning arrival");
            StepDay(3.21);Require(dayScene==DayScene.None,"welcome completed");
            Replay(ForegroundKind.Code,14,0);
            Require(dayScene==DayScene.None,"ignore brief switch");
            Replay(ForegroundKind.Code,15,0);
            Require(dayScene==DayScene.Code,"enter coding");
            Replay(ForegroundKind.Board,16,0);
            Replay(ForegroundKind.Board,17,0);
            Require(dayScene==DayScene.Board,"enter board");
            Pause();Replay(sample,120,800);
            Require(paused&&!NightActive&&dayScene==DayScene.Board,"respect pause");
            Pause();
            Care("study");
            Require(IsStudying&&studyTimer.IsEnabled&&dayScene==DayScene.None,"study takes priority");
            Replay(ForegroundKind.Code,140,878,23);
            Require(IsStudying&&!IsSleeping&&!dayNap&&day.FocusSeconds==0,"do not interrupt study");
            Care("sleep");
            Replay(ForegroundKind.Code,142,1);
            Replay(ForegroundKind.Other,165,0);
            Require(IsSleeping&&!dayNap&&!studyTimer.IsEnabled,"preserve intentional sleep");
            Care("wake");NightTick(3.41);
            Require(!NightActive&&!fxOwnsPose,"manual wake");
            Replay(sample,277,120);
            Require(dayScene==DayScene.Play,"butterfly");
            StepDay(7.6);
            Require(dayScene==DayScene.QuietIdle,"idle after play");
            Replay(sample,885,600);
            Require(dayNap&&IsSleeping,"auto sleep");
            Replay(sample,890,0);
            Require(dayNap,"avoid instant wake");
            Replay(sample,894,2);
            Require(!dayNap&&NightActive&&!IsSleeping,"auto wake");
            NightTick(3.4);
            Require(!NightActive,"woken");
            Replay(sample,900,1,23);
            Require(dayScene==DayScene.Yawn,"one evening nudge");
            StepDay(4.61);Replay(sample,955,0,23);
            Require(dayScene==DayScene.None,"no repeated late prompts");
            day.ResetWork();
            for(int t=0;t<=2700;t++)Replay(t<800?ForegroundKind.Code:ForegroundKind.Board,960+t,0);
            Require(dayScene==DayScene.Stretch&&day.FocusSeconds==0,"break at 45 minutes");
            StepDay(6.3);Require(dayScene==DayScene.Board,"return from stretch");
            Replay(ForegroundKind.Game,3670,0);
            Require(day.Conceal,"windowed game");
            Replay(sample,3671,0);Replay(sample,3672,0);
            Require(!day.Conceal,"leave game");
            Replay(sample,3673,0,18,true);
            Require(day.Conceal,"fullscreen");
            ToggleDay(DayOption.On);
            Require(!dayTimer.IsEnabled&&!day.Enabled&&!day.TrackIdle&&!day.TrackScreen&&!day.TrackWork,"stop all sensors");
            var saved=new DayPlan();saved.Read(dayPath);
            Require(!saved.Enabled,"main switch persisted");
            ToggleDay(DayOption.On);dayTimer.Stop();
            SelectMode(Rest,false);
            Replay(ForegroundKind.Board,5000,600,23);
            Require(!dayNap&&dayScene==DayScene.None,"manual rest");
            if(changing)Commit();transition=0;
            int count=0;
            foreach(bool big in new[]{true,false}){
                pref.Large=big;journey.Select(big,true);
                foreach(int scale in new[]{60,100,180}){
                    pref.Zoom=scale;Place(new Point(700,740),new Rect(0,0,1600,900));
                    int w=(int)layout.W,h=(int)layout.Height;
                    var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
                    byte[] pix=new byte[w*h*4];
                    var v=new DrawingVisual();
                    foreach(var scene in new[]{DayScene.Hello,DayScene.Code,DayScene.Board,DayScene.Stretch,DayScene.Play,DayScene.Yawn}){
                        PreviewDay(scene);
                        Require(DayVisible&&dayScene==scene&&dayPreview,"preview "+scene);
                        for(int f=0;f<12;f++){
                            dayElapsed=dayDuration*(f+.3)/12;
                            using(var dc=v.RenderOpen()){Paint(dc);}
                            b.Clear();b.Render(v);b.CopyPixels(pix,w*4,0);
                            int nonzero=0;
                            for(int i=3;i<pix.Length;i+=4)if(pix[i]>65){
                                int x=(i/4)%w,y=(i/4)/w;
                                Require(x>0&&x<w-1&&y>0&&y<h-1,"clip "+scale+" "+scene+" "+f);
                                nonzero++;
                            }
                            Require(nonzero>800,"empty scene");
                            if(DayTyping&&f==6){
                                var point=Anchor+new Vector(0,-StepHeight*(big?.576:.64));
                                Require(HitHead(point),"typing face");
                            }
                            count++;
                        }
                        StepDay(dayDuration);
                        Require(!dayPreview&&mode==Rest,"preview preserves mode");
                    }
                }
            }
            EndDayScene();File.Delete(dayPath);
            Console.WriteLine("Daytime priority, timers, manual/automatic sleep, settings, head hits and {0} frames passed.",count);
        }

    }
}
