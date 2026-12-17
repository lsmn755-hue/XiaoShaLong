using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Monitor=System.Windows.Forms.Screen;

namespace TwinDragon {
    internal sealed class ApiDialog : Window {
        static readonly string[] Service={"OpenAI","DeepSeek","Ollama","自定义"};
        static readonly string[] Base={"https://api.openai.com/v1","https://api.deepseek.com","http://127.0.0.1:11434/v1",""};
        static readonly Brush Ink=ColorBrush("#302441"),Mute=ColorBrush("#6B607C"),Plum=ColorBrush("#693FB8"),
            Lilac=ColorBrush("#F1EBFD"),Light=ColorBrush("#F8F7FC"),Line=ColorBrush("#DED7EB"),
            Ok=ColorBrush("#166A5B"),Bad=ColorBrush("#A63448");
        static SolidColorBrush ColorBrush(string hex){
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;
        }
        static TextBlock Txt(string value,double size,Brush color,bool strong=false){
            return new TextBlock{Text=value,FontSize=size,Foreground=color,VerticalAlignment=VerticalAlignment.Center,
                FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap};
        }
        static TextBox Input(int max){
            return new TextBox{MaxLength=max,AcceptsReturn=false,TextWrapping=TextWrapping.NoWrap};
        }
        static Button ActionButton(string title,Action action,Brush color,Brush background){
            var result=new Button{Content=title,FontSize=13,Foreground=color,Background=background,Height=36,
                FontWeight=FontWeights.SemiBold,Padding=new Thickness(14,0,14,0),Cursor=Cursors.Hand};
            var edge=new FrameworkElementFactory(typeof(Border));
            edge.SetValue(Border.CornerRadiusProperty,new CornerRadius(9));
            edge.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            edge.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
            var caption=new FrameworkElementFactory(typeof(ContentPresenter));
            caption.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            caption.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            edge.AppendChild(caption);
            result.Template=new ControlTemplate(typeof(Button)){VisualTree=edge};
            result.Click+=delegate{action();};
            result.MouseEnter+=delegate{if(result.IsEnabled)result.Opacity=.78;};
            result.MouseLeave+=delegate{result.Opacity=result.IsEnabled?1:.50;};
            result.IsEnabledChanged+=delegate{result.Opacity=result.IsEnabled?1:.50;};
            return result;
        }
        readonly Func<int,ApiProfile> lookup;
        readonly Func<ApiProfile,string> save;
        readonly Func<int,string> remove;
        readonly StackPanel form=new StackPanel{Margin=new Thickness(22,15,22,14)};
        readonly TextBox address=Input(2048),model=Input(256);
        readonly PasswordBox password=new PasswordBox{MaxLength=4096};
        readonly CheckBox share=new CheckBox{Content="附带历史与长期记忆",FontSize=14,Foreground=Ink,
            VerticalContentAlignment=VerticalAlignment.Center,Cursor=Cursors.Hand,Margin=new Thickness(0,15,0,3)};
        readonly TextBlock message=Txt("",12.5,Mute),passwordHint=Txt("",12,Mute);
        readonly Button[] tabs=new Button[4];
        readonly Button submit,test,erase;
        readonly TextBlock example=Txt("例如 https://api.example.com/v1",13,ColorBrush("#877B99"));
        CancellationTokenSource checking;
        ApiProfile stored;
        bool initializing,canKeep,closed;
        int slot=-1;

