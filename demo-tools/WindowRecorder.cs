// A window capture harness for the 4.0 desktop app. No access to chats or API keys.
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;
namespace TwinDragon {
  sealed partial class Companion {
    static T FindChild<T>(DependencyObject d,string label) where T:FrameworkElement {
      T a=d as T;
      if(a!=null && AutomationProperties.GetName(a)==label) return a;
      for(int i=0;i<VisualTreeHelper.GetChildrenCount(d);i++) {
        var q=FindChild<T>(VisualTreeHelper.GetChild(d,i),label);
        if(q!=null)return q;
      }
      return null;
    }
    static void PressCard(Closet w,string label) {
      var b=FindChild<Button>(w,label);
      if(b==null) throw new Exception("Control unavailable: "+label);
      Console.WriteLine("Invoking "+AutomationProperties.GetName(b));
      b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
    }
    static void Frame(FrameworkElement elem,string name,double scale) {
      elem.UpdateLayout();
      int w=(int)Math.Round(elem.ActualWidth*scale), h=(int)Math.Round(elem.ActualHeight*scale);
      if(w<100 || h<100)throw new Exception("Window layout not ready");
      var img=new RenderTargetBitmap(w,h,96*scale,96*scale,PixelFormats.Pbgra32);
      img.Render(elem);
      var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));
      using(var fs=File.Create(name))enc.Save(fs);
      img.Clear();
    }
    [STAThread] public static int Main() {
      RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
      var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
      var data=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"XslDemo-"+Guid.NewGuid().ToString("N"))).FullName;
      var p=new Companion(null,data);
      Directory.CreateDirectory("frames");
      var timer=new DispatcherTimer(DispatcherPriority.Background);
      int n=0;
      p.Loaded+=delegate {
        p.hintEnd=0;
        p.pref.Zoom=175;
        p.Place(new Point(470,675),new Rect(0,0,1080,1080));
        p.SelectMode(Rest,false);
        p.dayTimer.Stop();
        p.chatter.Stop();
        Console.WriteLine("Window ready - "+p.Title);
        timer.Interval=TimeSpan.FromMilliseconds(18);
        timer.Start();
      };
      timer.Tick+=delegate {
        timer.Stop();
        try {
          p.captureTime=(n+1)/30.0;
          var w=p.OwnedWindows.OfType<Closet>().FirstOrDefault(x=>x.IsVisible);
          if(n==7) p.Care("pet");
          if(n==69) p.CareClick(true);
          if(n==125) p.QueueWardrobe();
          if(n==157) PressCard(w,"实验室白大褂");
          if(n==194) PressCard(w,"代码连帽衫");
          if(n==232) {PressCard(w,"穿上这套");w=null;}
          if(n==291) p.SelectMode(Work,true);
          if(n==378) p.Care("sleep");
          if(n==475) p.Care("pet");
          if(n==115 && !p.BigForm) throw new Exception("Form switch failed");
          if(n==280 && Closet.NameOf(p.chosen)!="代码连帽衫") throw new Exception("Wardrobe failed");
          if(n==366 && p.act!=Act.Type)throw new Exception("Work action unavailable");
          if(n==490 && !p.IsSleeping)throw new Exception("Sleep action unavailable");
          if(n>=126 && n<232 && w==null) throw new Exception("Wardrobe window missed at "+n);
          var fileName=Path.Combine("frames",n.ToString("0000")+".png");
          if(w!=null) {
            w.UpdateLayout();
            Frame((FrameworkElement)w.Content,fileName,1.35);
          } else {
            p.Tick(null,EventArgs.Empty);
            p.figure.InvalidateVisual();p.UpdateLayout();
            Frame(p.figure,fileName,1.7);
          }
          if(n%60==0) Console.WriteLine("Captured "+n+" / 540");
          n++;
          if(n==540) {p.Close();app.Shutdown(0);} else timer.Start();
        } catch(Exception ex) { Console.Error.WriteLine(ex.ToString());app.Shutdown(1); }
      };
      return app.Run(p);
    }
  }
}
