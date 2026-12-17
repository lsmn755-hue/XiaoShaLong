using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Controls.Primitives;
using Forms=System.Windows.Forms;

[assembly: AssemblyTitle("小傻龙")]
[assembly: AssemblyProduct("小傻龙")]
[assembly: AssemblyCompany("小傻龙桌宠")]
[assembly: AssemblyFileVersion("4.0.0.0")]
[assembly: AssemblyInformationalVersion("4.0.0")]
[assembly: AssemblyDescription("单击头部摸头，双击变身，中键聊天，按 W 打开衣橱")]
[assembly: AssemblyVersion("4.0.0.0")]
namespace TwinDragon {
    sealed class Preferences {
        internal bool Large,Top=true,Effects=true,Placed;
        internal int Zoom=100, Mode;
        internal double X,Y;
        internal const string Name="小傻龙动画.ini";
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        internal static int ClampZoom(int scale){return Math.Min(180,Math.Max(60,scale));}
        internal static Preferences Load(string file) {
            var p=new Preferences();
            try{
                if(!File.Exists(file)||new FileInfo(file).Length>4096)return p;
                var v=File.ReadAllLines(file);
                if(v.Length!=8||v[0]!="TwinDragon/Motion/2"||(v[1]!="normal"&&v[1]!="chibi")
                   ||(v[3]!="0"&&v[3]!="1")||(v[4]!="0"&&v[4]!="1"))return p;
                p.Mode=Math.Min(4,Math.Max(0,int.Parse(v[7],Inv)));
                p.Large=v[1]=="normal"; p.Zoom=ClampZoom(int.Parse(v[2],Inv));
                p.Top=v[3]!="0";p.Effects=v[4]!="0";
                p.X=double.Parse(v[5],Inv);p.Y=double.Parse(v[6],Inv);
                p.Placed=Math.Abs(p.X)<1000000 && Math.Abs(p.Y)<1000000;
                if(!p.Placed)p.X=p.Y=0;
                return p;
            }catch{return new Preferences();}
        }
        internal bool Write(string file) {
            try{
                // Never overwrite a different application's file.
                if(File.Exists(file)){
                    if(new FileInfo(file).Length>4096)return false;
                    using(var s=File.OpenText(file))if(s.ReadLine()!="TwinDragon/Motion/2")return false;
                }
                string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{
                    File.WriteAllLines(tmp,new[]{"TwinDragon/Motion/2",Large?"normal":"chibi",Zoom.ToString(Inv),
                        Top?"1":"0",Effects?"1":"0",X.ToString("R",Inv),Y.ToString("R",Inv),Mode.ToString(Inv)});
                    if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
                }finally{if(File.Exists(tmp))File.Delete(tmp);}
                return true;
            }catch{return false;}
        }
    }
    sealed class Layout {
        internal readonly double H,W,Height,Center,Base;
        internal Layout(int zoom,Rect area) {
            H=Math.Floor(Math.Min(312*Preferences.ClampZoom(zoom)/100.0,Math.Min((area.Height-70),(area.Width-24)/1.16)));
            H=Math.Max(72,H);
            W=2*Math.Ceiling(Math.Max(92,H*0.562));
            Height=H+68; Center=W/2; Base=Height-10;
        }
        internal Rect Position(double x,double y,Rect screen) {
            double xx=Math.Max(screen.Left,Math.Min(screen.Right-W,x-Center));
            double yy=Math.Max(screen.Top,Math.Min(screen.Bottom-Height,y-Base));
            return new Rect(Math.Round(xx),Math.Round(yy),W,Height);
        }
    }
    sealed partial class Companion : Window {
        sealed class Figure : FrameworkElement {
            internal Companion host;
            protected override void OnRender(DrawingContext dc) {
                base.OnRender(dc); host.Paint(dc);
            }
        }
        readonly Figure figure=new Figure();
        readonly Preferences pref;
        readonly Journey journey;
        readonly Stage stage;
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly DispatcherTimer persist=new DispatcherTimer();
        readonly string file;
        readonly EventWaitHandle wake;
        readonly DispatcherTimer listener=new DispatcherTimer();
        Layout layout;
        Point press,initialFeet;
        double last,hintStart,hintEnd,dpiX=1,dpiY=1;
        string caption="";
        bool bound,down,dragged,menu,closed,secondTap;
        double Now { get {return clock.Elapsed.TotalSeconds;} }
        Point Anchor {get{return new Point(Left+layout.Center,Top+layout.Base);}}
        internal Companion(EventWaitHandle channel,string directory){
            file=Path.Combine(directory,Preferences.Name);wake=channel;
            pref=Preferences.Load(file);
            stage=new Stage();journey=new Journey(pref.Large);
            Title="小傻龙 · 桌面伙伴";
            WindowStyle=WindowStyle.None; AllowsTransparency=true;
            Background=Brushes.Transparent; ResizeMode=ResizeMode.NoResize;
            ShowActivated=false; ShowInTaskbar=true;Topmost=pref.Top;
            WindowStartupLocation=WindowStartupLocation.Manual;
            UseLayoutRounding=true;figure.host=this;Content=figure;
            RenderOptions.SetBitmapScalingMode(figure,BitmapScalingMode.HighQuality);
            Cursor=Cursors.Hand;
            var screen=SystemParameters.WorkArea;
            Point seed=new Point(screen.Right-158,screen.Bottom-32);
            Place(seed,screen);
            SourceInitialized+=delegate{
                var tr=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
                dpiX=tr.M11; dpiY=tr.M22;
                if(pref.Placed)Place(new Point(pref.X,pref.Y));else Home();
                Prime();
            };
            persist.Interval=TimeSpan.FromMilliseconds(360);
            persist.Tick+=delegate{persist.Stop();Save();};
            listener.Interval=TimeSpan.FromMilliseconds(450);
            listener.Tick+=delegate{if(wake!=null && wake.WaitOne(0))BringBack();};
            bool started=false;
            Loaded+=delegate{
                if(started)return;
                started=true;
                if(wake!=null)listener.Start();EnableCare();LoadWardrobe();
                BeginDesktop();BeginDay();
                if(FirstVisit)Queue();
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=Displays;
            };
            StateChanged+=delegate{if(WindowState==WindowState.Normal && layout!=null && IsLoaded){Place(Anchor);Frames();}};
            Closed+=delegate{
                closed=true;
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=Displays;
                dayTimer.Stop();StopDesktop();StopCare();persist.Stop();listener.Stop();StopFrames();Save();
            };
            Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){
                if(desk!=null&&desk.HasPendingInput&&MessageBox.Show("聊天里有未发送的文字或正在等待的回复，退出会中断它们。仍要退出吗？",
                    "退出小傻龙",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)e.Cancel=true;
            };
            MouseLeftButtonDown+=Press;
            MouseMove+=Drag;
            MouseDown+=delegate(object sender,MouseButtonEventArgs e){if(e.ChangedButton==MouseButton.Middle&&!menu&&!down){OpenDesk(false);e.Handled=true;}};
            MouseLeftButtonUp+=Release;
            LostMouseCapture+=delegate{if(down){
                down=false;dragged=false;FinishLift(true);Queue();last=Now;
            }};
            MouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e){
                if(!down&&!menu)Popup(); e.Handled=true;};
            MouseWheel+=delegate(object sender,MouseWheelEventArgs e){
                if(!menu&&!down)Zoom(pref.Zoom+10*Math.Sign(e.Delta)); e.Handled=true;};
            // Only the transparent actor has shortcut-only input. The separate
            // chat and memory windows keep their normal IME and text behavior.
            InputMethod.SetIsInputMethodEnabled(this,false);
            PreviewTextInput+=delegate(object sender,TextCompositionEventArgs e){
                if(menu||down||closetOpen||closed||Keyboard.Modifiers.HasFlag(ModifierKeys.Control))return;
                // Text-only input sources may send a character without a W key.
                if(String.Equals(e.Text,"w",StringComparison.OrdinalIgnoreCase)){
                    e.Handled=true;QueueWardrobe();
                }
            };
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(menu||down||e.IsRepeat||closetOpen)return;
                switch(e.Key==Key.ImeProcessed?e.ImeProcessedKey:e.Key){
                    case Key.Enter:case Key.C: OpenDesk(false);break;
                    case Key.W: QueueWardrobe();break;
                    case Key.M: OpenDesk(true);break;
                    case Key.Left: SelectMode(West,true);break;
                    case Key.Right: SelectMode(East,true);break;
                    case Key.Down: SelectMode(Rest,true);break;
                    case Key.Up: SelectMode(Roam,true);break;
                    case Key.T: SelectMode(Work,true);break;
                    case Key.P: Pause();break;
                    case Key.Space: Toggle();break;
                    case Key.Home: Home();Queue();break;
                    case Key.F1: ShowGuide();break;
                    case Key.F2: OpenCenter();break;
                    case Key.Escape: if(tray!=null)SetHidden(true);else Close();break;
                    case Key.Apps: Popup();break;
                    default:return;
                }
                e.Handled=true;
            };
        }
        void Displays(object sender,EventArgs a) {
            if(closed||Dispatcher.HasShutdownStarted)return;
            Dispatcher.BeginInvoke((Action)delegate{if(!closed&&WindowState==WindowState.Normal)Place(Anchor);});
        }
        void Queue(){persist.Stop();persist.Start();RefreshDesktop();}
        void Save(){
            if(WindowState==WindowState.Normal){
                Point a=Anchor;pref.X=a.X;pref.Y=a.Y;pref.Placed=true;
            }
            if(!pref.Write(file)&&!closed)Tip("当前文件夹只读，本次设置临时生效",3.0);
        }
        void Place(Point a){
            var s=Forms.Screen.FromPoint(new System.Drawing.Point((int)Math.Round(a.X*dpiX),(int)Math.Round(a.Y*dpiY))).WorkingArea;
            Place(a,new Rect(s.Left/dpiX,s.Top/dpiY,s.Width/dpiX,s.Height/dpiY));
        }
        void Place(Point a,Rect work){
            workArea=work;subpixel=0;
            layout=new Layout(pref.Zoom,work);
            var r=layout.Position(a.X,a.Y,work);
            Width=r.Width;Height=r.Height;Left=r.Left;Top=r.Top;
            figure.InvalidateVisual();
        }
        void Home(){
            CancelFX();
            var w=SystemParameters.WorkArea;
            var l=new Layout(pref.Zoom,w);
            Place(new Point(w.Right-l.Center-22,w.Bottom-27),w);
        }
        void BringBack(){
            if(apiOpen||closetOpen||importing){
                foreach(Window win in OwnedWindows)if(win.IsVisible)win.Activate();
                if(panel!=null)foreach(Window win in panel.OwnedWindows)if(win.IsVisible)win.Activate();
                return;
            }
            SetHidden(false);
            var area=SystemParameters.WorkArea;
            var target=new Layout(pref.Zoom,area);
            Place(new Point(area.Right-target.Center-22,area.Bottom-27),area);
            Activate();Tip("已回到右下角 · F2 控制中心",3);Queue();
        }
        Point Pointer(MouseEventArgs e){
            Point p=PointToScreen(e.GetPosition(this));
            return new Point(p.X/dpiX,p.Y/dpiY);
        }
        void Press(object sender,MouseButtonEventArgs e){
            if(menu||down)return;
            if(dayNap)dayReturnAfter=Now+9;
            initialFeet=Anchor;press=Pointer(e);dragged=false;
            pressedHead=HitHead(press);
            secondTap=NextTap(press);
            down=figure.CaptureMouse();
            if(down){FinishLift(true);pressedAt=Now;FXPress();Frames();}
            e.Handled=true;
        }
        internal static bool IsDrag(Vector v){return Math.Abs(v.X)>=4 || Math.Abs(v.Y)>=4;}
        void Drag(object sender,MouseEventArgs e){
            if(!down)return;
            Point point=Pointer(e);
            Vector v=point-press;
            if(!dragged&&!IsDrag(v))return;
            double now=Now;
            if(!dragged){dragged=true;StartLift(press,now);}
            TrackLift(point,now);
            Place(initialFeet+v);SampleDrag(point.X,now);
        }
        void Release(object sender,MouseButtonEventArgs e){
            if(!down)return;
            Drag(sender,e);down=false;figure.ReleaseMouseCapture();e.Handled=true;
            FXRelease(dragged);
            if(dragged){FinishLift(false);Queue();}else CareClick(secondTap);dragged=false;last=Now;
        }
        void Zoom(int level){
            clickDelay.Stop();
            Point a=Anchor;pref.Zoom=Preferences.ClampZoom(level);
            Place(a);Tip("大小  "+pref.Zoom+"%",1.12);Queue();
        }
        void Frames(){
            if(bound||closed||dayHidden||tucked)return;bound=true;last=Now;CompositionTarget.Rendering+=Tick;
        }
        void StopFrames(){if(bound){CompositionTarget.Rendering-=Tick;bound=false;}}
        void Tip(string s,double seconds) {
            caption=s;hintStart=Now;hintEnd=hintStart+seconds;Frames();
        }
        void Paint(DrawingContext dc){
            if(layout==null)return;
            double u=journey.Phase,h=layout.H,x=layout.Center,b=layout.Base;
            if(LiftActive){PaintLift(dc,x,b,h,u);return;}
            if(acting>=0&&!journey.Moving)PaintAct(dc,x,b);
            else if(DayVisible)DrawDay(dc,x,b,h,u);
            else {if(!PaintNight(dc,x,b,h,u))PaintActor(dc,x,b,h,u);FXPaint(dc,x,b,h,u);}
            double now=Now;
            PaintShimmer(dc,x,b,h,u,now);
            if(now<hintEnd && !journey.Moving){
                double opacity=Stage.Smooth((now-hintStart)/0.14)*Stage.Smooth((hintEnd-now)/0.24);
                bool typing=DayVisible?DaySitting:act==Act.Type;
                Stage.Hint(dc,caption,x,Math.Max(20,b-h*(u>0.5?1:Stage.Ratio)*(acting<0&&NightActive?NightHeight(u>.5):acting<0&&typing?(u>.5?.73:.84):1)-(acting>=0?39:25)),opacity,
                    Math.Min(1,(layout.W-8)/Math.Max(172,caption.Length*13+44)));
            }
        }
        void Toggle(){Switch(!journey.Large);}
        void Switch(bool normal){
            clickDelay.Stop();
            if(pref.Large!=normal && act==Act.Walk){
                double f=Player.Period(normal)/Player.Period(pref.Large);
                phaseTime*=f;runFor*=f;
            }
            if(changing && next==Act.Walk && normal!=pref.Large)nextSpan*=Player.Period(normal)/Player.Period(pref.Large);
            pref.Large=normal;hintEnd=0;
            journey.Select(normal,!pref.Effects||!SystemParameters.ClientAreaAnimation);
            figure.InvalidateVisual();Frames();Queue();
        }
        static MenuItem Entry(string text,Action a,bool current=false){
            var m=new MenuItem{Header=text,IsChecked=current,Padding=new Thickness(6,5,13,5)};
            m.Click+=delegate{a();};return m;
        }
        void Popup() {
            var m=new ContextMenu {FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14,Padding=new Thickness(6),
                Background=Stage.Ink("#FFFDFF"),Foreground=Stage.Ink("#36294E"),BorderBrush=Stage.Ink("#C9BDE6")};
            clickDelay.Stop();CareMenu(m);
            m.Items.Add(Entry("Q 版",delegate{Switch(false);},!pref.Large));
            m.Items.Add(Entry("正常版",delegate{Switch(true);},pref.Large));
            m.Items.Add(new Separator());
            m.Items.Add(Entry("自动活动　↑",delegate{SelectMode(Roam,true);},mode==Roam));
            m.Items.Add(Entry("原地待机　↓",delegate{SelectMode(Rest,true);},mode==Rest));
            m.Items.Add(Entry("向左走　　←",delegate{SelectMode(West,true);},mode==West));
            m.Items.Add(Entry("向右走　　→",delegate{SelectMode(East,true);},mode==East));
            m.Items.Add(Entry("敲键盘　　T",delegate{SelectMode(Work,true);},mode==Work));
            m.Items.Add(Entry(paused?"继续　　　P":"暂停　　　P",Pause));
            m.Items.Add(new Separator());
            var size=new MenuItem {Header="大小  "+pref.Zoom+"%",Padding=new Thickness(6,5,13,5)};
            foreach(int n in new int[]{60,80,100,120,150,180}){
                int k=n; size.Items.Add(Entry(k+"%",delegate{Zoom(k);},pref.Zoom==k));
            }
            m.Items.Add(size);
            m.Items.Add(Entry("变身星光",delegate{pref.Effects=!pref.Effects;Switch(pref.Large);},pref.Effects));
            m.Items.Add(Entry("保持置顶",delegate{Topmost=pref.Top=!pref.Top;Queue();},pref.Top));
            m.Items.Add(Entry("回到右下角",delegate{Home();Queue();}));
            m.Items.Add(new Separator());
            if(tray!=null)m.Items.Add(Entry("隐藏到托盘　Esc",delegate{SetHidden(true);}));
            m.Items.Add(Entry("退出小傻龙",Close));
            m.PlacementTarget=figure;m.Placement=PlacementMode.MousePoint;
            m.Closed+=delegate{menu=false;last=Now;Frames();RefreshDesktop();};menu=true;m.IsOpen=true;
        }
    }
}