        internal ApiDialog(ApiProfile current,Func<int,ApiProfile> lookup,Func<ApiProfile,string> save,Func<int,string> remove){
            this.lookup=lookup;this.save=save;this.remove=remove;
            Title="小傻龙 · API 设置";
            FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            ShowInTaskbar=false;Background=Brushes.White;ResizeMode=ResizeMode.NoResize;
            UseLayoutRounding=true;WindowStartupLocation=WindowStartupLocation.Manual;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
            var root=new DockPanel{Background=Brushes.White};
            var header=new DockPanel{Margin=new Thickness(22,15,20,14)};
            var icon=new Path{Data=Geometry.Parse("M10 7 L14 3 A5 5 0 0 1 21 10 L17 14 M14 17 L10 21 A5 5 0 0 1 3 14 L7 10 M8 16 L16 8"),
                Stroke=Plum,StrokeThickness=2.1,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                Width=24,Height=24,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            header.Children.Add(new Border{Child=icon,Width=42,Height=42,Background=Lilac,CornerRadius=new CornerRadius(13),
                Margin=new Thickness(0,0,12,0)});
            var title=new StackPanel();
            title.Children.Add(Txt("API 连接",19,Ink,true));
            title.Children.Add(Txt("四组配置独立保存，密钥只用于对应的服务。",12.5,Mute));
            header.Children.Add(title);
            var strip=new Border{Child=header,BorderBrush=Line,BorderThickness=new Thickness(0,0,0,1)};
            DockPanel.SetDock(strip,Dock.Top);root.Children.Add(strip);

            var services=new UniformGrid{Columns=4};
            for(int i=0;i<tabs.Length;i++){
                int k=i;
                var b=ActionButton(Service[i],delegate{if(slot!=k&&checking==null)LoadProfile(k,lookup(k));},Mute,Light);
                b.Margin=new Thickness(2);b.Padding=new Thickness(3,0,3,0);tabs[i]=b;
                services.Children.Add(b);
            }
            form.Children.Add(new Border{Child=services,Background=Light,CornerRadius=new CornerRadius(12),Padding=new Thickness(2)});
            AddField("接口地址",address,addressHint);
            AddField("模型名称",model,modelHint);
            AddField("API 密钥",password,passwordHint);
            InputMethod.SetIsInputMethodEnabled(password,false);
            form.Children.Add(share);
            form.Children.Add(Txt("关闭时只发送本次消息和角色设定。测试不附带聊天记录。",12,Mute));

            var footer=new StackPanel{Margin=new Thickness(22,10,22,15)};
            message.MinHeight=31;
            footer.Children.Add(message);
            var bar=new DockPanel{LastChildFill=false,Margin=new Thickness(0,6,0,0)};
            erase=ActionButton("删除此配置",Erase,Bad,Brushes.Transparent);erase.Padding=new Thickness(0,0,7,0);
            bar.Children.Add(erase);
            submit=ActionButton("保存并启用",Save,Brushes.White,Plum);
            var cancel=ActionButton("取消",Close,Mute,Light);
            test=ActionButton("测试连接",Test,Plum,Lilac);
            foreach(Button b in new[]{submit,cancel,test}){
                DockPanel.SetDock(b,Dock.Right);b.Margin=new Thickness(7,0,0,0);
                bar.Children.Add(b);
            }
            footer.Children.Add(bar);
            var bottom=new Border{Child=footer,BorderBrush=Line,BorderThickness=new Thickness(0,1,0,0)};
            DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
            root.Children.Add(new ScrollViewer{Content=form,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
            Content=root;
            SizeFor(SystemParameters.WorkArea);
            SourceInitialized+=delegate{
                Window host=Owner??this;
                if(Owner!=null)Topmost=Owner.Topmost;
                var bounds=Monitor.FromHandle(new WindowInteropHelper(host).Handle).WorkingArea;
                var src=PresentationSource.FromVisual(host);
                if(src==null||src.CompositionTarget==null)return;
                var tr=src.CompositionTarget.TransformFromDevice;
                SizeFor(new Rect(tr.Transform(new Point(bounds.Left,bounds.Top)),tr.Transform(new Point(bounds.Right,bounds.Bottom))));
            };
            PreviewKeyDown+=delegate(object o,KeyEventArgs e){
                if(e.Key==Key.Escape){e.Handled=true;Close();}
            };
            Closed+=delegate{
                closed=true;
                if(checking!=null)checking.Cancel();
                initializing=true;password.Clear();stored=null;
            };
            address.TextChanged+=delegate{
                UpdateExample();
                if(initializing)return;
                canKeep=false;password.Clear();share.IsChecked=false;
                RefreshKeyHint();ResetMessage();
            };
            model.TextChanged+=delegate{if(!initializing)ResetMessage();};
            password.PasswordChanged+=delegate{
                if(initializing)return;
                canKeep=false;RefreshKeyHint();ResetMessage();
            };
            int first=current!=null&&current.Slot>=0&&current.Slot<tabs.Length?current.Slot:0;
            LoadProfile(first,current??lookup(first));
        }
        readonly TextBlock addressHint=Txt("",12,Mute),modelHint=Txt("",12,Mute);
        void SizeFor(Rect work){
            Width=Math.Min(514,Math.Max(300,work.Width-18));
            Height=Math.Min(560,Math.Max(290,work.Height-18));
            bool compact=Width<435;
            submit.Content=compact?"启用":"保存并启用";
            erase.Content=compact?"删除":"删除此配置";
            foreach(Button button in ((DockPanel)submit.Parent).Children)
                button.Padding=button==erase?new Thickness(0):new Thickness(compact?8:14,0,compact?8:14,0);
            Left=Math.Round(work.Left+(work.Width-Width)*.5);Top=Math.Round(work.Top+(work.Height-Height)*.5);
        }
        void AddField(string label,Control input,TextBlock hint){
            var row=new DockPanel{Margin=new Thickness(1,12,1,5)};
            row.Children.Add(Txt(label,13,Ink,true));
            hint.TextAlignment=TextAlignment.Right;row.Children.Add(hint);
            form.Children.Add(row);
            input.Background=Brushes.Transparent;input.Foreground=Ink;input.FontSize=14;
            input.BorderThickness=new Thickness(0);input.Padding=new Thickness(4,2,4,2);
            input.VerticalContentAlignment=VerticalAlignment.Center;
            input.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            AutomationProperties.SetName(input,label);
            var box=new Border{Background=Brushes.White,BorderBrush=Line,BorderThickness=new Thickness(1.1),
                CornerRadius=new CornerRadius(8),Height=37,Padding=new Thickness(6,0,6,0),Child=input};
            if(input==address){
                box.Child=null;
                example.IsHitTestVisible=false;
                example.Margin=new Thickness(7,0,0,0);
                var combined=new Grid();
                combined.Children.Add(address);combined.Children.Add(example);box.Child=combined;
            }
            input.IsKeyboardFocusWithinChanged+=delegate{box.BorderBrush=input.IsKeyboardFocusWithin?Plum:Line;};
            form.Children.Add(box);
        }
        void UpdateExample(){
            example.Visibility=slot==3&&address.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        }
        void LoadProfile(int next,ApiProfile profile){
            initializing=true;
            slot=next;stored=profile!=null&&profile.Slot==next?profile:null;
            for(int i=0;i<tabs.Length;i++){
                bool active=slot==i;
                tabs[i].Background=active?Plum:Light;
                tabs[i].Foreground=active?Brushes.White:Mute;
                AutomationProperties.SetHelpText(tabs[i],active?"当前选择":"切换服务");
            }
            bool custom=slot==3;
            address.IsReadOnly=!custom;
            address.Foreground=custom?Ink:Mute;
            addressHint.Text=custom?"支持 /v1 或以 /chat/completions 结尾的完整地址":"改地址请选「自定义」";
            address.Text=custom&&stored!=null?stored.Endpoint:Base[slot];
            address.CaretIndex=0;address.ScrollToHome();UpdateExample();
            modelHint.Text=slot==2?"填写本机已安装的模型":"可按服务商提供的名称修改";
            model.Text=stored!=null?stored.Model:slot==0?ApiProfile.OpenAIModel:slot==1?ApiProfile.DeepSeekModel:slot==2?"qwen3:8b":"";
            password.Clear();
            canKeep=stored!=null&&!String.IsNullOrEmpty(stored.Key);
            share.IsChecked=stored!=null&&stored.ShareMemory;
            erase.Visibility=stored==null?Visibility.Collapsed:Visibility.Visible;
            initializing=false;RefreshKeyHint();ResetMessage();
        }
        void RefreshKeyHint(){
            passwordHint.Text=canKeep?"已加密保存，留空沿用":slot==2?"本机服务可留空":"由 Windows 加密保存在本机";
        }
        void ShowMessage(string msg,Brush color){
            message.Foreground=color;message.Text=msg;
        }
        void ResetMessage(){
            ShowMessage(slot==2?"请先启动 Ollama。测试会向本机模型发送一句示例。":
                "测试和对话可能产生 API 费用，保存设置不会发送请求。",Mute);
        }
        ApiProfile Read(){
            if(closed||checking!=null)return null;
            try{
                string secret=password.Password;
                bool reuse=canKeep&&stored!=null&&stored.Slot==slot&&secret.Length==0;
                var profile=ApiProfile.Create(address.Text,model.Text,reuse?stored.Key:secret,share.IsChecked==true,slot);
                if(reuse&&!String.Equals(profile.Endpoint,stored.Endpoint,StringComparison.Ordinal)){
                    canKeep=false;share.IsChecked=false;RefreshKeyHint();
                    ShowMessage("接口地址已变更，请重新填写此服务的密钥。",Bad);return null;
                }
                return profile;
            }catch(InvalidOperationException err){ShowMessage(err.Message,Bad);}
            catch{ShowMessage("请检查地址、模型名称和密钥。",Bad);}
            return null;
        }
        void Save(){
            var p=Read();if(p==null)return;
            try{
                string warning=save(p);
                if(String.IsNullOrEmpty(warning))Close();else ShowMessage(warning,Bad);
            }catch{ShowMessage("保存失败，请检查本机存档目录。",Bad);}
        }
        void Erase(){
            if(checking!=null||closed||stored==null)return;
            if(MessageBox.Show(this,"删除 "+Service[slot]+" 的连接配置和本机保存的密钥？其他服务与聊天记录会保留。",
                "删除此配置",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            try{
                string warning=remove(slot);
                if(String.IsNullOrEmpty(warning))Close();else ShowMessage(warning,Bad);
            }catch{ShowMessage("删除失败，请检查本机存档目录。",Bad);}
        }
        async void Test(){
            if(closed)return;
            if(checking!=null){checking.Cancel();test.IsEnabled=false;return;}
            var p=Read();if(p==null)return;
            var cancel=new CancellationTokenSource();checking=cancel;
            test.Content="停止测试";form.IsEnabled=erase.IsEnabled=submit.IsEnabled=false;
            ShowMessage("正在测试此服务，不发送聊天记录和记忆…",Plum);
            try{
                string reply=await Task.Run(()=>ApiClient.Ask(p,"仅用于测试连接。","请只回复“好”。",cancel.Token,true),cancel.Token);
                cancel.Token.ThrowIfCancellationRequested();
                if(closed)return;
                if(String.IsNullOrWhiteSpace(reply))ShowMessage("未收到回复，请核对模型名称。",Bad);
                else ShowMessage("测试通过，点「保存并启用」使用此服务。",Ok);
            }catch(OperationCanceledException){
                if(!closed)ShowMessage("已停止测试。",Mute);
            }catch(InvalidOperationException err){
                if(!closed)ShowMessage(cancel.IsCancellationRequested?"已停止测试。":err.Message,cancel.IsCancellationRequested?Mute:Bad);
            }catch{
                if(!closed)ShowMessage("测试失败，请检查配置和网络。",Bad);
            }finally{
                checking=null;cancel.Dispose();
                if(!closed){
                    test.Content="测试连接";
                    form.IsEnabled=erase.IsEnabled=submit.IsEnabled=test.IsEnabled=true;
                }
            }
        }
    }
}
