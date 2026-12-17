using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    // There is one reversible timeline. Neither a fade out nor a second tap
    // starts a new clock. Traversing it backwards cannot leave a stale image.
    sealed class Journey {
        internal const double Duration = 0.60;
        internal double Phase {get;private set;}
        internal bool Large {get;private set;}
        internal bool Moving {get {return Phase!=(Large?1.0:0.0);}}
        internal Journey(bool large){Select(large,true);}
        internal void Select(bool large,bool instant) {
            Large=large;
            if(instant)Phase=large?1:0;
        }
        internal void Advance(double seconds) {
            double dt=Math.Max(0,seconds)/Duration;
            Phase=Large?Math.Min(1,Phase+dt):Math.Max(0,Phase-dt);
            if(Phase<1e-8)Phase=0;if(Phase>1-1e-8)Phase=1;
        }
    }
    sealed class Stage {
        internal const double Ratio=0.735;
        internal static readonly Typeface UI=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
        internal static readonly Typeface Bold=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        static readonly CultureInfo Zh=CultureInfo.GetCultureInfo("zh-CN");
        internal static Color ColorOf(string str) { return (Color)ColorConverter.ConvertFromString(str); }
        internal static SolidColorBrush Ink(string str){
            var b=new SolidColorBrush(ColorOf(str));b.Freeze();return b;
        }
        internal static double Smooth(double t) { t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t); }
        internal static FormattedText Label(string value, double size,Brush color,bool bold=false){
            return new FormattedText(value,Zh,FlowDirection.LeftToRight,bold?Bold:UI,size,color,1.0);
        }
        internal static void Center(DrawingContext d,FormattedText f,double x,double y){
            d.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
        }
        internal static void Glow(DrawingContext d,Point o,double w,double h,Color a) {
            var b=new RadialGradientBrush(a,Color.FromArgb(0,a.R,a.G,a.B));b.Freeze();d.DrawEllipse(b,null,o,w,h);
        }
        static Geometry MakeStar() {
            var sg=Geometry.Parse("M0,-1 Q0.095,-0.12 0.7,0 Q0.095,0.12 0,1 Q-0.095,0.12 -0.7,0 Q-0.095,-0.12 0,-1 Z");
            sg.Freeze();return sg;
        }
        static readonly Geometry star=MakeStar();
        static readonly Brush pearl=Ink("#FFFEFB"),gold=Ink("#FFE4AA"),violet=Ink("#E3C5FF");
        internal static void Star(DrawingContext d,double x,double y,double r,Brush ink) {
            if(r<0.1)return;
            d.PushTransform(new MatrixTransform(r,0,0,r,x,y));
            d.DrawGeometry(ink,null,star);d.Pop();
        }
        static void Ribbon(DrawingContext d,double x,double y,double h,double radius,double p,double amount,int side) {
            var curve=new StreamGeometry();
            Point lead=new Point();
            using(var c=curve.Open()){
                for(int j=0;j<=30;j++) {
                    double q=j/30.0;
                    double angle=(p*1.8+q*0.82+side)*Math.PI;
                    lead=new Point(x+radius*Math.Cos(angle)*(0.84+q*0.16),y+radius*0.19*Math.Sin(angle)+h*0.22*(0.50-q));
                    if(j==0)c.BeginFigure(lead,false,false); else c.LineTo(lead,true,true);
                }
            }
            curve.Freeze();
            d.PushOpacity(amount);
            d.DrawGeometry(null,new Pen(Ink("#5CB28CF8"),h*0.013),curve);
            d.DrawGeometry(null,new Pen(side==0?pearl:gold,h*0.0036),curve);
            Star(d,lead.X,lead.Y,h*0.030,pearl);
            d.Pop();
        }
        internal void Draw(DrawingContext d,double x,double floor,double h,double phase,Act act,double time,int dir){
            double pulse=4*phase*(1-phase);
            bool big=phase>=0.5;
            double height=big?h:h*Ratio;
            double shine=Math.Pow(pulse,5);
            double lift=0.365+phase*0.18;
            var center=new Point(x,floor-h*lift);
            if(shine>0.003) {
                d.PushOpacity(shine);
                Glow(d,center,h*0.40,h*0.49,Color.FromArgb(182,163,134,255));
                Glow(d,center,h*0.27,h*0.38,Color.FromArgb(217,251,237,255));
                d.Pop();
            }
            // The original artwork is never stretched between body shapes.
            double alpha=Smooth(Math.Abs(phase-0.5)/0.235);
            if(alpha>0) {
                d.PushOpacity(alpha);
                Player.Draw(d,act,big,time,x,floor,height,dir);
                d.Pop();
            }
            if(pulse<0.001)return;
            double s=pulse*pulse;
            double radius=h*(0.12+0.215*pulse);
            for(int side=0;side<2;side++) Ribbon(d,x,floor-h*(0.17+phase*0.56),h,radius,phase,s,side);
            for(int j=0;j<25;j++) {
                double a=j*2.3999632297+phase*0.81;
                double y=0.10+0.69*((j*47+13)%101)/101.0;
                double u=x+Math.Cos(a)*radius*(0.51+(j%6)*0.087);
                double v=floor-h*(y+0.11*(phase-0.4)+Math.Sin(a)*0.049);
                double r=h*(0.007+(j%4)*0.005)*(0.7+0.30*Math.Cos(phase*11.0+j))*s;
                Star(d,u,v,r,j%4==0?gold:j%4==1?violet:pearl);
            }
            if(shine>0.001) {
                d.PushOpacity(shine);
                Glow(d,center,h*0.145,h*0.19,Color.FromArgb(222,255,238,191));
                Star(d,center.X,center.Y,h*0.120*shine,pearl);
                Star(d,center.X+h*0.073,center.Y-h*0.089,h*0.04*shine,gold);
                d.Pop();
            }
        }
        internal static void Hint(DrawingContext d,string caption,double x,double y,double alpha,double k=1){
            if(alpha<=0)return;
            var f=Label(caption,12.5*k,Ink("#4E3B73"),true);
            double w=f.Width+42*k, h=32*k;
            d.PushOpacity(Math.Min(1,alpha));
            Rect box=new Rect(x-w/2,y-h/2,w,h);
            d.DrawRoundedRectangle(Ink("#26A587DC"),null,new Rect(box.X,box.Y+2*k,w,h),h/2,h/2);
            d.DrawRoundedRectangle(Ink("#FBFFF9FF"),new Pen(Ink("#DFCFF3"),k),box,h/2,h/2);
            Star(d,box.Left+16*k,y,7*k,Ink("#8F63D2"));
            Center(d,f,x+7*k,y); d.Pop();
        }
    }
}

