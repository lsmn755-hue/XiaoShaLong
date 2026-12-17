using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    // Analytic stance/swing solver for a two-step, right-facing stride.
    // All lengths here are in thousandths of the standing body height.
    internal sealed class Walk {
        internal static double Stride(bool big){return big?500.0:372.0;}
        internal static double Period(bool big){return big?1.10:1.00;}
        const double Tau=2*Math.PI;
        static double Rad(double d){return d*Math.PI/180;}
        static double Smooth(double u){u=Math.Max(0,Math.Min(1,u));return u*u*(3-2*u);}
        static double Ramp(double a,double b,double t){return Smooth((t-a)/(b-a));}
        static double Sq(double u){return u*u;}
        sealed class Art {
            internal BitmapSource Head,Body,Arm,FarArm,Hair,Wing,Train,Lining,Tail,Boot,FarBoot;
            static BitmapSource Cut(BitmapSource atlas,int cell,bool shade) {
                int left=(cell%3)*418,top=(cell/3)*418;
                int w=Math.Min(418,atlas.PixelWidth-left),h=Math.Min(418,atlas.PixelHeight-top);
                byte[] data=new byte[w*h*4];
                atlas.CopyPixels(new Int32Rect(left,top,w,h),data,w*4,0);
                for(int j=0;j<data.Length;j+=4){
                    int a=data[j+3];
                    data[j+3]=(byte)(a<76?0:a<155?(a-76)*155/79:a>=240?255:a);
                    if(shade){
                        data[j]=(byte)(data[j]*0.935);
                        data[j+1]=(byte)(data[j+1]*0.84);
                        data[j+2]=(byte)(data[j+2]*0.86);
                    }
                }
                var b=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,data,w*4);
                var img=new FormatConvertedBitmap(b,PixelFormats.Pbgra32,null,0);
                img.Freeze();return img;
            }
            internal Art(bool big,Outfit dress) {
                string resource=big?"WalkN.png":"WalkQ.png";
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)){
                    if(stream==null)throw new FileNotFoundException(resource);
                    var src=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    var atlas=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
                    Head=Cut(atlas,0,false);
                    Arm=Cut(atlas,2,false);
                    Hair=Cut(atlas,3,false);Wing=Cut(atlas,4,false);
                    Tail=Cut(atlas,6,false);
                    Boot=Cut(atlas,7,false);FarBoot=Cut(atlas,7,true);
                    if(dress==Outfit.Pearl){
                        Body=Cut(atlas,1,false);FarArm=Cut(atlas,2,true);
                        Train=Cut(atlas,5,false);Lining=Cut(atlas,5,true);
                    }else{
                        var outfit=new WalkClothes(big,dress);
                        Body=outfit.Torso();
                        Arm=outfit.Sleeve(Arm);
                        FarArm=WalkClothes.Shadow(Arm);
                        Head=outfit.Ribbon(Head);
                    }
                }
            }
        }
        readonly Art[] art=new Art[2];
        readonly Outfit outfit;
        internal Walk():this(Outfit.Pearl){}
        internal Walk(Outfit dress){outfit=dress;}
        static void Segment(DrawingContext dc,BitmapSource img,double px,double py,double x,double y,double sx,double sy,double angle) {
            double sn=Math.Sin(Rad(angle)),cs=Math.Cos(Rad(angle));
            dc.PushTransform(new MatrixTransform(cs*sx,sn*sx,-sn*sy,cs*sy,x-cs*sx*px+sn*sy*py,y-sn*sx*px-cs*sy*py));
            dc.DrawImage(img,new Rect(0,0,img.PixelWidth,img.PixelHeight));dc.Pop();
        }
        struct Leg {
            public Point Sole,Ankle,Knee,Hip;public double Angle;
        }
        // Convex support envelopes measured once on each boot.  Using the
        // heel, ball and curved toe accounts for the heel's elevation
        // relative to the forefoot when the shoe rotates.
        static double Support(bool big,double a){
            double s=Math.Sin(a),c=Math.Cos(a);
            if(big){
                if(a<0)return Math.Max(-9*s-2.14*c,34.18*s);
                return Math.Max(Math.Max(59.37*s,65.54*s-.534*c),
                    Math.Max(68.62*s-1.068*c,Math.Max(73.25*s-2.136*c,76.33*s-3.204*c)));
            }
            if(a<0)return Math.Max(-7.5*s-2.7*c,39.03*s+2.16*c);
            return Math.Max(Math.Max(54.54*s+2.16*c,60.23*s+1.62*c),
                Math.Max(63.85*s+1.08*c,Math.Max(70.05*s,Math.Max(72.12*s-.54*c,73.67*s-1.08*c))));
        }
        static Leg Solve(bool big,double t,double offset) {
            double progress=Math.Max(0,(t-.55)/.45);
            double contactX=(.248-t+Smooth(progress))*Stride(big);
            double lift=(big?49:39)*Sq(Math.Sin(Math.PI*progress));
            // Rock about the heel on landing, then about the toe on push-off.
            // A linear countertranslation during stance locks the support foot.
            double pitch=-7*(1-Ramp(0,.095,t))+26*(Ramp(.415,.625,t)-Ramp(.655,.843,t))-7*Ramp(.816,.956,t);
            double a=Rad(pitch),sn=Math.Sin(a),cs=Math.Cos(a);
            // Integral of the vertical support radius gives rolling advance.
            double roll=(Support(big,a*.1127016654)*5+Support(big,a*.5)*8+Support(big,a*.8872983346)*5)*a/18;
            var sole=new Point(contactX+roll,999.7-lift-Support(big,a));
            double az=big?65:61;
            var ankle=sole+new Vector(az*sn,-az*cs);
            // Set knee flexion, then solve the two fixed bone lengths.
            // The concealed pelvis rolls a few units under the skirt, so the
            // toes can stay locked without stretching either thigh or shin.
            double bend=9+10*(Ramp(0,.115,t)-Ramp(.115,.345,t))
                +(big?51:55)*(Ramp(big?.398:.38,big?.753:.734,t)-Ramp(.765,.98,t));
            double thigh=big?247:172,shin=big?234:162;
            double length2=thigh*thigh+shin*shin+2*thigh*shin*Math.Cos(Rad(bend));
            double length=Math.Sqrt(length2);
            var hip=new Point(offset,ankle.Y-Math.Sqrt(length2-Sq(ankle.X-offset)));
            var v=(ankle-hip)/length;
            double along=(length2+thigh*thigh-shin*shin)/(2*length);
            double h=Math.Sqrt(thigh*thigh-along*along);
            var knee=hip+v*along+new Vector(v.Y,-v.X)*h;
            return new Leg {Sole=sole,Angle=pitch,Hip=hip,Knee=knee,Ankle=ankle};
        }
        static Color Hex(string c){return (Color)ColorConverter.ConvertFromString(c);}
        static SolidColorBrush BrushFor(string color){var b=new SolidColorBrush(Hex(color));b.Freeze();return b;}
        static readonly Brush edge=BrushFor("#BDA1C1");
        static readonly Brush farEdge=BrushFor("#9480AB");
        static readonly GradientStopCollection nearStops=Stops(true),farStops=Stops(false);
        static readonly LinearGradientBrush tint=new LinearGradientBrush(Hex("#996B4D9A"),
            Color.FromArgb(0,136,99,166),new Point(0,0),new Point(0,.37));
        static Walk(){tint.Freeze();}
        static GradientStopCollection Stops(bool near){
            var stops=new GradientStopCollection();
            stops.Add(new GradientStop(Hex(near?"#D0B9E4":"#A592BF"),0));
            stops.Add(new GradientStop(Hex(near?"#EFE1F7":"#CCB8E5"),.45));
            stops.Add(new GradientStop(Hex(near?"#FAEFFB":"#D6C3E9"),.74));
            stops.Add(new GradientStop(Hex(near?"#E0D1F1":"#BCA8CD"),1));
            stops.Freeze();return stops;
        }
        // Joined stocking silhouette follows both bones in a single path,
        // eliminating elbow-like seams at the kneecap.
        static void DrawLeg(DrawingContext d,Art a,Leg leg,bool big,bool near) {
            var h=leg.Hip;var k=leg.Knee;var b=leg.Ankle;
            Vector u=k-h,v=b-k;
            u.Normalize();v.Normalize();
            var th=new Vector(u.Y,-u.X);var sh=new Vector(v.Y,-v.X);
            Vector bis=th+sh;bis.Normalize();
            // Keep side-view knee depth and a continuous taper to the boot.
            // A hollow below the joint leads into the upper calf, tapering
            // down to the cuff before the concealed ankle attachment.
            double broad=big?45.5:48.8,mid=big?21.8:26.6,narrow=big?14:16.9;
            double calf=big?29.0:32.15;
            double shin=big?234:162,thigh=big?247:172;
            // Trim the inside edges past their intersection as the knee bends.
            // At full flexion this keeps the two outlines from crossing.
            double backRadius=mid-.45;
            double cosine=Math.Max(.74,Vector.Multiply(sh,bis));
            double trim=Math.Max(14,backRadius*Math.Sqrt(1-cosine*cosine)/cosine+6.8);
            var st=new StreamGeometry();
            using(var c=st.Open()){
                c.BeginFigure(h+th*broad,true,true);
                c.BezierTo(h+u*(thigh*(big?.35:.45))+th*(broad+1),k-u*(thigh*(big?.32:.245))+th*mid,k-u*18+th*mid,true,true);
                c.QuadraticBezierTo(k+bis*(mid+1.5),k+v*16+sh*mid,true,true);
                c.BezierTo(k+v*(shin*.24)+sh*(mid+6),b-v*(shin*.44)+sh*(narrow-1),b+sh*narrow,true,true);
                c.LineTo(b-sh*narrow,true,true);
                c.BezierTo(b-v*(shin*.45)-sh*(narrow-1),k+v*(shin*.49)-sh*calf,k+v*(shin*.26)-sh*calf,true,true);
                c.BezierTo(k+v*(big?33:31)-sh*calf,k+v*(trim+5)-sh*backRadius,k+v*trim-sh*backRadius,true,true);
                c.QuadraticBezierTo(k-bis*(backRadius/cosine),k-u*trim-th*backRadius,true,true);
                c.BezierTo(k-u*(thigh*(big?.345:.245))-th*mid,h+u*(thigh*(big?.34:.45))-th*broad,h-th*broad,true,true);
            }
            st.Freeze();
            // Shade along the axis of each bone. Blend in a short band at
            // the knee so the calf keeps its contour when the leg bends.
            var colors=near?nearStops:farStops;
            double radius=mid+(big?10:8);
            var thighBrush=new LinearGradientBrush {MappingMode=BrushMappingMode.Absolute,StartPoint=k-th*radius,EndPoint=k+th*radius,GradientStops=colors};
            var calfBrush=new LinearGradientBrush {MappingMode=BrushMappingMode.Absolute,StartPoint=k-sh*(mid+6),EndPoint=k+sh*(mid+6),GradientStops=colors};
            var mask=new LinearGradientBrush(Colors.Transparent,Colors.White,k-u*21,k+v*19){MappingMode=BrushMappingMode.Absolute};
            d.DrawGeometry(thighBrush,null,st);
            d.PushOpacityMask(mask);d.DrawGeometry(calfBrush,null,st);d.Pop();
            d.DrawGeometry(tint,new Pen(near?edge:farEdge,1.35),st);
            Segment(d,near?a.Boot:a.FarBoot,big?172:161,big?338:312,leg.Sole.X,leg.Sole.Y,big?.514:.517,big?.534:.54,leg.Angle);
        }
        internal void Draw(DrawingContext dc,bool big,double phase) {
            phase-=Math.Floor(phase);
            int slot=big?1:0;
            var a=art[slot]??(art[slot]=new Art(big,outfit));
            double u=Tau*phase;
            double heave=(big?5.7:6.3)*Math.Cos(2*u-.68);
            double stride=Math.Cos(u-.25);
            double pull=Math.Sin(2*u-.57);
            double pitch=(big?2:1.2)+.50*pull;
            double neckX=(big?9:5)+1.75*pull,neckY=(big?220:390)+heave;
            double sx=big?.98:1.04,sy=big?.97:.95;
            double ds=big?235:229;
            double offset=big?56:55;
            double ax=neckX+(big?-11:-14)-(big?5:3)*stride,ay=neckY+offset;
            double wx=neckX-(big?40:46),wy=neckY+(big?53:80);
            double waistY=neckY+142;
            var front=Solve(big,phase,-1);
            var back=Solve(big,(phase+.5)%1,-5);
            dc.PushTransform(new TranslateTransform(0,-1000));
            // Tail is a counterweight. Its root, the mantle and the train
            // share the pelvic frame, but their angular peaks lag the stride.
            Segment(dc,a.Tail,big?326:328,137,-89,waistY+47,1.48,big?1.50:1.28,
                (big?-18:-11) +3.8*Math.Sin(u-.91)+1.9*Math.Sin(2*u-.35));
            Segment(dc,a.Hair,big?280:278,71,neckX-(big?85:92),neckY-(big?61:124),
                big?1.10:1.15,big?1.68:1.55,4+2.4*Math.Sin(u-.60)+1.75*Math.Sin(2*u-1.80));

            if(outfit!=Outfit.Pearl){
                Segment(dc,a.Wing,big?329:319,80,wx,wy,
                    big?.88:.90,big?.87:.93,3.6+2.0*Math.Cos(u-.67)+3.2*Math.Sin(2*u-2.02));
            }
            double baseAngle=19;
            double armReach=24;
            Segment(dc,a.FarArm,big?183:196,big?53:68,ax+15,ay,big?.93:.92,big?.865:.90,
                baseAngle-(big?24:30)*stride);
            // Only the shaded lining is behind the legs. The near side of
            // the long dress hangs from the hip in front of both stockings.
            double hipX=neckX-(big?4:7), hipY=waistY+(big?7:2);
            double wave=Math.Sin(2*u-1.03);
            if(a.Lining!=null)Segment(dc,a.Lining,327,big?34:33,hipX-36,hipY,big?1.01:.96,big?1.59:1.15,
                1.7+1.18*wave);
            DrawLeg(dc,a,back,big,false);
            DrawLeg(dc,a,front,big,true);
            if(outfit!=Outfit.Pearl){
                // One affine motion for the whole garment. Zero displacement
                // at the neckline, with increasing drape toward the hem.
                double knee=Math.Max(front.Knee.X,back.Knee.X);
                double lift=Ramp(big?62:44,big?121:94,knee);
                double shear=.038*lift-.018*wave-.014*Math.Cos(u-.31)-.017;
                double syDress=1-.013*lift+.005*wave;
                dc.PushTransform(new MatrixTransform(1,0,shear,syDress,neckX,neckY));
                dc.DrawImage(a.Body,new Rect(-256,-32,512,512));
                dc.Pop();
            }else{
                // Let the knee lead, the hem follow, and keep the waist fastened.
                double swing=Ramp(big?-27:-20,big?102:82,front.Knee.X);
                double lag=Math.Cos(u-.31);
                double angle=2.5-3.30*swing-.94*lag+1.07*wave;
                double rise=(big?.023:.019)*swing;
                if(a.Train!=null)Segment(dc,a.Train,327,big?34:33,hipX+(big?1:2),hipY,big?1.08:1.01,
                    (big?1.58:1.125)-rise+.011*Math.Sin(2*u-1.88),angle);
                // Keep the original pearl bodice continuous as well. Tilt
                // the entire panel from its neckline over the separate train.
                double push=Math.Max(front.Knee.X,back.Knee.X);
                double lift=Ramp(big?62:44,big?121:94,push);
                Segment(dc,a.Body,ds,big?44:62,neckX,neckY,sx,sy*(1-.009*lift),
                    pitch-1.36*lift+.38*Math.Sin(2*u-.73));
                Segment(dc,a.Wing,big?329:319,80,wx,wy,
                    big?.88:.90,big?.87:.93,3.6+2.0*Math.Cos(u-.67)+3.2*Math.Sin(2*u-2.02));
            }
            Segment(dc,a.Arm,big?183:196,big?53:68,ax,ay,big?.92:.945,big?.89:.91,
                baseAngle+armReach*stride);
            // The head counterbalances the vertical motion of the neck.
            double hx=neckX+(big?1:-1);
            double hy=neckY-heave*.39-(big?0:4);
            Segment(dc,a.Head,big?270:244,big?289:324,hx,hy,big?.773:1.195,big?.76:1.235,
                -.25+.65*Math.Sin(2*u-.42)+.26*Math.Cos(u-.40));
            dc.Pop();
        }
    }
}


