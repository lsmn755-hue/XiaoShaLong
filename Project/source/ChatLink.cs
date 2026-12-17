using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
namespace TwinDragon {
    sealed partial class Companion {
        ChatDesk desk;
        Notebook journal;
        readonly DispatcherTimer chatter=new DispatcherTimer();
        readonly DispatcherTimer clickDelay=new DispatcherTimer();
        readonly DispatcherTimer studyTimer=new DispatcherTimer();
        DateTime studyEnd;
        int saying;
        bool murmur=true;
        string homeDir="";
        internal bool LocalOnly {get{return route==OfflineRoute;}}
        internal bool Murmur {get{return murmur;} set{murmur=value;KeepOptions();}}
        internal bool BigForm {get{return journey.Large;}}
        readonly string[] phrases={
            "我来守着桌面，你忙吧。","翅膀伸一伸，肩膀也放松一下。","今天有什么好玩的事？",
            "刚才那阵风，把我的呆毛吹歪了。","休息一下，看看窗外吧。","想聊天的话，右键点我就好。"
        };
        bool KeepOptions(){
            string tmp=null;
            try{
                if(String.IsNullOrEmpty(homeDir))return false;
                Directory.CreateDirectory(homeDir);
                string path=Path.Combine(homeDir,"options.txt");
                tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                File.WriteAllLines(tmp,new[]{route==AccountRoute?"chatgpt":"local",murmur?"on":"off",autoAct?"act":"quiet",RouteId});
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                tmp=null;return true;
            }catch{Tip("设置保存失败，请检查写入权限",3);return false;}
            finally{if(tmp!=null)try{File.Delete(tmp);}catch{}}
        }
        void ReadCareSettings(string folder){
            // Use explicit saved choices only, including for a partial upgrade.
            route=OfflineRoute;
            day.Flags=DayOption.All&~DayOption.On;
            homeDir=folder;
            if(!String.IsNullOrEmpty(homeDir)&&!DesktopApp.PriorData(homeDir)){
                KeepOptions();
                day.Write(Path.Combine(homeDir,"companion.txt"));
            }
            try{
                if(!String.IsNullOrEmpty(homeDir)){
                    string fileName=Path.Combine(homeDir,"options.txt");
                    if(File.Exists(fileName)){
                        var data=File.ReadAllLines(fileName);
                        if(data.Length>2)autoAct=data[2]!="quiet";
                        ReadRoute(data);
                        if(data.Length>1)murmur=data[1]!="off";
                    }
                }
            }catch{}
            if(!String.IsNullOrEmpty(homeDir)){
                dayPath=Path.Combine(homeDir,"companion.txt");
                day.Read(dayPath);
            }
        }
        void EnableCare(){
            ReadCareSettings(DesktopApp.PerUser);
            clickDelay.Interval=TimeSpan.FromMilliseconds(System.Windows.Forms.SystemInformation.DoubleClickTime);
            clickDelay.Tick+=delegate{FinishTap();};
            saying=DateTime.Now.Minute%phrases.Length;
            chatter.Interval=TimeSpan.FromSeconds(175);
            chatter.Tick+=delegate{
                if(murmur && !tucked && !ViewingOptions && !apiOpen && !closetOpen && !DayOccupied && acting<0 && mode==Roam && !paused&&!down&&!menu&&!IsStudying&&!NightActive&&act==Act.Idle
                    && !journey.Moving && Now>hintEnd && WindowState==WindowState.Normal && (desk==null||!desk.IsVisible))
                {
                    int n=saying++%phrases.Length;
                    Tip(phrases[n],4.6);
                    if(n==1||n==4)Respond("comfort");
                    else if(n==2)Respond("curious");
                    else if(n==3)Respond("tease");
                }
            };
            chatter.Start();
            studyTimer.Interval=TimeSpan.FromSeconds(1);
            studyTimer.Tick+=delegate{
                if(!IsStudying){studyTimer.Stop();if(desk!=null)desk.RefreshStudy();return;}
                if(DateTime.Now>=studyEnd){
                    studyTimer.Stop();React("wake");Tip("学满 25 分钟啦，休息一下吧。",7);
                }
                if(desk!=null)desk.RefreshStudy();
            };
        }
        internal string ClockLabel{
            get{
                if(!IsStudying||!studyTimer.IsEnabled)return "一起学习";
                var t=studyEnd-DateTime.Now;
                return t.TotalSeconds>0?"结束 "+t.ToString(@"mm\:ss"):"结束学习";
            }
        }
        void StopCare(){
            clickDelay.Stop();chatter.Stop();studyTimer.Stop();
            if(desk!=null)desk.Shut();
        }
        bool pressedHead,pendingHead;
        Point tapPoint;
        double tapTime;
        // Foot-local outlines follow the two baked clips, including the horns
        // and bangs. The desktop window already rejects transparent pixels.
        static Geometry Zone(string path){
            var shape=Geometry.Parse(path);shape.Freeze();return shape;
        }
        static readonly Geometry walkQ=Zone("M-210,674 L-184,796 L-158,862 L-176,968 L-40,990 L118,999 L110,886 Q192,809 153,695 L143,623 L108,589 L57,588 L-31,614 L-153,619Z");
        static readonly Geometry walkN=Zone("M-112,809 L-96,883 L-98,971 L-16,987 L56,1003 L63,941 Q107,877 74,812 L49,764 L18,764 L-20,787 L-109,777Z");
        static readonly Geometry deskQ=Zone("M-156,489 L-145,621 L-160,749 L22,811 L112,832 L246,767 L235,649 Q300,538 179,412 L73,395 L-10,424 L-90,414Z");
        static readonly Geometry deskN=Zone("M-101,493 L-118,565 L-104,691 L31,732 L132,700 L147,595 Q158,521 79,445 L23,454 L-37,475Z");
        bool HitHead(Point screen){
            bool big=journey.Phase>=.5;
            double height=layout.H*(big?1:Stage.Ratio);
            var v=(screen-Anchor)*(1000.0/height);
            v.X-=subpixel*1000.0/height;
            if(acting<0&&NightActive)return HitNight(big,new Point(v.X,v.Y));
            if(DayVisible)return DaySitting?(big?deskN:deskQ).FillContains(new Point(v.X,-v.Y)):Player.Rig(big).OnHead(new Point(v.X,v.Y));
            if(acting>=0||act==Act.Idle){
                if(acting>=0)v.Y+=actJump*1000.0/height;
                return Player.Rig(big).OnHead(new Point(v.X,v.Y));
            }
            if(act==Act.Type)return (big?deskN:deskQ).FillContains(new Point(v.X,-v.Y));
            return (big?walkN:walkQ).FillContains(new Point(direction*v.X,-v.Y));
        }
        bool NextTap(Point at){
            if(!clickDelay.IsEnabled)return false;
            var area=System.Windows.Forms.SystemInformation.DoubleClickSize;
            Vector delta=at-tapPoint;
            bool same=Now-tapTime<=clickDelay.Interval.TotalSeconds &&
                Math.Abs(delta.X)<=Math.Max(6,area.Width/(2*dpiX)) &&
                Math.Abs(delta.Y)<=Math.Max(6,area.Height/(2*dpiY));
            if(same)clickDelay.Stop();else FinishTap();
            return same;
        }
        void FinishTap(){
            if(!clickDelay.IsEnabled)return;
            clickDelay.Stop();
            if(pendingHead&&!closed&&!menu&&!down)Care("pet");
        }
        void CareClick(bool again){
            if(again){Toggle();return;}
            tapPoint=press;tapTime=Now;pendingHead=pressedHead;
            clickDelay.Start();
        }
        void OpenDesk(bool memory){
            clickDelay.Stop();
            if(journal==null)journal=new Notebook(homeDir);
            if(desk==null)desk=new ChatDesk(this,journal);
            desk.Reveal(memory,Anchor,workArea,layout.Center);
        }
        internal string Care(string kind){
            string s;
            if(kind=="study"&&IsStudying)kind="wake";
            if(kind=="sleep"&&IsSleeping)kind="wake";
            if(kind=="study"){studyEnd=DateTime.Now.AddMinutes(25);studyTimer.Start();}
            if(kind=="sleep"||kind=="wake")studyTimer.Stop();
            bool dozing=NightActive;
            React(kind);
            switch(kind){
                case "feed":s=dozing?"唔…饭团留着，醒了再吃…":"饭团收到！给你留一半。";break;
                case "pet":s=dozing?(BigForm?"嗯…再陪我一会儿…":"唔…再摸一下嘛…"):"嘿嘿，别把我的呆毛揉乱啦。";break;
                case "study":s="一起专心 25 分钟，到点我叫你。";break;
                case "sleep":s="晚安，明天见。";break;
                default:s=dozing?"睡醒啦，伸个懒腰～":"好啦，我在这里。";break;
            }
            Tip(s,dozing?2.05:3.3);
            if(desk!=null)desk.RefreshStudy();
            return s;
        }
        internal void Notice(string s){
            s=(s??"").Replace("\r"," ").Replace("\n"," ").Trim();
            if(s.Length>17){
                int n=16;if(Char.IsHighSurrogate(s[n-1]))n--;s=s.Substring(0,n)+"…";
            }
            if(s.Length>0)Tip(s,4.8);
        }
        void CareMenu(ContextMenu menuBox){
            menuBox.Items.Add(Entry("控制中心　F2",delegate{Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(OpenCenter));}));
            menuBox.Items.Add(Entry("和我聊天　Enter",delegate{OpenDesk(false);}));
            menuBox.Items.Add(Entry("打开衣橱　W",OpenWardrobe));
            menuBox.Items.Add(Entry("API 设置…",delegate{ApiSettings(this);}));
            menuBox.Items.Add(Entry("记忆与存档",delegate{OpenDesk(true);}));
            ActorMenu(menuBox);
            var care=new MenuItem {Header="互动",Padding=new Thickness(6,5,13,5)};
            care.Items.Add(Entry("摸摸头",delegate{Care("pet");}));
            care.Items.Add(Entry("喂饭团",delegate{Care("feed");}));
            care.Items.Add(Entry(ClockLabel,delegate{Care("study");}));
            care.Items.Add(Entry(IsSleeping?"叫醒我":"晚安",delegate{Care("sleep");}));
            care.Items.Add(new Separator());
            care.Items.Add(Entry("偶尔碎碎念",delegate{Murmur=!Murmur;},Murmur));
            menuBox.Items.Add(care);
            DayMenu(menuBox);
            menuBox.Items.Add(new Separator());
        }
    }
}
