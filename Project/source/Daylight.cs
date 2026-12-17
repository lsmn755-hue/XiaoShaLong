using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace TwinDragon {
    sealed partial class Companion {
        readonly DayPlan day=new DayPlan();
        readonly DispatcherTimer dayTimer=new DispatcherTimer(DispatcherPriority.Background);
        string dayPath="";
        bool dayNap,dayHidden,dayPreview,dayBend;
        double dayTypeOffset;
        bool DaySitting {get{return DayTyping&&(!dayBend||dayElapsed>=.32||journey.Moving);}}
        double dayReturnAfter,dayAllowHide,dayAllowNext,dayElapsed,dayDuration,dayGreetingUntil;
        double codeLineAfter,boardLineAfter;
        DayScene dayScene;
        // A manual interaction owns the visible pose. A work scene never edits
        // the saved action, walking phase, pose stack or position.
        bool DayFree { get{return !closed&&!menu&&!down&&!LiftActive&&!FXFlying&&!journey.Moving
            &&!clickDelay.IsEnabled&&WindowState==WindowState.Normal&&!paused&&acting<0
            &&!fxWaiting&&fxMoment==""&&!IsStudying&&(desk==null||!desk.IsActive);} }
        bool DayTyping {get{return dayScene==DayScene.Board||dayScene==DayScene.Code;}}
        bool DayVisible {get{return dayScene!=DayScene.None && !NightActive && !fxOwnsPose && acting<0;}}
        bool DayGesture {get{return dayScene!=DayScene.None&&dayDuration>0;}}
        bool DayOccupied {get{return dayHidden||dayScene!=DayScene.None||dayNap;}}
        void BeginDay(){
            dayAllowNext=0;
            dayTimer.Interval=TimeSpan.FromSeconds(1);
            dayTimer.Tick+=delegate{CheckDay();};
            if(day.Enabled){
                dayGreetingUntil=day.Has(DayOption.Greeting)&&mode==Roam?Now+6:0;
                dayTimer.Start();
                CheckDay();
            }
            if(!dayHidden&&dayScene==DayScene.None)Tip("点头部摸摸 · 双击变身 · 中键聊天",4.2);
        }
        void CheckDay(){
            if(closed||tucked||closetOpen||apiOpen||importing||ViewingOptions||!day.Enabled)return;
            var s=DeskSense.Read(day.TrackWork||day.TrackScreen,day.TrackScreen,day.TrackIdle);
            ConsiderDay(s,Now,DateTime.Now);
        }
        void ConsiderDay(DeskSample sample,double now,DateTime local){
            bool free=DayFree;
            bool automatic=mode==Roam&&!NightActive&&free&&!dayPreview;
            bool offer=free&&!DayGesture&&now>=hintEnd&&now>=dayAllowNext;
            if(dayNap){
                // Let a pat or a drag land before deciding that the user has returned.
                if(sample.Idle>=0&&sample.Idle<30&&dayReturnAfter==0)dayReturnAfter=now+2;
                if(sample.Idle>=30)dayReturnAfter=0;
                offer=!down&&!paused&&!menu&&!LiftActive&&!journey.Moving&&acting<0&&WindowState==WindowState.Normal&&dayReturnAfter>0&&now>=dayReturnAfter;
            }
            var cue=day.Poll(sample,now,local,automatic,offer,dayNap);
            if(day.Conceal&&now>=dayAllowHide){
                if(!dayHidden&&!menu&&!down&&!LiftActive&&WindowState==WindowState.Normal&&IsVisible){
                    dayHidden=true;
                    EndDayScene();
                    Hide();StopFrames();RefreshDesktop();
                }
                return;
            }
            if(dayHidden)RevealDay();
            if(day.Conceal)return;
            if(cue==DayScene.Wake){EndDayNap();return;}
            if(!automatic)return;
            if(dayGreetingUntil>now&&offer&&cue==DayScene.None){
                dayGreetingUntil=0;
                BeginDayScene(DayScene.Hello,false,local.Hour);return;
            }
            if(cue==DayScene.Nap){
                EndDayScene();React("sleep");dayNap=true;dayReturnAfter=0;
                if(desk!=null)desk.RefreshStudy();
                return;
            }
            if(cue!=DayScene.None){
                BeginDayScene(cue,false,local.Hour);return;
            }
            if(!DayGesture&&now>=dayAllowNext&&dayScene!=day.Background&&(!changing&&transition==0)){
                BeginDayScene(day.Background,false,local.Hour);
            }
        }
        void RevealDay(){
            if(!dayHidden||closed)return;
            dayHidden=false;if(!tucked){Show();last=Now;Frames();}RefreshDesktop();
        }
        void EndDayNap(){
            if(!dayNap)return;
            dayNap=false;
            if(IsSleeping){React("wake");if(desk!=null)desk.RefreshStudy();}
        }
        void EndDayScene(){
            dayScene=DayScene.None;dayElapsed=dayDuration=0;dayPreview=false;
            figure.InvalidateVisual();
        }
        void DayInterruption(){
            dayGreetingUntil=0;
            if(dayScene!=DayScene.None)EndDayScene();
            dayAllowNext=Now+1.25;
        }
        static string DayHello(int hour,bool big){
            if(hour<5)return big?"夜深了，记得早点休息。":"还没睡呀？我小声点。";
            if(hour<11)return big?"早安。今天也一起加油。":"早呀！小龙来报到啦。";
            if(hour<14)return "中午好，吃过饭了吗？";
            if(hour<18)return big?"下午好，今天忙些什么？":"下午好！我带了点星光。";
            if(hour<23)return big?"晚上好，我来陪你了。":"晚上好呀，今天过得怎么样？";
            return "夜深啦，别忙得太晚哦。";
        }
        void BeginDayScene(DayScene scene,bool preview,int hour){
            if(scene==DayScene.None){
                if(DayTyping&&act==Act.Idle&&mode==Roam&&!changing){
                    act=Act.Type;phaseTime=dayElapsed+dayTypeOffset;
                    Begin(Act.Idle,1,Math.Max(4,runFor));
                }
                EndDayScene();return;
            }
            // Keep the typing phase when switching between the two editors.
            dayBend=!DayTyping&&act!=Act.Type&&HalfFade>0;
            dayTypeOffset=DayTyping?dayTypeOffset+dayElapsed:act==Act.Type?phaseTime:0;
            dayScene=scene;dayPreview=preview;dayElapsed=dayDuration=0;
            if(!preview&&mode==Roam&&act!=Act.Idle&&!changing){act=Act.Idle;phaseTime=0;runFor=4;transition=0;}
            double now=Now;
            string line="";
            switch(scene){
                case DayScene.Code:
                    if(preview||now>=codeLineAfter){
                        line=BigForm?"你写代码，我在旁边陪你。":"开工啦！我也敲两行。";
                        if(!preview)codeLineAfter=now+600;
                    }break;
                case DayScene.Board:
                    if(preview||now>=boardLineAfter){
                        line=BigForm?"画板时间，眼镜戴好了。":"今天要点亮哪颗灯呀？";
                        if(!preview)boardLineAfter=now+600;
                    }break;
                case DayScene.Hello:dayDuration=3.2;line=DayHello(hour,BigForm);break;
                case DayScene.Play:dayDuration=7.5;if(preview)line="嘘，蝴蝶落下来了…";break;
                case DayScene.Yawn:dayDuration=4.6;line=BigForm?"夜深了，收个尾就睡吧。":"哈啊…一起早点睡嘛。";break;
                case DayScene.Stretch:dayDuration=6.2;
                    line=preview?"来，和我伸个懒腰。":"专注 45 分钟啦，起来走走吧。";break;
            }
            if(preview&&DayTyping)dayDuration=9;
            if(line!=""&&(preview||now>=hintEnd))Tip(line,scene==DayScene.Stretch?6:3.6);
            Frames();figure.InvalidateVisual();
        }
        bool StepDay(double dt){
            if(!DayVisible)return false;
            dayElapsed+=dt;restTime+=dt;
            if(dayScene==DayScene.QuietIdle)Look(dt);
            if(dayDuration>0&&dayElapsed>=dayDuration){
                EndDayScene();
                if(!paused&&mode==Roam&&!changing&&day.Enabled&&day.Background!=DayScene.None)
                    BeginDayScene(day.Background,false,DateTime.Now.Hour);
            }
            return true;
        }

        void PreviewDay(DayScene scene){
            if(paused||NightActive||IsStudying||fxWaiting||fxMoment!=""){
                Tip(paused?"先取消暂停再预览":NightActive?"叫醒我后就能预览啦":"等这次互动结束再试吧。",3);
                return;
            }
            StopAct();if(FXFlying)EndFling();
            if(changing)Commit();
            transition=0;dayGreetingUntil=0;
            BeginDayScene(scene,true,DateTime.Now.Hour);
        }
        void ToggleDay(DayOption option){
            day.Flags^=option;
            day.ResetObservation();dayGreetingUntil=0;
            if(!day.Enabled||!day.Has(DayOption.Breaks))day.ResetWork();
            if(!day.Enabled||!day.Has(DayOption.Away))EndDayNap();
            if(!day.Enabled||!day.TrackScreen)RevealDay();
            EndDayScene();hintEnd=0;
            if(day.Enabled)dayTimer.Start();else dayTimer.Stop();
            if(option==DayOption.On)Tip(day.Enabled?"主动陪伴已开启":"已关闭主动陪伴",2);
            if(dayPath==""||!day.Write(dayPath))Tip("设置仅在本次运行生效",3);
        }
        MenuItem DayCheck(string label,DayOption flag){
            var item=Entry(label,delegate{ToggleDay(flag);},day.Has(flag));
            item.IsEnabled=flag==DayOption.On||day.Enabled;
            return item;
        }
        string DayLabel(){
            if(!day.Enabled)return "已关闭 · 可手动预览动作";
            if(dayNap)return "打盹中 · 回来我会醒";
            if(NightActive)return "晚安中 · 等你叫醒";
            if(IsStudying)return "手动学习计时中";
            if(paused)return "暂停中";
            if(mode!=Roam)return "选择“自动活动”后陪伴";
            string v=dayPreview?"预览中":dayScene==DayScene.Code?"陪你写代码":dayScene==DayScene.Board?"陪你画板":"自动活动中";
            if(day.Has(DayOption.Breaks))v+="  ·  专注 "+(int)(day.FocusSeconds/60)+" / 45 分钟";
            return v;
        }
        void DayMenu(ContextMenu menuBox){
            var group=new MenuItem{Header="主动陪伴",Padding=new Thickness(6,5,13,5)};
            var items=group.Items;
            items.Add(new MenuItem{Header=DayLabel(),IsEnabled=false,Foreground=plum});
            items.Add(DayCheck("启用主动陪伴",DayOption.On));
            var demos=new MenuItem{Header="预览动作",Padding=new Thickness(6,5,13,5)};
            demos.Items.Add(Entry("挥手问好",delegate{PreviewDay(DayScene.Hello);}));
            demos.Items.Add(Entry("VS Code · 陪你写代码",delegate{PreviewDay(DayScene.Code);}));
            demos.Items.Add(Entry("嘉立创 EDA · 陪你画板",delegate{PreviewDay(DayScene.Board);}));
            demos.Items.Add(Entry("休息时伸懒腰",delegate{PreviewDay(DayScene.Stretch);}));
            demos.Items.Add(Entry("逗蝴蝶",delegate{PreviewDay(DayScene.Play);}));
            demos.Items.Add(Entry("打哈欠",delegate{PreviewDay(DayScene.Yawn);}));
            items.Add(demos);items.Add(new Separator());
            items.Add(DayCheck("启动时问好",DayOption.Greeting));
            items.Add(DayCheck("跟随 VS Code 和嘉立创 EDA",DayOption.Apps));
            items.Add(DayCheck("编程、画板 45 分钟提醒休息",DayOption.Breaks));
            items.Add(DayCheck("游戏或全屏时隐藏",DayOption.Fullscreen));
            items.Add(DayCheck("空闲 2 分钟玩耍，10 分钟打盹",DayOption.Away));
            items.Add(DayCheck("23 点后提醒早睡",DayOption.Late));
            menuBox.Items.Add(group);
        }
    }
}
