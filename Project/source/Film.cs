using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    // A locked ground line, two independent tracking shots. Playback uses the
    // same animation clock, scale, facing, gait speed and textures as the app.
    internal static class Film {
        const int Width=1920, Height=1080, Fps=30;
        const double End=22.5, Floor=898, Tall=770, Ratio=.735;
        const double Tau=2*Math.PI;
        static readonly Brush Milk=Stage.Ink("#FFF9FB"), Frost=Stage.Ink("#E6DEFF"), Gold=Stage.Ink("#FFDFB4");
        static readonly Pen Filament=new Pen(Stage.Ink("#68FFE0BC"),1.25);
        static readonly Pen Trace=new Pen(Stage.Ink("#31DED0FF"),1.0);
        static readonly double[] Cuts={5,10,14,21};
        static readonly string[] Titles={"待机","向右走","向左走","敲键盘","待机"};

        static void PointLight(DrawingContext d,double x,double y,double size,Brush tone){
            Stage.Glow(d,new Point(x,y),2*size,2*size,Color.FromArgb(71,255,203,242));
            Stage.Star(d,x,y,size,tone);
        }
        static void Ridge(DrawingContext d,int layer,double baseY,string tone){
            var geo=new StreamGeometry();
            var rand=new Random(91+layer);
            using(var c=geo.Open()){
                c.BeginFigure(new Point(0,Height),true,true);
                double drift=0;
                for(int i=0;i<=Width;i+=8){
                    double x=i/(double)Width;
                    drift=0.915*drift+(rand.NextDouble()-.5)*4.5;
                    double y=baseY+drift-Math.Pow(2*x-1,2)*88+
                         19*Math.Sin(19*x+layer*2.7)+9*Math.Sin(61*x+layer)+6*Math.Cos(86*x);
                    c.LineTo(new Point(i,y),true,false);
                }
                c.LineTo(new Point(Width,Height),true,false);
            }
            geo.Freeze();d.DrawGeometry(Stage.Ink(tone),null,geo);
        }
        static void PaintSky(DrawingContext d){
            var sky=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
            sky.GradientStops.Add(new GradientStop(Stage.ColorOf("#141835"),0));
            sky.GradientStops.Add(new GradientStop(Stage.ColorOf("#343366"),.38));
            sky.GradientStops.Add(new GradientStop(Stage.ColorOf("#6E609D"),.61));
            sky.GradientStops.Add(new GradientStop(Stage.ColorOf("#BE90BE"),.725));
            sky.GradientStops.Add(new GradientStop(Stage.ColorOf("#342B62"),.81));
            sky.GradientStops.Add(new GradientStop(Stage.ColorOf("#191832"),1));
            d.DrawRectangle(sky,null,new Rect(0,0,Width,Height));
            Stage.Glow(d,new Point(180,335),968,662,Color.FromArgb(63,101,177,255));
            Stage.Glow(d,new Point(1540,459),805,576,Color.FromArgb(60,172,110,236));
            Stage.Glow(d,new Point(737,754),1110,216,Color.FromArgb(148,255,185,162));
            Random rand=new Random(912);
            for(int i=0;i<250;i++){
                double x=rand.NextDouble()*Width,y=rand.NextDouble()*690;
                if(y<180&&Math.Abs(x-960)<242)continue;
                double s=.6+1.3*rand.NextDouble();
                d.DrawEllipse(Glint[13+(int)(33*rand.NextDouble())],null,new Point(x,y),s,s);
            }
            // A thin crescent and an oblique orbit in the upper left.
            Stage.Glow(d,new Point(208,160),183,183,Color.FromArgb(80,255,221,198));
            d.PushTransform(new RotateTransform(-17,208,160));
            d.DrawEllipse(null,Trace,new Point(208,160),272,68);
            d.DrawEllipse(null,Trace,new Point(208,160),218,54);
            PointLight(d,361,199,9,Gold);
            d.Pop();
            var moon=Geometry.Parse("M217,104 C145,112 145,214 218,218 C249,221 274,193 274,174 C239,214 166,159 217,104 Z");
            d.DrawGeometry(new LinearGradientBrush(Stage.ColorOf("#FFF4CD"),Stage.ColorOf("#F8DADB"),65),null,moon);
            PointLight(d,245,137,15,Gold);
            PointLight(d,259,119,5,Milk);
            // A few strands of mist between the foothills.
            for(int i=0;i<23;i++){
                Stage.Glow(d,new Point(rand.NextDouble()*Width,565+rand.NextDouble()*187),
                    96+rand.NextDouble()*417,3+rand.NextDouble()*26,Color.FromArgb(26,250,210,238));
            }
            Ridge(d,0,733,"#93806EA4");Ridge(d,1,768,"#B5494677");Ridge(d,2,796,"#E933315D");
            var water=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
            water.GradientStops.Add(new GradientStop(Stage.ColorOf("#574E87"),0));
            water.GradientStops.Add(new GradientStop(Stage.ColorOf("#393661"),.35));
            water.GradientStops.Add(new GradientStop(Stage.ColorOf("#171733"),1));
            d.DrawRectangle(water,null,new Rect(0,806,Width,Height-806));
            Stage.Glow(d,new Point(840,803),1656,61,Color.FromArgb(65,232,181,228));
            for(int i=0;i<2;i++){
                double x=Width*(i==0?.265:.735);
                Stage.Glow(d,new Point(x,Floor-78),520,270,Color.FromArgb(67,190,144,249));
                Stage.Glow(d,new Point(x,Floor),407,42,Color.FromArgb(85,175,159,255));
            }
            // Fixed ornamental typography remains outside the character bounds.
            Stage.Center(d,Stage.Label("小 傻 龙",50,Milk,true),960,61);
            foreach(int sign in new[]{-1,1}){
                PointLight(d,960+sign*144,64,10,Gold);
                d.DrawLine(Filament,new Point(960+sign*163,64),new Point(960+sign*241,64));
            }
            for(int i=0;i<2;i++){
                double x=Width*(i==0?.265:.735);
                Stage.Center(d,Stage.Label(i==0?"Q 版":"正常版",36,Milk,true),x,1001);
                foreach(int side in new[]{-1,1}){
                    Stage.Star(d,x+side*91,1003,8,Gold);
                    d.DrawLine(Trace,new Point(x+side*106,1003),new Point(x+side*187,1003));
                }
            }
        }
        static void Night(DrawingContext d,double t){
            for(int i=0;i<37;i++){
                double x=41+(i*587)%1847,y=38+(i*311)%626;
                if(y<190&&Math.Abs(x-960)<250)continue;
                double p=.5+.5*Math.Sin(Tau*(i*.38+t*(3+i%5)/End));
                PointLight(d,x,y,(1.4+i%6)*(.47+.79*p),i%5==0?Gold:Frost);
            }
        }
        // Ripples at the baseline travel at precisely the world velocity of a
        // planted boot. The distant horizon travels slower by perspective.
        static void Water(DrawingContext d, double x,double scale,double travel,double t,bool big){
            double dist=scale*Player.Speed(big)*travel;
            double width=924;
            for(int i=0;i<107;i++){
                double z=(i*139%271)/271.0;
                double y=810+z*z*159;
                double depth=(y-806)/(Floor-806);
                double h=.5+depth*.75;
                double dx=(i*73.07+(big?73:107)-dist*depth)/width;
                dx=(dx-Math.Floor(dx))-.5;
                double alpha=Stage.Smooth((.49-Math.Abs(dx))*7)*(.64+.23*Math.Sin(i*1.3+t*Tau*5/End));
                if(alpha<.02)continue;
                double xx=x+dx*width,wide=(8+i*79%74)*(.28+depth*.60);
                d.DrawEllipse(Haze[(int)(alpha*63)],null,new Point(xx,y),wide,h);
                if(i%9==0)Stage.Star(d,xx,y,3.5+depth*3,Glint[(int)(alpha*63)]);
            }
            double scroll=dist%139;
            for(int j=-4;j<=4;j++){
                double dx=j*139-scroll;
                if(Math.Abs(dx)>420)continue;
                double a=.81*Stage.Smooth((418-Math.Abs(dx))/117);
                d.DrawEllipse(Light[(int)(a*63)],null,new Point(x+dx,Floor+1),49,1);
                if(a>.025)PointLight(d,x+dx,Floor,7*a,Gold);
            }
        }
        static Brush[] Levels(string code){
            Brush[] steps=new Brush[64];
            for(int i=0;i<64;i++){
                var c=Stage.ColorOf(code);
                c.A=(byte)(c.A*i/63);steps[i]=new SolidColorBrush(c);steps[i].Freeze();
            }
            return steps;
        }
        static readonly Brush[] Haze=Levels("#32E5D6FF"),Light=Levels("#4EECE1FF"),Glint=Levels("#FFE6DEFF");
        static void Change(DrawingContext d,double x,double h,double fade){
            if(fade<.002)return;
            Stage.Glow(d,new Point(x,Floor-h*.43),h*.41,h*.53,Color.FromArgb((byte)(128*fade),216,177,255));
            for(int j=0;j<12;j++){
                double angle=Tau*(j/12.0+0.07*fade);
                double r=h*(.34-.12*fade);
                double a=x+r*Math.Cos(angle),b=Floor-h*.42+r*Math.Sin(angle);
                PointLight(d,a,b,fade*(6+(j%4)*3),j%2==0?Gold:Milk);
            }
            PointLight(d,x,Floor-h*.42,fade*53,Milk);
        }
        static void Render(DrawingContext d,double t){
            int section=0;
            double turn=0;
            foreach(double cut in Cuts){
                if(t>=cut)section++;
                turn=Math.Max(turn,Stage.Smooth(1-Math.Abs(cut-t)/.17));
            }
            int dir=section==2?-1:1;
            Act act=section==1||section==2?Act.Walk:section==3?Act.Type:Act.Idle;
            double time=section==0?t:t-Cuts[section-1];
            double travel=t<=5?0:t<=10?t-5:t<=14?15-t:1;
            Night(d,t);
            if(turn>0)d.PushOpacity(1-turn);
            Stage.Center(d,Stage.Label(Titles[section],31,Gold),960,131);
            if(turn>0)d.Pop();
            for(int i=0;i<2;i++){
                bool big=i==1;
                double x=Width*(big?.735:.265),h=Tall*(big?1:Ratio);
                Water(d,x,h,travel,t,big);
                if(turn<.999){
                    if(turn>0)d.PushOpacity(1-turn);
                    Player.Draw(d,act,big,time,x,Floor,h,dir);
                    if(turn>0)d.Pop();
                }
                Change(d,x,h,turn);
            }
        }
        internal sealed class Renderer {
            readonly DrawingVisual scene=new DrawingVisual();
            readonly RenderTargetBitmap sky=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
            readonly RenderTargetBitmap output=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
            internal Renderer(){
                RenderOptions.SetBitmapScalingMode(scene,BitmapScalingMode.HighQuality);
                using(var d=scene.RenderOpen())PaintSky(d);
                sky.Render(scene);sky.Freeze();
            }
            internal RenderTargetBitmap Frame(double t){
                using(var d=scene.RenderOpen()){
                    d.DrawImage(sky,new Rect(0,0,Width,Height));
                    Render(d,t);
                }
                output.Render(scene);return output;
            }
        }
        internal static void Export(string ffmpeg,string absoluteOutputPath){
            var r=new Renderer();
            var start=new ProcessStartInfo(ffmpeg,"-hide_banner -loglevel error -y -nostdin -f rawvideo -pixel_format bgra -video_size "+Width+"x"+Height+
                " -framerate "+Fps+" -i pipe:0 -an -vf scale=out_color_matrix=bt709 -colorspace bt709 -color_trc bt709 -color_primaries bt709 -pix_fmt yuv420p -c:v libx264 -threads 4 -preset veryfast -crf 16 -movflags +faststart \""+absoluteOutputPath+"\"")
                {UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true};
            using(var p=Process.Start(start)){
                try{
                    byte[] pixels=new byte[Width*Height*4];
                    var pipe=p.StandardInput.BaseStream;
                    for(int i=0;i<(int)(End*Fps);i++){
                        r.Frame(i/(double)Fps).CopyPixels(pixels,Width*4,0);
                        pipe.Write(pixels,0,pixels.Length);
                    }
                } finally {p.StandardInput.Close();}
                p.WaitForExit();
                if(p.ExitCode!=0)throw new IOException("Video encoding failed ("+p.ExitCode+").");
            }
        }
    }
}
