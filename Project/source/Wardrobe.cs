using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Globalization;

namespace TwinDragon {
    sealed partial class Companion {
        const string ClosetFormat="TwinDragon/Wardrobe/1";
        Outfit chosen=Outfit.Pearl;
        bool autoPajamas=true,closetOpen;
        double shimmerAt=-10;
        string WardrobePath {get{return String.IsNullOrEmpty(homeDir)?null:Path.Combine(homeDir,"wardrobe.txt");}}
        void Wear(Outfit outfit,bool pajamas){
            chosen=outfit;autoPajamas=pajamas;
            Player.Dress=chosen;
            Drowsy.Dress=pajamas?Outfit.Dream:chosen;
            figure.InvalidateVisual();
        }
        void LoadWardrobe(){
            Wear(Outfit.Pearl,true);
            try{
                string path=WardrobePath;
                if(!File.Exists(path)||new FileInfo(path).Length>1024)return;
                var lines=File.ReadAllLines(path);
                int n;
                if(lines.Length==3&&lines[0]==ClosetFormat&&
                    int.TryParse(lines[1],NumberStyles.None,CultureInfo.InvariantCulture,out n)
                    &&Enum.IsDefined(typeof(Outfit),n)&&(lines[2]=="0"||lines[2]=="1"))
                    Wear((Outfit)n,lines[2]=="1");
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        bool SaveWardrobe(){
            string temp=null;
            try{
                string path=WardrobePath;
                if(path==null)return false;
                Directory.CreateDirectory(homeDir);
                bool existing=File.Exists(path);
                if(existing){
                    if(new FileInfo(path).Length>1024)return false;
                    using(var r=File.OpenText(path))if(r.ReadLine()!=ClosetFormat)return false;
                }
                temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                File.WriteAllLines(temp,new[]{ClosetFormat,((int)chosen).ToString(CultureInfo.InvariantCulture),autoPajamas?"1":"0"});
                if(existing)File.Replace(temp,path,null);else File.Move(temp,path);
                return true;
            }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
            finally{if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        bool closetQueued;
        void QueueWardrobe(){
            if(closetQueued||closetOpen)return;
            closetQueued=true;
            Dispatcher.BeginInvoke(new Action(delegate{
                closetQueued=false;
                if(!menu&&!closed&&!down&&!closetOpen)OpenWardrobe();
            }));
        }
        void OpenWardrobe(){
            if(closetOpen||down||closed)return;
            clickDelay.Stop();pendingHead=false;
            closetOpen=true;StopFrames();
            try{
                var view=new Closet(chosen,journey.Large,autoPajamas,delegate(Outfit outfit,bool pajamas){
                    Wear(outfit,pajamas);
                    bool saved=SaveWardrobe();
                    bool later=NightActive&&pajamas&&chosen!=Outfit.Dream;
                    if(pref.Effects&&!later)shimmerAt=Now;
                    string name=Closet.NameOf(chosen);
                    Tip(!saved?"已换好，设置仅本次生效":later?"醒来就穿"+name:"换好啦 · "+name,2.6);
                });
                view.Owner=panel!=null&&panel.IsVisible?(Window)panel:this;
                view.ShowDialog();
            }finally{
                closetOpen=false;last=Now;RefreshDesktop();
                if(!closed){figure.InvalidateVisual();Frames();}
            }
        }
        void PaintShimmer(DrawingContext dc,double x,double floor,double h,double phase,double now){
            double t=(now-shimmerAt)/.82;
            if(t<0||t>=1||!pref.Effects)return;
            h*=phase>.5?1:Stage.Ratio;
            if(NightActive)h*=NightHeight(phase>.5);
            else if(DayVisible?DaySitting:act==Act.Type)h*=phase>.5?.73:.84;
            for(int i=0;i<15;i++){
                double s=(t-(i%5)*.064)/.74;
                if(s<=0||s>=1)continue;
                double a=Math.Sin(s*Math.PI),dir=i%2==0?1:-1;
                double cx=x+dir*h*(.18+.11*Math.Sin(i*6.87)+.075*s);
                double cy=floor-h*(.07+(i*7%15)*.049+.19*s);
                double r=h*(.017+.016*(i%3))*a;
                Stage.Glow(dc,new Point(cx,cy),r*1.6,r*1.6,Color.FromArgb(120,252,215,148));
                Stage.Star(dc,cx,cy,r,i%3==2?Brushes.LightGoldenrodYellow:Brushes.White);
            }
        }
    }
}
