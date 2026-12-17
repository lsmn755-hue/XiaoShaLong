using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Monitor=System.Windows.Forms.Screen;

namespace TwinDragon {
    // The embedded manual is plain text. Do not interpret markup or activate external links.
    internal sealed class GuideWindow : Window {
        sealed class Chapter {
            internal readonly string Name;
            internal readonly List<string> Body=new List<string>();
            internal Chapter(string name){Name=name;}
        }
        readonly List<Chapter> manual=new List<Chapter>(),results=new List<Chapter>();
        readonly StackPanel menu=new StackPanel();
        readonly ScrollViewer side=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        readonly TextBox search=new TextBox{FontSize=14,BorderThickness=new Thickness(0),
            Background=Brushes.Transparent,MaxLength=96,Padding=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center};
        readonly RichTextBox reader=new RichTextBox{IsReadOnly=true,IsReadOnlyCaretVisible=false,IsDocumentEnabled=false,
            BorderThickness=new Thickness(0),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,IsUndoEnabled=false,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Background=Brushes.White};
        static readonly Brush Ink=Tint("#302640"),Muted=Tint("#716583"),Plum=Tint("#653BC0"),
            Mist=Tint("#F9F7FD"),Line=Tint("#E8E3F2"),Lilac=Tint("#EDE5FF"),Mark=Tint("#FFE6A3");
        static Brush Tint(string color){
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));b.Freeze();return b;
        }
        static TextBlock Label(string text,double size,Brush paint,bool bold=false){
            return new TextBlock{Text=text,FontSize=size,Foreground=paint,TextTrimming=TextTrimming.CharacterEllipsis,
                VerticalAlignment=VerticalAlignment.Center,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
        }
        readonly TextBlock count=Label("",12,Muted),title=Label("",22,Ink,true);
        readonly Border field=new Border{Background=Mist,BorderBrush=Line,BorderThickness=new Thickness(1),Height=37,
            CornerRadius=new CornerRadius(10),Padding=new Thickness(10,0,6,0)};
        readonly ColumnDefinition navWidth=new ColumnDefinition();
        string query="";
        int selected=-1;
        Chapter last;
        static void DockItem(DockPanel panel,UIElement item,Dock dock){
            DockPanel.SetDock(item,dock);panel.Children.Add(item);
        }
        static Path Glyph(string data){
            return new Path{Data=Geometry.Parse(data),Width=22,Height=22,Stroke=Plum,StrokeThickness=1.8,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        }
        static Button ButtonFor(FrameworkElement content,string name,Action hit){
            var b=new Button{Content=content,BorderThickness=new Thickness(0),Background=Brushes.Transparent,
                Cursor=Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Stretch};
            var border=new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
            border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
            var label=new FrameworkElementFactory(typeof(ContentPresenter));
            label.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            border.AppendChild(label);b.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
            b.Click+=delegate{hit();};
            b.MouseEnter+=delegate{if(b.Background==Brushes.Transparent)b.Background=Lilac;};
            b.MouseLeave+=delegate{if(b.Background==Lilac)b.Background=Brushes.Transparent;};
            AutomationProperties.SetName(b,name);return b;
        }
        internal GuideWindow(string manualText){
            Title="小傻龙 · 使用指南";FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            UseLayoutRounding=true;Background=Brushes.White;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
            WindowStartupLocation=WindowStartupLocation.Manual;
            Parse(manualText??"");
            var root=new DockPanel{Background=Brushes.White};
            var top=new DockPanel{Margin=new Thickness(19,15,20,15)};
            DockItem(top,new Border{Width=39,Height=39,CornerRadius=new CornerRadius(11),Background=Lilac,
                Child=Glyph("M11 5 Q6 2 1 4 L1 18 Q6 16 11 19 Q16 16 21 18 L21 4 Q16 2 11 5 L11 19"),
                Margin=new Thickness(0,0,11,0)},Dock.Left);
            var find=new DockPanel();var glass=Glyph("M16 9 A7 7 0 1 1 2 9 A7 7 0 1 1 16 9 M14 14 L20 20");
            glass.Margin=new Thickness(0,0,8,0);
            DockItem(find,glass,Dock.Left);
            var clear=ButtonFor(Glyph("M6 6 L16 16 M6 16 L16 6"),"清除搜索",delegate{search.Clear();search.Focus();});
            clear.Width=26;clear.Height=26;clear.Visibility=Visibility.Collapsed;clear.ToolTip="清除搜索";
            DockItem(find,clear,Dock.Right);
            var placeholder=Label("搜索指南   Ctrl + F",13,Muted);
            placeholder.IsHitTestVisible=false;placeholder.Margin=new Thickness(2,0,0,0);
            var input=new Grid();input.Children.Add(placeholder);input.Children.Add(search);
            search.Foreground=Ink;search.CaretBrush=Plum;AutomationProperties.SetName(search,"搜索指南");
            search.TextChanged+=delegate{
                bool any=search.Text.Length>0;
                placeholder.Visibility=any?Visibility.Collapsed:Visibility.Visible;
                clear.Visibility=any?Visibility.Visible:Visibility.Collapsed;
                Filter(search.Text.Trim());
            };
            search.IsKeyboardFocusWithinChanged+=delegate{field.BorderBrush=search.IsKeyboardFocusWithin?Plum:Line;};
            find.Children.Add(input);field.Child=find;DockItem(top,field,Dock.Right);
            top.Children.Add(Label("使用指南",19,Ink,true));
            DockItem(root,new Border{Child=top,BorderBrush=Line,BorderThickness=new Thickness(0,0,0,1)},Dock.Top);
            var grid=new Grid();grid.ColumnDefinitions.Add(navWidth);grid.ColumnDefinitions.Add(new ColumnDefinition());
            var left=new DockPanel();
            count.Margin=new Thickness(21,16,4,9);DockItem(left,count,Dock.Top);
            side.Content=menu;menu.Margin=new Thickness(10,0,10,12);left.Children.Add(side);
            grid.Children.Add(new Border{Child=left,Background=Mist,BorderBrush=Line,BorderThickness=new Thickness(0,0,1,0)});
            var right=new DockPanel{Margin=new Thickness(22,17,6,10)};
            Grid.SetColumn(right,1);
            title.Margin=new Thickness(0,0,12,11);DockItem(right,title,Dock.Top);
            var hint=Label("选中文字后按 Ctrl + C 复制",12,Muted);hint.Margin=new Thickness(0,7,6,0);
            DockItem(right,hint,Dock.Bottom);
            AutomationProperties.SetName(reader,"指南正文");
            right.Children.Add(reader);grid.Children.Add(right);
            root.Children.Add(grid);Content=root;
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key==Key.Escape){e.Handled=true;Close();}
                else if(e.Key==Key.F&&(Keyboard.Modifiers&ModifierKeys.Control)!=0){
                    e.Handled=true;search.Focus();search.SelectAll();
                }else if(e.Key==Key.F3||(search.IsKeyboardFocused&&e.Key==Key.Enter)){
                    e.Handled=true;
                    if(results.Count>0)Read((selected+((Keyboard.Modifiers&ModifierKeys.Shift)!=0?-1:1)+results.Count)%results.Count);
                }
            };
            SizeChanged+=delegate{LayoutFor(ActualWidth);};
            Fit(SystemParameters.WorkArea);
            SourceInitialized+=delegate{
                var reference=Owner??this;
                var source=PresentationSource.FromVisual(reference);
                if(source==null||source.CompositionTarget==null)return;
                var area=Monitor.FromHandle(new WindowInteropHelper(reference).Handle).WorkingArea;
                var tr=source.CompositionTarget.TransformFromDevice;
                Fit(new Rect(tr.Transform(new Point(area.Left,area.Top)),tr.Transform(new Point(area.Right,area.Bottom))));
            };
            Filter("");
        }
        void Fit(Rect area){
            MinWidth=Math.Min(530,Math.Max(320,area.Width-18));MinHeight=Math.Min(345,Math.Max(250,area.Height-18));
            Width=Math.Max(MinWidth,Math.Min(825,area.Width-28));Height=Math.Max(MinHeight,Math.Min(592,area.Height-28));
            Left=Math.Round(area.Left+(area.Width-Width)/2);Top=Math.Round(area.Top+(area.Height-Height)/2);
            LayoutFor(Width);
        }
        void LayoutFor(double w){
            navWidth.Width=new GridLength(w<650?163:196);field.Width=Math.Min(303,Math.Max(118,w-221));
        }
        void Parse(string text){
            Chapter current=null;
            var intro=new List<string>();
            var lines=text.TrimStart('\uFEFF').Replace("\r","").Split('\n');
            foreach(string line in lines){
                string s=line.Trim();if(s=="")continue;
                if(line==lines[0]&&s.StartsWith("小傻龙"))continue;
                if(!Char.IsWhiteSpace(line[0])&&s.Length<=28&&s.IndexOfAny("。；！？、，：".ToCharArray())<0){
                    string name=s.StartsWith("快捷键")?"快捷键":s;
                    current=new Chapter(name);manual.Add(current);
                    if(name!=s)current.Body.Add(s);
                }else if(current!=null)current.Body.Add(s);
                else intro.Add(s);
            }
            if(manual.Count==0)manual.Add(new Chapter("开始使用"));
            manual[0].Body.InsertRange(0,intro);
        }
        bool Match(string s){return s.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;}
        void Filter(string term){
            query=term;results.Clear();menu.Children.Clear();selected=-1;
            foreach(Chapter c in manual){
                if(query!=""&&!Match(c.Name)&&!c.Body.Exists(Match))continue;
                int i=results.Count;results.Add(c);
                var text=Label(c.Name,14,Ink);text.ToolTip=c.Name;
                var b=ButtonFor(text,c.Name,delegate{Read(i);});
                b.Height=37;b.Padding=new Thickness(11,0,9,0);b.Margin=new Thickness(0,2,0,2);
                menu.Children.Add(b);
            }
            count.Text=query==""?"目录   "+results.Count:"匹配 "+results.Count+" 个章节";
            if(results.Count==0){
                title.Text="没有找到相关内容";title.ToolTip=null;
                reader.Document=Page();reader.Document.Blocks.Add(new Paragraph(new Run("试试更短的词，例如“换装”“密钥”或“记忆”。")));
                return;
            }
            Read(Math.Max(0,results.IndexOf(last)));
        }
        FlowDocument Page(){
            return new FlowDocument{PagePadding=new Thickness(0,0,15,0),FontFamily=FontFamily,FontSize=15,
                LineHeight=26,TextAlignment=TextAlignment.Left,Foreground=Ink,Background=Brushes.White};
        }
        void Read(int index){
            if(index<0||index>=results.Count)return;
            selected=index;var chapter=results[index];if(query=="")last=chapter;
            for(int i=0;i<menu.Children.Count;i++){
                var b=(Button)menu.Children[i];bool active=i==index;
                b.Background=active?Plum:Brushes.Transparent;
                var label=(TextBlock)b.Content;label.Foreground=active?Brushes.White:Ink;
                label.FontWeight=active?FontWeights.SemiBold:FontWeights.Normal;
                if(active)side.ScrollToVerticalOffset(Math.Max(0,index*41-41));
            }
            title.Text=chapter.Name;title.ToolTip=chapter.Name;
            var doc=Page();
            bool full=query==""||Match(chapter.Name);
            foreach(string line in chapter.Body){
                if(!full&&!Match(line))continue;
                var para=new Paragraph{Margin=new Thickness(0,0,0,13)};
                int pos=0;
                if(query==""){
                    int gap=line.IndexOf("  ",StringComparison.Ordinal);
                    if(gap>0&&gap<=14){
                        int end=gap;
                        if(chapter.Name=="快捷键"){
                            int wide=line.IndexOf("    ",StringComparison.Ordinal);if(wide>0)end=wide;
                        }
                        para.Inlines.Add(new Run(line.Substring(0,end)){Foreground=Plum,FontWeight=FontWeights.SemiBold});
                        para.Inlines.Add(new Run("   "));pos=end;while(pos<line.Length&&line[pos]==' ')pos++;
                    }
                }else{
                    int hit;
                    while((hit=line.IndexOf(query,pos,StringComparison.OrdinalIgnoreCase))>=0){
                        if(hit>pos)para.Inlines.Add(new Run(line.Substring(pos,hit-pos)));
                        para.Inlines.Add(new Run(line.Substring(hit,query.Length)){Background=Mark,FontWeight=FontWeights.SemiBold});
                        pos=hit+query.Length;
                    }
                }
                if(pos<line.Length)para.Inlines.Add(new Run(line.Substring(pos)));
                doc.Blocks.Add(para);
            }
            reader.Document=doc;reader.ScrollToHome();
        }
    }
}
