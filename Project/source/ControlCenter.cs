using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Monitor=System.Windows.Forms.Screen;

namespace TwinDragon {
    internal sealed class PanelState {
        internal bool Big,Top,Effects,Murmur,AutoAct,AutoStart,Day,Hidden,Paused,Tray,Installed;
        internal int Zoom,Mode;
        internal Outfit Dress;
        internal string Version,Connection;
    }

    // All persistent state belongs to Companion. Updating the view never
    // synthesizes a Click, including when it was changed from the tray menu.
    internal sealed class ControlCenter : Window {
        const int W=832,H=536,Side=298,MarginX=28,Wide=W-Side-2*MarginX;
        static readonly Brush Ink=ColorBrush("#302741"),Sub=ColorBrush("#6E647E"),Plum=ColorBrush("#6644AD"),
            Accent=ColorBrush("#704BC4"),Petal=ColorBrush("#F0EAFB"),Page=ColorBrush("#F8F7FC"),
            Divider=ColorBrush("#EAE6F2"),White=Brushes.White,Clear=Brushes.Transparent;
        static readonly string[] Activity={"自动活动","原地待机","敲键盘","向左走","向右走"};
        // All vector artwork uses a 24x24 reference grid.
        const string Chat="M21 11.5A9 8.5 0 0 1 8 19L3 20.5L4.6 16A9 8.5 0 1 1 21 11.5Z M8 10H16 M8 14H13",
            Book="M6 3H19V21H6Q3 21 3 18V6Q3 3 6 3 M19 16H6Q3 16 3 18 M9 3V11L12 9L15 11V3",
            Link="M9 14L15 8 M10 7L12.5 4.5A5 5 0 1 1 19.5 11.5L17 14 M7 10L4.5 12.5A5 5 0 1 0 11.5 19.5L14 17",
            Hanger="M9 7A3 3 0 1 1 13 9L12 9.5V11L21.5 17Q23 19.5 20.5 19.5H3.5Q1 19.5 2.5 17L12 11",
            ZoomMark="M4 10V4H10 M14 4H20V10 M20 14V20H14 M10 20H4V14 M15 9L9 15",
            TopMark="M10 4H20V14L17 13L14 16L14 20L4 10L8 10L11 7Z M9 15L3 21",
            Light="M10 3Q11 12 18 13Q11 14 10 22Q9 14 2 13Q9 12 10 3Z M18 2V8 M15 5H21",
            Home="M20 17V5Q20 3 18 3H5Q3 3 3 5V18Q3 20 5 20H17 M10 10L20 20 M20 13V20H13",
            HideMark="M4.5 8Q2 10 1.5 12Q7 21 16 18 M8 6Q17 3 22 12L19 16 M9 9Q7 15 14 15 M3 3L21 21",
            ShowMark="M1.5 12Q12 -3 22.5 12Q12 27 1.5 12Z M15 12A3 3 0 1 1 9 12A3 3 0 1 1 15 12",
            PauseMark="M6 5H9V19H6Z M15 5H18V19H15Z",
            ResumeMark="M7 4L19 12L7 20Z",ExitMark="M8 4A9 9 0 1 0 16 4 M12 2V11",
            Folder="M2 7V5Q2 4 4 4H10L13 7H20Q22 7 22 9V18Q22 20 20 20H4Q2 20 2 18Z M2 10H22",
            ImportMark="M12 3V15 M6 9L12 15L18 9 M3 14V18Q3 21 6 21H18Q21 21 21 18V14",
            Heart="M12 21L4 13C-3 4 8 0 12 7C16 0 27 4 20 13Z",
            Smile="M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M8 14Q12 19 16 14 M9 9V10 M15 9V10",
            Startup="M3 14A9 9 0 1 1 21 14 M12 18V7L7 12 M12 7L17 12 M5 21H19",
            Shield="M12 2L21 6L20 13Q18 19 12 22Q6 19 4 13L3 6Z M8 11L11 14L16 9";
        readonly Action<string,int> dispatch;
        readonly Canvas sheet=Area(W,H,Page);
        readonly Canvas[] pages=new Canvas[3];
        readonly Button[] tabs=new Button[3],forms=new Button[2],modes=new Button[5];
        readonly TextBlock[] tabNames=new TextBlock[3];
        readonly Border[] underlines=new Border[3];
        readonly Image portrait=new Image{Width=304,Height=304,Stretch=Stretch.Uniform,IsHitTestVisible=false};
        readonly TextBlock modeNote=Text("",13,White),dress=Text("",14,White,true),
            version=Text("",12,Plum,true),channel=Text("",12,ColorBrush("#F1E8FF")),
            zoom=Text("",15,Ink,true),startupHint=Text("",12.5,Sub),device=Text("",13,Sub);
        readonly CheckBox[] settings=new CheckBox[6];
        Button hide,pause,minus,plus;
        PanelState data;
        int page;
        int shownPortrait=-1;

