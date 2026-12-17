using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    sealed partial class Companion {
        static void Require(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
        static void TraceLoop(Companion pet,bool big){
            pet.pref.Large=big;pet.journey.Select(big,true);
            pet.pref.Effects=true;
            var area=new Rect(-200,10,1536,780);
            pet.Place(new Point(700,770),area);
            pet.SelectMode(West,true);pet.Animate(.14);pet.Animate(.14);
            double start=pet.Left;
            double h=pet.StepHeight;
            int samples=big?66:60;
            for(int i=0;i<samples;i++){
                pet.Animate(1.0/60.0);
                double expected=start-h*Player.Distance(big,(i+1)/60.0);
                Require(Math.Abs(pet.Left+pet.subpixel-expected)<.002,"wrong step distance");
                Require(Math.Abs(pet.Left-expected)<=.501,"pixel rounding error");
                if(i==11){
                    double p=pet.phaseTime/Player.Period(big);
                    pet.Switch(!big);
                    Require(Math.Abs(pet.phaseTime/Player.Period(!big)-p)<.0001,"changed gait on switch");
                    pet.Switch(big);
                    pet.journey.Advance(1);
                }
            }
            for(int i=0;i<1200;i++)pet.Animate(1.0/60);
            Require(pet.act==Act.Idle && Math.Abs(pet.Left-area.Left)<.501,"west boundary");
            pet.SelectMode(East,true);
            for(int i=0;i<1800;i++)pet.Animate(1.0/60);
            Require(pet.act==Act.Idle&&Math.Abs(pet.Left+pet.layout.W-area.Right)<.501,"east boundary");
            pet.SelectMode(Work,true);
            for(int i=0;i<100;i++)pet.Animate(1.0/60);
            Require(pet.act==Act.Type,"type");
            pet.Pause();double time=pet.phaseTime;pet.Tick(null,EventArgs.Empty);
            Require(time==pet.phaseTime,"paused clock");pet.Pause();
            pet.SelectMode(Roam,true);
            int mask=0;
            for(int i=0;i<7000;i++){
                pet.Animate(1.0/60);
                mask|=1<<(int)pet.act;
                Require(pet.Left>=area.Left-.501 && pet.Left+pet.layout.W<=area.Right+.501,"offscreen");
            }
            Require(mask==7,"missing action");
            Console.WriteLine("walk, switch, edges, pause & auto passed ({0})",big?"normal":"Q");
        }
        static void RenderAll(bool big){
            var bmp=new RenderTargetBitmap(374,350,96,96,PixelFormats.Pbgra32);
            var v=new DrawingVisual();var pix=new byte[374*350*4];
            RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
            foreach(Act a in new[]{Act.Idle,Act.Walk,Act.Type}){
                int n=a==Act.Type?120:a==Act.Walk?(big?66:60):150;
                for(int i=0;i<n;i++){
                    double time=i/(a==Act.Idle?9.0:a==Act.Walk?60.0:30.0);
                    using(var d=v.RenderOpen()){
                        Player.Draw(d,a,big,time,187,336,312,i%2==0?-1:1);
                    }
                    bmp.Clear();bmp.Render(v);bmp.CopyPixels(pix,374*4,0);
                    int count=0;
                    for(int j=3;j<pix.Length;j+=4)if(pix[j]>42){
                        int x=(j/4)%374,y=(j/4)/374;
                        Require(x>0 && x<373 && y>0 && y<349,"edge "+a+" #"+i);count++;
                    }
                    Require(count>7000,"empty "+a+" #"+i);
                }
                Console.WriteLine("rendered {0} frames of {1} ({2})",n,a,big?"normal":"Q");
            }
        }
        [STAThread] static int Main(string[] args){
            try{
                string wd=Path.Combine(Path.GetTempPath(),"TwinDragonTest-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(wd);
                try{
                    var p=new Companion(null,wd);
                    foreach(bool big in new[]{false,true})TraceLoop(p,big);
                    p.pref.Zoom=170;p.pref.Large=true;p.pref.Mode=Work;p.Save();
                    var loaded=Preferences.Load(Path.Combine(wd,Preferences.Name));
                    Require(loaded.Zoom==170&&loaded.Large&&loaded.Mode==Work&&loaded.Placed,"saving");
                    p.VerifyDay(wd);
                    p.VerifyWardrobe(wd);
                    p.VerifyApi(wd);
                    p.VerifyApiFlow(wd);
                    p.VerifyDesktop(wd);
                    p.Close();
                    foreach(bool big in new[]{false,true})RenderAll(big);
                    foreach(var area in new[]{new Rect(0,0,1366,728),new Rect(-1920,0,1920,1080),new Rect(0,0,540,380)}){
                        for(int z=60;z<=180;z+=10){
                            var l=new Layout(z,area);var r=l.Position(-99999,99999,area);
                            Require(area.Contains(r),"work area");
                        }
                    }
                    Console.WriteLine("restore, DPI layouts and render tests passed");
                }finally{
                    string path=Path.Combine(wd,Preferences.Name);
                    if(File.Exists(path))File.Delete(path);
                    var options=Path.Combine(wd,"companion.txt");
                    if(File.Exists(options))File.Delete(options);
                    Directory.Delete(wd);
                }
                return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}