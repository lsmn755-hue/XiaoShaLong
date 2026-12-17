using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Monitor=System.Windows.Forms.Screen;

namespace TwinDragon {
    // The two fitting-room portraits are independent of the live character.
    // The only write to the companion happens after the user presses Apply.
    internal sealed class Closet : Window {
        static readonly string[] Names={"月白礼裙","星月睡裙","代码连帽衫","暖冬毛衣","实验室白大褂","新春华服"};
        internal static string NameOf(Outfit outfit){return Names[(int)outfit];}
        static readonly string[] Paper={"#F1ECFC","#EAF4FF","#E3EDF4","#FCF0E8","#E4F5F3","#FDEAE7"};
        const double SheetWidth=870, SheetHeight=536, SceneWidth=338;
        readonly Action<Outfit,bool> apply;
        readonly ImageSource[,] small=new ImageSource[2,6], portraits=new ImageSource[2,6];
        readonly Button[] cards=new Button[6], modes=new Button[2];
        readonly Border[] rims=new Border[6], marks=new Border[6], pills=new Border[2];
        readonly Image[] samples=new Image[6];
        readonly Image portrait=Picture(336,348);
        readonly TextBlock dressLabel=Label("",24,White,true);
        readonly CheckBox autoNight=new CheckBox();
        Button cancelButton;
        readonly Border track=new Border(),knob=new Border();
        readonly Canvas panel=new Canvas{Width=SheetWidth,Height=SheetHeight,Background=White};
        Outfit choice;
        bool normal,closing;
        int form {get{return normal?1:0;}}
        static readonly Brush Dark=Ink("#302742"),Muted=Ink("#736984"),Violet=Ink("#6944BC"),
            Plum=Ink("#53338D"),White=Brushes.White,Cloud=Ink("#F2EEFA"),Line=Ink("#EAE6F1");
        static Color ColorOf(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
        static SolidColorBrush Ink(string hex){var b=new SolidColorBrush(ColorOf(hex));b.Freeze();return b;}
        static LinearGradientBrush Fade(string top,string bottom,double angle=90){
            var b=new LinearGradientBrush(ColorOf(top),ColorOf(bottom),angle);b.Freeze();return b;
        }
        static void Put(Panel host,UIElement element,double x,double y){
            Canvas.SetTop(element,y);Canvas.SetLeft(element,x);host.Children.Add(element);
        }
        static TextBlock Label(string text,double size,Brush color,bool strong=false){
            return new TextBlock{Text=text,FontSize=size,Foreground=color,
                FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,
                VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.NoWrap};
        }
        static Image Picture(double w,double h){
            var v=new Image{Stretch=Stretch.Uniform,Width=w,Height=h,IsHitTestVisible=false};
            RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
            return v;
        }
        static Path Glyph(string path,Brush paint,Brush line=null,double stroke=1.6){
            var g=Geometry.Parse(path);g.Freeze();
            return new Path{Data=g,Fill=paint,Stroke=line,StrokeThickness=stroke,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,IsHitTestVisible=false};
        }
        static Border Round(double w,double h,double r,Brush brush){
            return new Border{Width=w,Height=h,CornerRadius=new CornerRadius(r),Background=brush};
        }
        static ControlTemplate Shell(Type kind){
            var border=new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty,Brushes.Transparent);
            var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            border.AppendChild(presenter);return new ControlTemplate(kind){VisualTree=border};
        }
        static Button MakeButton(FrameworkElement child,string name,Action click){
            var b=new Button{Content=child,Padding=new Thickness(0),BorderThickness=new Thickness(0),
                Template=Shell(typeof(Button)),Cursor=Cursors.Hand,Width=child.Width,Height=child.Height};
            AutomationProperties.SetName(b,name);
            b.Click+=delegate{click();};
            return b;
        }
        internal Closet(Outfit selected,bool big,bool pajamas,Action<Outfit,bool> apply){
            this.apply=apply;
            if((int)selected<0||(int)selected>=Names.Length)selected=Outfit.Pearl;
            choice=selected;normal=big;
            FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            Title="小傻龙 · 换装";Background=White;
            ResizeMode=ResizeMode.NoResize;
            WindowStyle=WindowStyle.SingleBorderWindow;
            SizeToContent=SizeToContent.WidthAndHeight;
            ShowInTaskbar=false;
            WindowStartupLocation=WindowStartupLocation.Manual;
            UseLayoutRounding=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
            SourceInitialized+=delegate{
                var owner=Owner!=null?Owner:this;
                if(Owner!=null)Topmost=Owner.Topmost;
                var handle=new WindowInteropHelper(owner).Handle;
                var monitor=Monitor.FromHandle(handle).WorkingArea;
                var src=PresentationSource.FromVisual(owner);
                if(src!=null&&src.CompositionTarget!=null){
                    var tr=src.CompositionTarget.TransformFromDevice;
                    SetFrame(new Rect(tr.Transform(new Point(monitor.Left,monitor.Top)),
                                      tr.Transform(new Point(monitor.Right,monitor.Bottom))));
                }
            };
            MakePreview();
            MakeGrid(selected);
            MakeActions(pajamas);
            Content=new Viewbox{Child=panel,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center,
                                VerticalAlignment=VerticalAlignment.Center};
            SetFrame(SystemParameters.WorkArea);
            PreviewKeyDown+=Keys;
            Closed+=delegate{closing=true;};
            RefreshForm();
        }
        void SetFrame(Rect screen){
            double trimX=SystemParameters.ResizeFrameVerticalBorderWidth*2+8;
            double trimY=SystemParameters.ResizeFrameHorizontalBorderHeight*2+SystemParameters.WindowCaptionHeight+8;
            double scale=Math.Max(.1,Math.Min(1,Math.Min((screen.Width-trimX-24)/SheetWidth,(screen.Height-trimY-24)/SheetHeight)));
            var view=(Viewbox)Content;
            view.MaxWidth=SheetWidth*scale;view.MaxHeight=SheetHeight*scale;
            Left=Math.Round(screen.Left+(screen.Width-view.MaxWidth-trimX)/2);
            Top=Math.Round(screen.Top+(screen.Height-view.MaxHeight-trimY)/2);
        }
        void MakePreview(){
            var field=new Canvas{Width=SceneWidth,Height=SheetHeight,ClipToBounds=true};
            Put(panel,field,0,0);
            Put(field,new NightGarden{Width=SceneWidth,Height=SheetHeight,IsHitTestVisible=false},0,0);
            var centered=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            foreach(int i in new[]{-1,1}){
                var star=Glyph("M6,0 Q7,6 12,7 Q7,8 6,14 Q5,8 0,7 Q5,6 6,0 Z",Ink("#FFEBB4"));
                star.Width=12;star.Height=14;star.VerticalAlignment=VerticalAlignment.Center;
                star.Margin=new Thickness(16,3,16,0);
                if(i==1)centered.Children.Add(dressLabel);
                centered.Children.Add(star);
            }
            Put(field,new Border{Child=centered,Width=SceneWidth,Height=42},0,26);
            Put(field,portrait,1,82);

            var slider=Round(198,42,21,Ink("#51352B67"));
            slider.BorderThickness=new Thickness(1);slider.BorderBrush=Ink("#53FFFFFF");
            Put(field,slider,70,464);
            for(int i=0;i<2;i++){
                bool tall=i==1;
                var pill=Round(94,34,17,Brushes.Transparent);
                var word=Label(tall?"正常版":"Q 版",14,White,true);
                word.HorizontalAlignment=HorizontalAlignment.Center;
                pill.Child=word;pills[i]=pill;
                var btn=MakeButton(pill,"预览"+word.Text,delegate{if(normal!=tall){normal=tall;RefreshForm();}});
                btn.ToolTip="仅切换预览形态";modes[i]=btn;
                btn.MouseEnter+=delegate{if(normal!=tall)pill.Background=Ink("#26FFFFFF");};
                btn.MouseLeave+=delegate{if(normal!=tall)pill.Background=Brushes.Transparent;};
                Put(field,btn,74+96*i,468);
            }
        }
        void MakeGrid(Outfit selected){
            const int x=368;
            Put(panel,Glyph("M10.8,6 C10.8,1.5 17,1.5 17,5.1 C17,7.6 14.4,7.8 14.4,9.5 L14.4,10.8 M14.4,10.8 L2.8,18 Q.8,20.5 4.4,20.5 H24.4 Q28.1,20.5 26.1,18 Z",null,Violet,2.1),x-1,29);
            Put(panel,Label("我的衣橱",21,Dark,true),x+36,25);
            var wearing=Label("当前穿着   "+Names[(int)selected],13,Muted);
            wearing.TextAlignment=TextAlignment.Right;wearing.Width=214;
            Put(panel,wearing,626,33);
            for(int i=0;i<6;i++){
                int k=i;
                var tile=new Canvas{Width=148,Height=174};
                var tint=Round(148,174,15,Fade(Paper[i],"#FBFAFD",78));
                Put(tile,tint,0,0);
                var photo=Picture(131,131);
                samples[i]=photo;Put(tile,photo,8.5,5);
                var title=Label(Names[i],14,Dark,true);
                title.TextAlignment=TextAlignment.Center;title.Width=148;
                Put(tile,title,0,140);
                var tick=Round(20,20,10,Violet);
                tick.Child=Glyph("M4.7,10.3 L8.3,13.6 L15.0,6.5",null,White,1.9);
                marks[i]=tick;Put(tile,tick,119,9);
                var rim=Round(148,174,15,Brushes.Transparent);
                rim.IsHitTestVisible=false;rims[i]=rim;
                Put(tile,rim,0,0);
                var card=MakeButton(tile,Names[i],delegate{Choose((Outfit)k);});
                cards[i]=card;
                card.MouseEnter+=delegate{Highlight(k);};card.MouseLeave+=delegate{Highlight(k);};
                card.GotKeyboardFocus+=delegate{Highlight(k);};card.LostKeyboardFocus+=delegate{Highlight(k);};
                Put(panel,card,x+162*(i%3),77+186*(i/3));
            }
        }
        void Highlight(int i){
            bool selected=(int)choice==i;
            bool hot=cards[i].IsMouseOver||cards[i].IsKeyboardFocused;
            rims[i].BorderBrush=selected?Violet:hot?Ink("#AC92DF"):Ink("#140E0033");
            rims[i].BorderThickness=new Thickness(selected?2:hot?1.5:1);
            marks[i].Visibility=selected?Visibility.Visible:Visibility.Collapsed;
            AutomationProperties.SetItemStatus(cards[i],selected?"已选中":"未选中");
        }
        void MakeActions(bool pajamas){
            Put(panel,new Border{Height=1,Width=472,Background=Line},368,457);
            var setting=new Canvas{Width=176,Height=42};
            track.Width=38;track.Height=22;track.CornerRadius=new CornerRadius(11);
            knob.Width=16;knob.Height=16;knob.CornerRadius=new CornerRadius(8);knob.Background=White;
            Put(setting,track,0,10);Put(setting,knob,3,13);
            Put(setting,Label("睡前自动换睡衣",14,Dark),47,11);
            autoNight.Template=Shell(typeof(CheckBox));
            autoNight.Content=setting;autoNight.Cursor=Cursors.Hand;
            autoNight.ToolTip="开启后，睡觉时穿星月睡裙，醒来换回选中的衣服。";
            AutomationProperties.SetName(autoNight,"睡前自动换睡衣");
            autoNight.Checked+=delegate{MarkNight();};autoNight.Unchecked+=delegate{MarkNight();};
            autoNight.IsChecked=pajamas;MarkNight();
            Put(panel,autoNight,368,476);
            var cancel=Round(75,42,12,Cloud);
            var back=Label("取消",14,Plum,true);back.HorizontalAlignment=HorizontalAlignment.Center;cancel.Child=back;
            var stop=cancelButton=MakeButton(cancel,"取消",Close);
            stop.MouseEnter+=delegate{cancel.Background=Ink("#E7DEF8");};
            stop.MouseLeave+=delegate{cancel.Background=Cloud;};
            Put(panel,stop,624,476);
            var main=Round(130,42,12,Fade("#8055CD","#6341B2",12));
            var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            var gem=Glyph("M7,1 Q8,7.5 14,8.5 Q8,9.5 7,16 Q6,9.5 0,8.5 Q6,7.5 7,1 Z M14,0 L15,2.4 L17.5,3.4 L15,4.4 L14,6.6 L13,4.4 L10.5,3.4 L13,2.4 Z",White);
            gem.Height=17;gem.Width=18;gem.Margin=new Thickness(0,1,7,0);
            row.Children.Add(gem);row.Children.Add(Label("穿上这套",15,White,true));main.Child=row;
            var wear=MakeButton(main,"穿上这套",Accept);
            wear.MouseEnter+=delegate{main.Background=Violet;};wear.MouseLeave+=delegate{main.Background=Fade("#8055CD","#6341B2",12);};
            Put(panel,wear,710,476);
        }
        void MarkNight(){
            bool b=autoNight.IsChecked==true;
            track.Background=b?Violet:Ink("#A398B9");
            Canvas.SetLeft(knob,b?19:3);
        }
        void Accept(){
            if(closing)return;
            closing=true;
            apply(choice,autoNight.IsChecked==true);
            Close();
        }
        void Keys(object sender,KeyEventArgs e){
            if(e.Key==Key.Escape){e.Handled=true;Close();return;}
            if(e.Key==Key.Enter){
                e.Handled=true;
                if(e.IsRepeat)return;
                if(cancelButton.IsKeyboardFocused){Close();return;}
                if(autoNight.IsKeyboardFocused){autoNight.IsChecked=autoNight.IsChecked!=true;return;}
                foreach(Button mode in modes)if(mode.IsKeyboardFocused){
                    mode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,mode));return;
                }
                Accept();return;
            }
            int n=(int)choice;
            if(e.Key==Key.Right)n=(n+1)%6;
            else if(e.Key==Key.Left)n=(n+5)%6;
            else if(e.Key==Key.Down||e.Key==Key.Up)n=(n+3)%6;
            else return;
            Choose((Outfit)n);cards[n].Focus();e.Handled=true;
        }
        void RefreshForm(){
            for(int i=0;i<2;i++){
                pills[i].Background=i==form?White:Brushes.Transparent;
                ((TextBlock)pills[i].Child).Foreground=i==form?Plum:White;
                AutomationProperties.SetItemStatus(modes[i],i==form?"正在预览":"");
            }
            Choose(choice);
            for(int i=0;i<6;i++){
                if(small[form,i]==null)small[form,i]=Player.Portrait((Outfit)i,normal,224);
                samples[i].Source=small[form,i];
            }
        }
        void Choose(Outfit value){
            choice=value;
            for(int i=0;i<6;i++)Highlight(i);
            int k=(int)choice;
            dressLabel.Text=Names[k];
            if(portraits[form,k]==null)portraits[form,k]=Player.Portrait(value,normal,580);
            portrait.Source=portraits[form,k];
            if(IsLoaded&&SystemParameters.ClientAreaAnimation){
                portrait.BeginAnimation(OpacityProperty,new DoubleAnimation(.68,1,TimeSpan.FromMilliseconds(155)){FillBehavior=FillBehavior.Stop});
            }
        }

        // Everything behind the portrait is drawn at native DPI. The garden
        // never intercepts input or adds pixels to an exported character.
        sealed class NightGarden : FrameworkElement {
            static void Star(DrawingContext dc,double x,double y,double h,Brush b){
                dc.PushTransform(new MatrixTransform(h,0,0,h,x,y));
                dc.DrawGeometry(b,null,Geometry.Parse("M0,-1 Q.07,-.07 .68,0 Q.07,.07 0,1 Q-.07,.07 -.68,0 Q-.07,-.07 0,-1Z"));
                dc.Pop();
            }
            static void Glow(DrawingContext dc,double x,double y,double rx,double ry,string color){
                var c=ColorOf(color);
                dc.DrawEllipse(new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B)),null,new Point(x,y),rx,ry);
            }
            protected override void OnRender(DrawingContext d){
                var sky=new LinearGradientBrush();
                sky.StartPoint=new Point(.2,0);sky.EndPoint=new Point(.35,1);
                sky.GradientStops.Add(new GradientStop(ColorOf("#50417C"),0));
                sky.GradientStops.Add(new GradientStop(ColorOf("#8A74BA"),.34));
                sky.GradientStops.Add(new GradientStop(ColorOf("#D4BCE5"),.71));
                sky.GradientStops.Add(new GradientStop(ColorOf("#7963A7"),1));
                d.DrawRectangle(sky,null,new Rect(0,0,SceneWidth,SheetHeight));
                Glow(d,176,228,212,222,"#C2F0E9FF");
                Glow(d,0,308,128,188,"#68FFD9C4");
                Glow(d,317,180,112,210,"#625D93F2");
                var moon=new Pen(Ink("#4CFFF2D9"),.9);
                d.DrawEllipse(null,moon,new Point(169,250),146,155);
                d.DrawEllipse(null,new Pen(Ink("#2FFFFFFF"),.75),new Point(169,250),152,161);
                var rng=new Random(883);
                var yellow=Ink("#ABFFDE96");var ivory=Ink("#89FFFFFF");
                for(int i=0;i<97;i++){
                    double x=rng.NextDouble()*338,y=rng.NextDouble()*417;
                    if((x>63&&x<277&&y<84)||(x>96&&x<242&&y>84))continue;
                    double r=.45+rng.NextDouble()*.97;
                    d.DrawEllipse(i%3==0?yellow:ivory,null,new Point(x,y),r,r);
                }
                var light=Ink("#FFFAE5");
                foreach(var p in new[]{new Point(55,144),new Point(285,151),new Point(23,245),new Point(314,273),new Point(295,347),new Point(49,352)}){
                    Glow(d,p.X,p.Y,16,16,"#5DFFEBC8");
                    Star(d,p.X,p.Y,9,light);
                }
                Glow(d,166,425,203,38,"#7FFCF8FF");
                d.DrawEllipse(Ink("#0FFFFFFF"),new Pen(Ink("#ADFFF4DF"),1),new Point(169,422),135,15);
                d.DrawEllipse(null,new Pen(Ink("#8AF3E7FF"),.6),new Point(169,422),145,19);
                d.DrawEllipse(null,new Pen(Ink("#59FAF5FF"),.7),new Point(169,422),115,12);
                Glow(d,169,415,106,10,"#7F573C80");
                Star(d,34,422,6,light);Star(d,304,422,6,light);Star(d,169,441,6.7,light);
            }
        }
    }
}
