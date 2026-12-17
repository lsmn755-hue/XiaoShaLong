using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace TwinDragon {
    // The WPF UI dispatcher also pumps the WinForms notification window.
    // Delay the first left click to let Windows identify double clicks.
    internal sealed class PetTray : IDisposable {
        readonly Dispatcher ui;
        readonly Action<string> dispatch;
        readonly DispatcherTimer single;
        Forms.NotifyIcon icon;
        Icon artwork;
        Forms.ContextMenuStrip menu;
        Forms.ToolStripMenuItem formItem,visibilityItem,pauseItem;
        Font font;
        bool hidden,paused,big,disposed;

        internal PetTray(Action<string> dispatch){
            if(dispatch==null)throw new ArgumentNullException("dispatch");
            this.dispatch=dispatch;
            ui=Dispatcher.CurrentDispatcher;
            single=new DispatcherTimer(DispatcherPriority.Background,ui);
            single.Tick+=OpenPanel;
        }
        void Post(string action){
            if(disposed||ui.HasShutdownStarted)return;
            // Let the menu finish closing before the host opens a modal dialog.
            ui.BeginInvoke(DispatcherPriority.Normal,new Action(delegate{
                if(!disposed&&!ui.HasShutdownStarted)dispatch(action);
            }));
        }
        void OpenPanel(object sender,EventArgs e){
            single.Stop();Post("panel");
        }
        void Clicked(object sender,Forms.MouseEventArgs e){
            single.Stop();
            if(disposed||e.Button!=Forms.MouseButtons.Left)return;
            single.Interval=TimeSpan.FromMilliseconds(Forms.SystemInformation.DoubleClickTime+20);
            single.Start();
        }
        void DoubleClicked(object sender,Forms.MouseEventArgs e){
            single.Stop();
            if(e.Button==Forms.MouseButtons.Left)Post("home");
        }
        internal bool Start(){
            if(disposed||!ui.CheckAccess()||ui.HasShutdownStarted)return false;
            if(icon!=null)return true;
            try{
                artwork=Icon.ExtractAssociatedIcon(Assembly.GetEntryAssembly().Location);
                if(artwork==null)return false;
                BuildMenu();
                icon=new Forms.NotifyIcon();
                icon.Icon=artwork;
                icon.ContextMenuStrip=menu;
                icon.MouseClick+=Clicked;
                icon.MouseDoubleClick+=DoubleClicked;
                RefreshLabels();
                icon.Visible=true;
                return true;
            }catch{
                Dispose();return false;
            }
        }
        internal void Update(bool hidden,bool paused,bool big){
            if(disposed||!ui.CheckAccess())return;
            if(hidden==this.hidden&&paused==this.paused&&big==this.big)return;
            this.hidden=hidden;this.paused=paused;this.big=big;
            RefreshLabels();
        }
        void RefreshLabels(){
            if(menu==null)return;
            formItem.Text=big?"切换到 Q 版":"切换到正常版";
            visibilityItem.Text=hidden?"显示小傻龙":"隐藏小傻龙";
            pauseItem.Text=paused?"继续活动":"暂停活动";
            if(icon!=null)icon.Text="小傻龙 · "+(big?"正常版":"Q 版")+
                (hidden?" · 已隐藏":"")+(paused?" · 已暂停":"")+"\n单击打开控制中心，双击找回角色";
        }
        void BuildMenu(){
            menu=new Forms.ContextMenuStrip();
            menu.ShowCheckMargin=false;
            menu.ShowImageMargin=true;
            menu.ShowItemToolTips=false;
            menu.AccessibleName="小傻龙";
            menu.Opening+=delegate{single.Stop();};
            font=new Font("Microsoft YaHei UI",10f,FontStyle.Regular,GraphicsUnit.Point);
            menu.Font=font;
            if(!Forms.SystemInformation.HighContrast)
                menu.Renderer=new TrayRenderer();
            Add("panel","控制中心");
            Add("chat","和我聊天");
            Add("closet","我的衣橱");
            formItem=Add("big","切换到正常版");
            menu.Items.Add(new Forms.ToolStripSeparator());
            visibilityItem=Add("hide","隐藏小傻龙");
            pauseItem=Add("pause","暂停活动");
            Add("home","找回角色");
            menu.Items.Add(new Forms.ToolStripSeparator());
            Add("exit","退出小傻龙");
        }
        Forms.ToolStripMenuItem Add(string action,string label){
            var item=new Forms.ToolStripMenuItem(label);
            item.Name=action;
            int gap=Math.Max(4,menu.Font.Height/3);
            item.Padding=new Forms.Padding(gap, gap, 3*gap, gap);
            item.Click+=delegate{single.Stop();Post(action);};
            menu.Items.Add(item);
            return item;
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;
            single.Stop();single.Tick-=OpenPanel;
            if(icon!=null){
                icon.MouseClick-=Clicked;icon.MouseDoubleClick-=DoubleClicked;
                icon.Visible=false;
                icon.ContextMenuStrip=null;
                icon.Dispose();icon=null;
            }
            if(menu!=null){menu.Dispose();menu=null;}
            if(font!=null){font.Dispose();font=null;}
            if(artwork!=null){artwork.Dispose();artwork=null;}
        }

        // Draw line icons in vector coordinates at the actual menu text height.
        sealed class TrayRenderer : Forms.ToolStripProfessionalRenderer {
            static readonly Color Plum=Color.FromArgb(102,65,183),Text=Color.FromArgb(52,40,75),
                Rose=Color.FromArgb(178,49,82),Line=Color.FromArgb(229,221,244);
            protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e){
                e.Graphics.Clear(Color.White);
            }
            protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e){}
            protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e){
                using(var p=new Pen(Line))
                    e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
            }
            protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e){
                int y=e.Item.Height/2;
                using(var p=new Pen(Line))e.Graphics.DrawLine(p,6,y,e.Item.Width-10,y);
            }
            protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e){
                e.TextColor=e.Item.Name=="exit"?Rose:e.Item.Selected||e.Item.Name=="panel"?Plum:Text;
                base.OnRenderItemText(e);
            }
            protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e){
                int w=e.Item.Width,h=e.Item.Height;
                string id=e.Item.Name;
                if(e.Item.Selected){
                    using(var b=new SolidBrush(id=="exit"?Color.FromArgb(255,238,243):Color.FromArgb(242,236,255)))
                        e.Graphics.FillRectangle(b,1,0,w-2,h);
                }
                var g=e.Graphics;
                var state=g.Save();
                try{
                    float size=Math.Min(e.Item.Font.Height*.90f,h-4);
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.TranslateTransform(6,(h-size)/2f);
                    g.ScaleTransform(size/20f,size/20f);
                    using(var p=new Pen(id=="exit"?Rose:Plum,1.65f)){
                        p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                        switch(id){
                            case "panel":
                                for(int i=0;i<4;i++)g.DrawRectangle(p,2+9*(i%2),2+9*(i/2),6,6);
                                break;
                            case "chat":
                                g.DrawLines(p,new[]{new Point(3,3),new Point(17,3),new Point(17,14),
                                    new Point(9,14),new Point(5,17),new Point(5,14),new Point(3,14),new Point(3,3)});
                                g.DrawLine(p,7,8,13,8);break;
                            case "closet":
                                g.DrawArc(p,7,2,6,6,180,270);
                                g.DrawLines(p,new[]{new Point(10,8),new Point(2,15),new Point(2,16),
                                    new Point(18,16),new Point(18,15),new Point(10,8)});
                                break;
                            case "big":
                                g.DrawArc(p,3,3,14,14,200,124);g.DrawArc(p,3,3,14,14,20,124);
                                g.DrawLine(p,16,3,16,7);g.DrawLine(p,12,7,16,7);
                                g.DrawLine(p,4,13,4,17);g.DrawLine(p,4,13,8,13);break;
                            case "hide":
                                g.DrawBezier(p,1,10,6,1,14,1,19,10);g.DrawBezier(p,1,10,6,19,14,19,19,10);
                                g.DrawEllipse(p,7,7,6,6);
                                if(e.Item.Text.StartsWith("隐藏",StringComparison.Ordinal))g.DrawLine(p,3,17,17,3);
                                break;
                            case "pause":
                                if(e.Item.Text.StartsWith("继续",StringComparison.Ordinal))
                                    g.DrawPolygon(p,new[]{new Point(5,3),new Point(16,10),new Point(5,17)});
                                else {p.Width=3;g.DrawLine(p,6,4,6,16);g.DrawLine(p,14,4,14,16);}
                                break;
                            case "home":
                                g.DrawEllipse(p,3,3,14,14);g.DrawEllipse(p,8,8,4,4);
                                g.DrawLine(p,1,10,5,10);g.DrawLine(p,15,10,19,10);
                                g.DrawLine(p,10,1,10,5);g.DrawLine(p,10,15,10,19);break;
                            case "exit":g.DrawArc(p,3,3,14,14,-55,290);g.DrawLine(p,10,1,10,9);break;
                        }
                    }
                }finally{g.Restore(state);}
            }
        }
    }
}