        static SolidColorBrush ColorBrush(string hex){
            var c=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));c.Freeze();return c;
        }
        static LinearGradientBrush Blend(string a,string b,double angle){
            var g=new LinearGradientBrush(ColorBrush(a).Color,ColorBrush(b).Color,angle);g.Freeze();return g;
        }
        static Canvas Area(double w,double h,Brush b=null){return new Canvas{Width=w,Height=h,Background=b};}
        static Border Card(double w,double h,double r,Brush b,Brush edge=null){
            return new Border{Width=w,Height=h,CornerRadius=new CornerRadius(r),Background=b,BorderBrush=edge,
                BorderThickness=new Thickness(edge==null?0:1)};
        }
        static TextBlock Text(string text,double size,Brush fg,bool strong=false){
            return new TextBlock{Text=text,Foreground=fg,FontSize=size,TextTrimming=TextTrimming.CharacterEllipsis,
                FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
        }
        static void Put(Canvas box,FrameworkElement el,double x,double y){
            Canvas.SetLeft(el,x);Canvas.SetTop(el,y);box.Children.Add(el);
        }
        static void Center(Canvas box,FrameworkElement el,double x,double y,double w,double h){
            el.HorizontalAlignment=HorizontalAlignment.Center;
            el.VerticalAlignment=VerticalAlignment.Center;
            Put(box,new Border{Child=el,Width=w,Height=h},x,y);
        }
        static FrameworkElement Glyph(string path,Brush fg,double size){
            var v=Area(24,24);
            var icon=new Path{Data=Geometry.Parse(path),Stroke=fg,StrokeThickness=1.85,
                StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
            v.Children.Add(icon);
            return new Viewbox{Child=v,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
        }
        static ControlTemplate Skin(Type t){
            var shell=new FrameworkElementFactory(typeof(Border));
            shell.SetValue(Border.BackgroundProperty,Brushes.Transparent);
            var child=new FrameworkElementFactory(typeof(ContentPresenter));
            child.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            child.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            shell.AppendChild(child);return new ControlTemplate(t){VisualTree=shell};
        }
        static Button Pressable(Canvas parent,double x,double y,double w,double h,string name,Action click){
            var b=new Button{Width=w,Height=h,Template=Skin(typeof(Button)),Cursor=Cursors.Hand,Padding=new Thickness(0)};
            AutomationProperties.SetName(b,name);b.Click+=delegate{click();};
            b.MouseEnter+=delegate{if(b.IsEnabled)b.Opacity=.78;};
            b.MouseLeave+=delegate{if(b.IsEnabled)b.Opacity=1;};
            Put(parent,b,x,y);return b;
        }
        static StackPanel Inline(string icon,string label,Brush fg,double size,bool strong){
            var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center};
            if(icon!=null){
                var v=Glyph(icon,fg,size+5);row.Children.Add(v);
                if(label!="")v.Margin=new Thickness(0,0,7,0);
            }
            if(label!="")row.Children.Add(Text(label,size,fg,strong));
            return row;
        }
        static void PaintButton(Button b,string icon,string label,Brush fg,Brush bg,Brush edge=null,double size=14,bool strong=false){
            var v=Card(b.Width,b.Height,Math.Min(12,b.Height/2),bg,edge);
            v.Child=Inline(icon,label,fg,size,strong);b.Content=v;
            if(label.Length>0)AutomationProperties.SetName(b,label);
        }
        static void Enable(Button b,bool active){
            b.IsEnabled=active;b.Opacity=active?1:.42;
        }
        Button Command(Canvas parent,double x,double y,double w,double h,string icon,string text,string key){
            var b=Pressable(parent,x,y,w,h,text,delegate{dispatch(key,0);});
            PaintButton(b,icon,text,Plum,White,Divider);
            return b;
        }

        internal ControlCenter(PanelState state,Action<string,int> dispatch){
            this.dispatch=dispatch;
            Title="小傻龙 · 控制中心";Background=Page;
            FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
            UseLayoutRounding=true;ResizeMode=ResizeMode.CanMinimize;
            WindowStartupLocation=WindowStartupLocation.Manual;
            SizeToContent=SizeToContent.WidthAndHeight;
            Content=new Viewbox{Child=sheet,Stretch=Stretch.Uniform};
            Sidebar();Navigation();Desktop(pages[0]);Company(pages[1]);About(pages[2]);
            SetFrame(SystemParameters.WorkArea);Select(0);Refresh(state);
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key==Key.Escape){e.Handled=true;Close();}
                if(e.Key==Key.Tab&&(Keyboard.Modifiers&ModifierKeys.Control)!=0){
                    Select((page+((Keyboard.Modifiers&ModifierKeys.Shift)==0?1:2))%3);
                    tabs[page].Focus();e.Handled=true;
                }
            };
            SourceInitialized+=delegate{
                var bounds=Monitor.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
                var src=PresentationSource.FromVisual(this);
                if(src==null||src.CompositionTarget==null)return;
                var tr=src.CompositionTarget.TransformFromDevice;
                SetFrame(new Rect(tr.Transform(new Point(bounds.Left,bounds.Top)),tr.Transform(new Point(bounds.Right,bounds.Bottom))));
            };
        }
        void SetFrame(Rect work){
            double trimX=SystemParameters.ResizeFrameVerticalBorderWidth*2+10;
            double trimY=SystemParameters.ResizeFrameHorizontalBorderHeight*2+SystemParameters.WindowCaptionHeight+10;
            double k=Math.Min(1,Math.Max(.1,Math.Min((work.Width-trimX-22)/W,(work.Height-trimY-22)/H)));
            var viewport=(Viewbox)Content;
            viewport.MaxWidth=W*k;viewport.MaxHeight=H*k;
            Left=Math.Round(work.Left+(work.Width-viewport.MaxWidth-trimX)/2);
            Top=Math.Round(work.Top+(work.Height-viewport.MaxHeight-trimY)/2);
        }
        void Sidebar(){
            var side=Area(Side,H);side.ClipToBounds=true;Put(sheet,side,0,0);
            Put(side,new Atrium{Width=Side,Height=H,IsHitTestVisible=false},0,0);
            Center(side,Text("小傻龙",26,White,true),0,20,Side,36);
            Center(side,modeNote,0,58,Side,22);
            RenderOptions.SetBitmapScalingMode(portrait,BitmapScalingMode.HighQuality);
            Put(side,portrait,-3,87);
            var wardrobe=Pressable(side,32,406,Side-64,39,"打开衣橱",delegate{dispatch("closet",0);});
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,
                HorizontalAlignment=HorizontalAlignment.Center};
            row.Children.Add(Glyph(Hanger,White,20));dress.Margin=new Thickness(8,0,2,0);row.Children.Add(dress);
            row.Children.Add(Glyph("M10 6L16 12L10 18",White,15));
            wardrobe.Content=row;wardrobe.ToolTip="打开衣橱";
            Put(side,Card(214,44,22,ColorBrush("#483D245F"),ColorBrush("#81FFFFFF")),42,465);
            for(int i=0;i<2;i++){
                int k=i;
                forms[i]=Pressable(side,46+104*i,469,102,36,i==0?"Q 版":"正常版",delegate{if(data.Big!=(k==1))dispatch("big",k);});
            }
        }
        void Navigation(){
            var body=Area(W-Side,H);Put(sheet,body,Side,0);
            var labels=new[]{"桌面","陪伴","关于"};
            Put(body,Card(Wide,1,0,Divider),MarginX,62);
            for(int i=0;i<3;i++){
                int k=i;
                tabs[i]=Pressable(body,MarginX+i*78,10,62,54,labels[i],delegate{Select(k);});
                var tab=Area(62,54);
                tabNames[i]=Text(labels[i],16,Ink,true);
                Center(tab,tabNames[i],0,0,62,51);
                underlines[i]=Card(34,3,1.5,Accent);Put(tab,underlines[i],14,50);
                tabs[i].Content=tab;
                pages[i]=Area(Wide,402);Put(body,pages[i],MarginX,80);
            }
            var tag=Card(88,25,12,Petal);version.HorizontalAlignment=HorizontalAlignment.Center;tag.Child=version;
            Put(body,tag,Wide+MarginX-88,24);
            Put(body,Card(Wide,1,0,Divider),MarginX,479);
            var guide=Command(body,MarginX-8,488,100,38,Book,"使用说明","guide");
            PaintButton(guide,Book,"使用说明",Sub,Clear,null,13);
            var exit=Command(body,Wide+MarginX-99,488,108,38,ExitMark,"退出小傻龙","exit");
            PaintButton(exit,ExitMark,"退出小傻龙",Sub,Clear,null,13);
        }
        void Select(int index){
            page=index;
            for(int i=0;i<tabs.Length;i++){
                bool active=page==i;
                pages[i].Visibility=active?Visibility.Visible:Visibility.Collapsed;
                underlines[i].Visibility=active?Visibility.Visible:Visibility.Collapsed;
                tabNames[i].Foreground=active?Plum:Sub;
                AutomationProperties.SetItemStatus(tabs[i],active?"当前页":"");
            }
        }
        // CheckBox preserves keyboard operation and UI Automation state while
        // the custom track is free to follow the desktop companion palette.
        void Setting(Canvas box,int index,int y,int h,string icon,string label,string key,string detail=null){
            var check=new CheckBox{Template=Skin(typeof(CheckBox)),Width=Wide-4,Height=h,Cursor=Cursors.Hand};
            var band=Area(Wide-4,h);
            var track=Card(40,23,12,Accent);
            var dot=Card(17,17,9,White);
            Put(band,Glyph(icon,Plum,21),16,(h-21)/2.0);
            Put(band,Text(label,14,Ink,true),49,detail==null?(h-20)/2.0:13);
            if(detail!=null){
                var hint=index==5?startupHint:Text(detail,12.5,Sub);
                Put(band,hint,49,37);
            }
            Put(band,track,Wide-62,(h-23)/2.0);
            Put(band,dot,Wide-59,(h-17)/2.0);
            Action paint=delegate{
                bool yes=check.IsChecked==true;
                track.Background=yes?Accent:ColorBrush("#958BAA");
                Canvas.SetLeft(dot,yes?Wide-42:Wide-59);
            };
            check.Content=band;settings[index]=check;
            check.Checked+=delegate{paint();};check.Unchecked+=delegate{paint();};
            check.Click+=delegate{dispatch(key,check.IsChecked==true?1:0);};
            check.MouseEnter+=delegate{track.Opacity=.82;};check.MouseLeave+=delegate{track.Opacity=1;};
            AutomationProperties.SetName(check,label);
            if(detail!=null)AutomationProperties.SetHelpText(check,detail);
            paint();Put(box,check,2,y);
        }
        static void Break(Canvas box,int y){Put(box,Card(Wide-36,1,0,Divider),18,y);}
        void Desktop(Canvas box){
            var start=Pressable(box,0,0,208,78,"和我聊天",delegate{dispatch("chat",0);});
            var fill=Card(208,78,15,Blend("#8A63D0","#623CAE",18));
            var inside=Area(208,78);
            var ring=Card(40,40,20,ColorBrush("#2BFFFFFF"));ring.Child=Glyph(Chat,White,23);
            Put(inside,ring,16,19);Put(inside,Text("和我聊天",16,White,true),68,17);
            channel.Width=129;Put(inside,channel,68,43);
            fill.Child=inside;start.Content=fill;
            Command(box,220,0,118,78,Book,"记忆","memory");
            Command(box,350,0,128,78,Link,"API 设置","api");
            Put(box,Card(Wide,168,14,White,Divider),0,94);
            Put(box,Glyph(ZoomMark,Plum,21),18,112);Put(box,Text("角色大小",14,Ink,true),51,112);
            minus=Pressable(box,Wide-158,106,32,32,"缩小",delegate{dispatch("zoom",Math.Max(60,data.Zoom-10));});
            plus=Pressable(box,Wide-50,106,32,32,"放大",delegate{dispatch("zoom",Math.Min(180,data.Zoom+10));});
            PaintButton(minus,"M5 12H19","",Plum,Petal);
            PaintButton(plus,"M4 12H20 M12 4V20","",Plum,Petal);
            var percent=Pressable(box,Wide-124,106,72,32,"恢复至 100%",delegate{dispatch("zoom",100);});
            percent.Content=zoom;percent.ToolTip="恢复至 100%";
            Break(box,150);Setting(box,0,151,55,TopMark,"保持置顶","top");
            Break(box,206);Setting(box,1,207,54,Light,"变身星光","effects");
            Put(box,Card(Wide,47,12,White,Divider),0,277);
            for(int i=0;i<modes.Length;i++){
                int k=i;
                modes[i]=Pressable(box,4+i*94,281,94,39,Activity[i],delegate{dispatch("mode",k);});
            }
            Command(box,0,339,174,43,Home,"回到右下角","home");
            hide=Pressable(box,186,339,140,43,"隐藏角色",delegate{dispatch("hide",data.Hidden?0:1);});
            pause=Pressable(box,338,339,140,43,"暂停动作",delegate{dispatch("pause",data.Paused?0:1);});
        }
        void Company(Canvas box){
            Put(box,Card(Wide,284,14,White,Divider),0,0);
            Setting(box,2,1,70,Heart,"主动陪伴","day","根据前台应用和空闲时间做出回应，右键可调整细项");
            Break(box,71);Setting(box,3,72,70,Chat,"偶尔碎碎念","murmur","在角色上方显示日常闲聊和梦话");
            Break(box,142);Setting(box,4,143,70,Smile,"随对话做动作","autoact","根据聊天内容做出庆祝、歪头、害羞等动作");
            Break(box,213);Setting(box,5,214,69,Startup,"开机启动","startup","登录 Windows 后自动运行小傻龙");
            Put(box,Card(Wide,82,14,Petal),0,300);
            Put(box,Glyph(Light,Plum,22),18,318);Put(box,Text("给她一点空间",14,Plum,true),51,317);
            Put(box,Text("想让她自己散步和打盹，请在桌面页选择「自动活动」。",13,Plum),51,343);
        }
        void About(Canvas box){
            Put(box,Text("小傻龙",22,Ink,true),0,1);
            Put(box,device,0,36);
            Put(box,Card(Wide,117,14,White,Divider),0,73);
            Put(box,Glyph(Startup,Plum,20),18,90);Put(box,Text("日常操作",14,Ink,true),51,90);
            Put(box,Text("单击头部摸头，双击变身，中键聊天，滚轮调整大小。",13,Sub),51,119);
            Put(box,Text("右键选择控制中心，或选中角色后按 F2 打开。",13,Sub),51,146);
            Put(box,Card(Wide,110,14,White,Divider),0,204);
            Put(box,Glyph(Shield,Plum,20),18,222);Put(box,Text("隐私与存档",14,Ink,true),51,222);
            Put(box,Text("本机加密保存聊天、记忆与 API 密钥。ChatGPT 会参考历史。",13,Sub),51,251);
            Put(box,Text("各 API 默认不附带历史，可在对应服务里单独开启。",13,Sub),51,276);
            Command(box,0,332,233,50,ImportMark,"导入旧版设置","import").ToolTip="从旧版小傻龙动画.ini 导入显示和动作设置";
            Command(box,245,332,233,50,Folder,"打开数据目录","folder");
        }
        // A wheel tick can refresh the panel several times. Keep unaffected
        // button visuals in place and only rebuild a changed selection.
        static bool Changed(Button button,bool active){
            if(Equals(button.Tag,active))return false;
            button.Tag=active;return true;
        }
        internal void Refresh(PanelState state){
            data=state;
            int key=(int)data.Dress*2+(data.Big?1:0);
            if(key!=shownPortrait){
                portrait.Source=Player.Portrait(data.Dress,data.Big,588);shownPortrait=key;
                dress.Text=Closet.NameOf(data.Dress);
            }
            version.Text="v"+(data.Version??"4.0.0").TrimStart('v','V');
            modeNote.Text=data.Hidden?"已隐藏":data.Paused?"已暂停":Activity[Math.Max(0,Math.Min(data.Mode,4))];
            device.Text="Windows 桌宠    ·    "+version.Text+"    ·    "+(data.Installed?"已安装":"便携运行");
            for(int i=0;i<2;i++){
                var active=data.Big==(i==1);
                if(!Changed(forms[i],active))continue;
                var b=forms[i];var surface=Card(102,36,18,active?White:Clear);
                var text=Text(i==0?"Q 版":"正常版",14,active?Plum:White,true);
                text.HorizontalAlignment=HorizontalAlignment.Center;surface.Child=text;
                b.Content=surface;AutomationProperties.SetItemStatus(b,active?"已选中":"");
            }
            channel.Text=String.IsNullOrWhiteSpace(data.Connection)?"仅本地互动":data.Connection;channel.ToolTip=channel.Text;
            zoom.Text=data.Zoom+"%";Enable(minus,data.Zoom>60);Enable(plus,data.Zoom<180);
            var enabled=new[]{data.Top,data.Effects,data.Day,data.Murmur,data.AutoAct,data.AutoStart};
            for(int j=0;j<enabled.Length;j++)settings[j].IsChecked=enabled[j];
            startupHint.Text=data.Installed?"登录 Windows 后自动运行小傻龙":"安装小傻龙后可以开启";
            settings[5].IsEnabled=data.Installed;settings[5].Opacity=data.Installed?1:.7;
            AutomationProperties.SetHelpText(settings[5],startupHint.Text);
            for(int i=0;i<modes.Length;i++){
                bool active=i==data.Mode;
                if(!Changed(modes[i],active))continue;
                PaintButton(modes[i],null,Activity[i],active?Plum:Sub,active?Petal:Clear,null,13.5,active);
                AutomationProperties.SetItemStatus(modes[i],active?"已选中":"");
            }
            if(Changed(hide,data.Hidden))
                PaintButton(hide,data.Hidden?ShowMark:HideMark,data.Hidden?"显示角色":"隐藏角色",Plum,White,Divider);
            Enable(hide,data.Tray);hide.ToolTip=data.Tray?"可从系统托盘重新显示":"系统托盘不可用";
            if(Changed(pause,data.Paused))
                PaintButton(pause,data.Paused?ResumeMark:PauseMark,data.Paused?"继续动作":"暂停动作",Plum,White,Divider);
        }

        // The scene is separate from the costume portrait so previewing it
        // never advances an animation or changes the clothes of the live pet.
        sealed class Atrium : FrameworkElement {
            static void Halo(DrawingContext dc,double x,double y,double rx,double ry,string color){
                var c=ColorBrush(color).Color;
                dc.DrawEllipse(new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B)),null,new Point(x,y),rx,ry);
            }
            static void Gem(DrawingContext dc,double x,double y,double radius,Brush ink){
                dc.PushTransform(new MatrixTransform(radius,0,0,radius,x,y));
                dc.DrawGeometry(ink,null,Geometry.Parse("M0 -1Q.08 -.1 .73 0Q.08 .1 0 1Q-.08 .1 -.73 0Q-.08 -.1 0 -1Z"));
                dc.Pop();
            }
            protected override void OnRender(DrawingContext dc){
                var sky=Blend("#423163","#614A83",90).Clone();
                sky.GradientStops.Add(new GradientStop(ColorBrush("#8A76C2").Color,.3));
                sky.GradientStops.Add(new GradientStop(ColorBrush("#D6BAE9").Color,.61));
                sky.GradientStops.Add(new GradientStop(ColorBrush("#7E66AB").Color,.77));
                dc.DrawRectangle(sky,null,new Rect(0,0,Side,H));
                Halo(dc,149,224,210,210,"#D1F6EFFF");
                Halo(dc,31,268,122,208,"#85FFE2C6");
                Halo(dc,289,189,102,203,"#866895FF");
                var ivory=ColorBrush("#FFF6D7");var faint=ColorBrush("#8FFFFFFF");
                var rng=new Random(725);
                for(int i=0;i<114;i++){
                    double x=rng.NextDouble()*Side,y=rng.NextDouble()*402;
                    if(y<86&&x>56&&x<242)continue;
                    double r=.35+rng.NextDouble()*1.1;
                    dc.DrawEllipse(i%4==0?ivory:faint,null,new Point(x,y),r,r);
                }
                dc.DrawEllipse(null,new Pen(ColorBrush("#68FFF7D5"),.85),new Point(149,233),126,136);
                dc.DrawEllipse(null,new Pen(ColorBrush("#40FFFFFF"),.7),new Point(149,233),132,142);
                foreach(var p in new[]{new Point(43,160),new Point(240,139),new Point(24,247),new Point(275,284),new Point(58,334),new Point(209,353)}){
                    Halo(dc,p.X,p.Y,16,16,"#97FFE6A9");Gem(dc,p.X,p.Y,8,ivory);
                }
                Gem(dc,85,40,7,ivory);Gem(dc,213,40,7,ivory);
                Halo(dc,149,384,181,27,"#A4FFF6FA");
                Halo(dc,149,386,103,10,"#80533689");
                dc.DrawEllipse(null,new Pen(ColorBrush("#BBFFF0D9"),1),new Point(149,383),118,13);
                dc.DrawEllipse(null,new Pen(ColorBrush("#76FFF3FE"),.7),new Point(149,383),128,16);
                Gem(dc,31,383,7,ivory);Gem(dc,267,383,7,ivory);Gem(dc,149,399,5,ivory);
            }
        }
    }
}
