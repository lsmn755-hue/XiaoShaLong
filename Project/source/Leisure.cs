using System;
using System.Windows;
using System.Windows.Media;

namespace TwinDragon {
    // Re-project a wrist using the same shoulder, elbow and breathing pivots
    // as IdleRig.Draw. The butterfly and the hand never drift apart while
    // the torso is swaying. The fingers come in front of the chin for a yawn.
    sealed partial class IdleRig {
        internal Matrix WristFrame(int side, CarryPose p, double time){
            double a=time*tau/3.94,b=time*tau/6.46;
            double breeze=Math.Sin(b+.33*Math.Sin(a*.4));
            double breath=Math.Sin(a-.22*Math.Cos(a))*.92+.08*Math.Sin(a*2-.85);
            double waist=big?-617:-441, scale=big?.705:.72;
            double px=big?(side<0?898:1179):(side<0?921:1179);
            double py=p.Chin&&side>0?(big?379:365):(big?409:397);
            double sx=big?1041:1052,x=sx+side*(big?124:115),y=big?300:320;
            double loose=-side*p.Arm+.6*p.Hair+1.02*Math.Sin(b-.74+side*.39)+side*.78*Math.Sin(a-.54);
            Matrix m=Matrix.Identity;
            m.RotateAt(side*(side<0?p.LeftElbow:p.RightElbow),px,py);
            m.ScaleAt(1,big?1.205:1.06,x,y);
            m.RotateAt(loose+side*(side<0?p.LeftArm:p.RightArm),x,y);
            m.Translate(-sx,-392);
            m.Scale(scale,scale+breath*.017);
            m.Rotate((big?.58:.82)*breeze);
            double tilt=p.Lean*.22*.01745;
            m.Append(new Matrix(1,0,-tilt,1,0,waist+.42*p.Bow*(big?47:39)));
            return m;
        }
        internal Point Fingertip(int side,CarryPose p,double time){
            double x=side<0?(big?830:846):(big?1245:1243);
            return WristFrame(side,p,time).Transform(new Point(x,big?566:516));
        }
        internal void Yawn(DrawingContext d,double part){
            if(part<.001)return;
            double scale=big?.563:.944;
            Joint(d,neckHit.X,neckHit.Y,hitAngle,scale,scale,big?-5:-1,big?43:39);
            d.PushOpacity(Stage.Smooth(part/.35));
            // Ease the smile flat before opening the mouth.
            Stage.Glow(d,new Point(),39,17,Color.FromArgb(255,255,230,222));
            d.DrawEllipse(skin,null,new Point(),21,6);
            double radius=1.5+10.8*part;
            d.DrawEllipse(lip,null,new Point(),13-3*part,radius);
            if(radius>3)d.DrawEllipse(tongue,null,new Point(0,radius*.53),6*part,radius*.32);
            d.Pop();d.Pop();
        }
        internal void CoverMouth(DrawingContext d,CarryPose p,double time){
            if(p.RightElbow<92)return;
            d.PushTransform(new MatrixTransform(WristFrame(1,p,time)));
            d.PushClip(big?rightN:rightQ);
            d.PushClip(new RectangleGeometry(new Rect(1080,big?444:417,180,180)));
            if(suit!=null)suit.Hand(d,arms,1);
            else Place(d,arms,big?819:836,big?123:144);
            d.Pop();d.Pop();d.Pop();
        }
    }

    internal static class Leisure {
        static double S(double t,double from,double to){return Stage.Smooth((t-from)/(to-from));}
        static double Hold(double t,double a,double b,double c,double d){return S(t,a,b)*S(t,d,c);}
        static double Beat(double t,double a,double b,double c){return Hold(t,a,b,b,c);}
        static Geometry Shape(string s){var g=Geometry.Parse(s);g.Freeze();return g;}
        static Pen Stroke(string color,double width){
            var p=new Pen(Stage.Ink(color),width){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            p.Freeze();return p;
        }
        static readonly Brush pearl=Stage.Ink("#FFFFF7"),gold=Stage.Ink("#FFDA81");
        static readonly Pen white=Stroke("#FFFFF6",6),honey=Stroke("#C78356",11);
        static readonly Geometry waveMark=Shape("M-22,-12 Q-4,-27 14,-21 M-35,-30 Q-11,-52 16,-46");
        static readonly Geometry sighMark=Shape("M0,9 C-32,-3 -8,-33 2,-19 C6,-52 55,-26 33,-8 C66,4 37,36 17,22 L-10,32 Z");
        static readonly Pen mist=Stroke("#917DB6",4.8);
        static readonly Brush puff=Stage.Ink("#FDFBFF");

        internal static void Draw(DrawingContext d,bool big,string kind,double t,double restTime){
            var rig=Player.Rig(big);
            var p=new CarryPose{Posed=true};
            double gaze=0,up=0,blend=0,yawn=0;
            if(kind=="hello"){
                // A small dip leads the wave. The shoulder sets the rhythm,
                // while the wrist lags and the last flourish loses energy.
                double meet=Hold(t,0,.61,2.40,3.2),wave=Hold(t,.20,.80,2.16,2.95);
                double lift=Hold(t,.12,.67,2.29,2.85);
                double rhythm=2*Math.PI*((t-.75)*1.63-.095*(t-.75)*(t-.75));
                double energy=Hold(t,.42,.82,1.73,2.46);
                double arc=Math.Sin(rhythm)*energy;
                double dip=Beat(t,0,.21,.52)+.72*Beat(t,2.22,2.57,3.07);
                p.Head=6*meet+1.6*arc-2.0*dip;
                p.Lean=11*meet+2.3*arc;p.Bow=.32*dip;
                p.LeftArm=(big?-64:-78)*lift-3.4*Math.Sin(rhythm+.73)*energy;
                p.LeftElbow=(big?-80:-55)*wave+(big?21:25)*arc;
                p.RightArm=11*meet;p.RightElbow=26*Hold(t,.08,.76,2.12,2.90);
                p.Wing=8*meet-13*Beat(t,.26,.72,1.48);
                p.Tuck=.34*meet;
                p.Tail=(-9+8*Math.Sin(6.0*t-2))*Hold(t,.12,.78,2.43,3.18);
                p.Hair=1.4*meet+1.4*energy*Math.Sin(rhythm-.9);
                p.Smile=Hold(t,.2,.62,2.34,2.86);p.Blush=.58*meet;
                p.Wink=Hold(t,.75,.87,1.11,1.27);
                p.Blink=Beat(t,2.42,2.52,2.69);
                blend=meet;up=-.15+.43*dip;
            }else if(kind=="play"){
                double look=Hold(t,.2,.65,6.76,7.5);
                double left=Hold(t,.83,1.57,2.26,3.32),right=Hold(t,3.56,4.34,5.88,6.77);
                double paw=Beat(t,1.97,2.35,2.86),touch=Beat(t,4.73,4.96,5.36);
                double near=Hold(t,.61,1.48,2.36,3.28)-Hold(t,3.46,4.51,6.57,7.40);
                p.LeftArm=-(big?69:76)*left-10*paw+9*right;
                p.LeftElbow=-(big?30:21)*Hold(t,1.02,1.7,2.35,3.17)-19*paw+28*right;
                p.RightArm=-(big?73:78)*right+3.5*touch+9*left;
                p.RightElbow=-(big?22:17)*Hold(t,3.74,4.46,5.75,6.58)+23*left;
                p.Head=-8*near-3*paw+3*touch;
                p.Lean=-14*near-5*paw;
                p.Hair=-1.8*near+1.7*Math.Sin(t*4)*look;
                p.Bow=.35*Beat(t,.5,.89,1.57)+.38*Beat(t,2.67,3.10,3.82)+.21*touch;
                p.Tail=(-13+7*Math.Sin(t*4.2-1.2)+8*paw)*look;
                p.Wing=(-9+4*Math.Sin(t*4.05)-10*paw)*look;
                p.Tuck=.24*left+.19*right;
                p.Surprise=Hold(t,.31,.69,.94,1.50)+.75*Beat(t,2.34,2.67,3.29);
                p.Smile=Hold(t,4.29,4.87,6.28,6.96);p.Blush=.55*p.Smile;
                p.Blink=Beat(t,2.27,2.37,2.54)+Beat(t,5.28,5.4,5.6)+Beat(t,6.98,7.10,7.26);
                Point at=Flight(big,t+.045);
                blend=look;
                gaze=Math.Tanh(at.X/161);
                up=Math.Tanh((at.Y+(big?810:670))/163);
            }else if(kind=="yawn"){
                // Slow blink, interrupted inhale, a hand raised to the lips,
                // then a longer exhale and a final sleepy blink.
                double heavy=Hold(t,0,.97,3.39,4.60);
                double inhale=Hold(t,.8,1.78,2.19,3.30);
                double stretch=Beat(t,.86,2.21,3.40);
                double nod=Beat(t,.09,.69,1.48)+Beat(t,2.53,3.32,4.44);
                double cover=Hold(t,.85,1.77,2.73,3.66);
                p.Chin=true;p.RightArm=(big?53:72)*cover;p.RightElbow=(big?129:112)*Hold(t,.98,1.76,2.78,3.53);
                p.LeftArm=-19*stretch+5*nod;p.LeftElbow=-7*stretch;
                p.Head=4*heavy+5*inhale-3*nod;p.Bow=.49*nod+(big?.23:1.34)*inhale;
                p.Lean=(big?5:14)*cover;p.Still=.86*heavy;
                p.Tuck=.38*heavy-.29*stretch;p.Wing=15*heavy-26*stretch;
                p.Hair=1.9*inhale-1.3*nod;p.Tail=8*heavy-19*stretch;
                p.Blush=.43*inhale;yawn=Hold(t,.86,1.70,2.43,3.04);
                p.Blink=.86*Beat(t,.21,.60,1.05)+Hold(t,1.08,1.55,2.92,3.65)+Beat(t,3.7,3.86,4.16);
                blend=heavy;up=.79*nod-.24*inhale;gaze=.39*cover;
            }
            rig.Draw(d,restTime,Player.GazeX*(1-blend)+gaze*blend,Player.GazeY*(1-blend)+up*blend,p);
            if(kind=="hello"){
                double alpha=Hold(t,.63,.91,2.03,2.35);
                if(alpha>0){
                    Point tip=rig.Fingertip(-1,p,restTime);
                    d.PushOpacity(alpha);
                    d.PushTransform(new TranslateTransform(tip.X-27,tip.Y-17));
                    d.DrawGeometry(null,honey,waveMark);
                    d.DrawGeometry(null,white,waveMark);
                    d.Pop();
                    Stage.Star(d,tip.X-73,tip.Y+10,22+7*Math.Sin(t*8),gold);
                    d.Pop();
                }
            }else if(kind=="yawn"){
                rig.Yawn(d,yawn);rig.CoverMouth(d,p,restTime);
                double exhale=Hold(t,2.61,2.91,3.30,3.82);
                if(exhale>0){
                    double f=S(t,2.54,3.84);
                    double x=-(big?115:195)-96*f,y=(big?-757:-576)-94*f;
                    d.PushOpacity(exhale);
                    d.PushTransform(new MatrixTransform(-(.75+f),0,0,.75+f,x,y));
                    d.DrawGeometry(puff,mist,sighMark);
                    d.Pop();d.Pop();
                }
            }else if(kind=="play"){
                Butter(d,rig,big,p,t,restTime);
            }
        }
        // Short smooth arcs. She misses once and waits with her other
        // hand open. The insect lands there before fluttering away.
        static readonly Point[] path={
            new Point(-430,-912),new Point(-311,-832),new Point(-370,-722),
            new Point(-278,-676),new Point(-335,-832),new Point(-407,-648),
            new Point(-143,-506),new Point(128,-531),new Point(342,-692),
            new Point(390,-844),new Point(274,-776),new Point(313,-749),
            new Point(430,-958)
        };
        static readonly double[] times={0,.69,1.21,1.83,2.34,2.71,3.21,3.78,4.25,4.53,4.96,5.95,6.93};
        static Point Flight(bool big,double t){
            int j=0;
            while(j<times.Length-2&&t>times[j+1])j++;
            double s=Math.Max(0,Math.Min(1,(t-times[j])/(times[j+1]-times[j])));
            var a=path[j];var b=path[j+1];
            Vector from=(b-path[Math.Max(0,j-1)])*.44;
            Vector to=(path[Math.Min(j+2,path.Length-1)]-a)*.44;
            Point q=a+(b-a)*Stage.Smooth(s)+(from*(1-s)-to*s)*s*(1-s);
            if(!big)q.Y+=173;
            q.Y+=10*Math.Sin(t*12);
            return q;
        }
        static readonly Geometry fore=Shape("M0,5 C-6,-27 41,-70 51,-40 C58,-15 36,15 6,12 Z");
        static readonly Geometry hind=Shape("M3,1 C23,-3 50,19 30,32 C18,43 3,27 3,1 Z");
        static readonly Geometry veins=Shape("M10,0 Q21,-16 35,-26 M13,2 Q28,-6 40,-9 M9,9 Q23,16 26,22");
        static readonly Geometry antenna=Shape("M0,-3 Q0,-18 14,-23");
        static readonly Pen rim=Stroke("#294D76",4.5),luster=Stroke("#FFFFF9",10),line=Stroke("#228D95",3.2);
        static readonly Brush mint=Stage.Ink("#7DF9DA"),sea=Stage.Ink("#31BFDB"),indigo=Stage.Ink("#31345B");
        static void Butter(DrawingContext d,IdleRig rig,bool big,CarryPose pose,double t,double time){
            double alpha=Hold(t,.02,.43,6.56,7.01);
            if(alpha<=0)return;
            double land=Hold(t,4.4,4.92,5.81,6.51);
            Point tip=rig.Fingertip(1,pose,time);
            Point at=Flight(big,t);
            at+=(new Point(tip.X+4,tip.Y-28)-at)*land;
            d.PushOpacity(alpha);
            for(int i=1;i<=5;i++){
                double z=1-i/6.0;
                Point trail=Flight(big,t-.074*i);
                double size=17*z*(1-land)*(.86+.33*Math.Sin(t*10+i));
                Stage.Star(d,trail.X,trail.Y,size*1.5,gold);
                Stage.Star(d,trail.X,trail.Y,size,pearl);
            }
            Stage.Glow(d,at,102,100,Color.FromArgb(145,115,255,235));
            double flutter=(.60+.37*Math.Sin(t*29))*(1-land)+(.80+.20*Math.Sin(t*6))*land;
            double roll=Math.Tanh((Flight(big,t+.05).X-Flight(big,t-.05).X)/39)*29*(1-land)+7*Math.Sin(t*5);
            d.PushTransform(new TranslateTransform(at.X,at.Y));
            d.PushTransform(new RotateTransform(roll));
            for(int side=-1;side<=1;side+=2){
                d.PushTransform(new ScaleTransform(side*flutter,1));
                d.DrawGeometry(null,luster,hind);d.DrawGeometry(null,luster,fore);
                d.DrawGeometry(sea,rim,hind);d.DrawGeometry(mint,rim,fore);
                d.DrawGeometry(null,line,veins);
                d.DrawEllipse(pearl,null,new Point(39,-33),6,6);
                d.DrawEllipse(gold,null,new Point(20,22),5,5);
                d.Pop();
                d.PushTransform(new ScaleTransform(side,1));
                d.DrawGeometry(null,rim,antenna);
                d.Pop();
            }
            d.DrawEllipse(indigo,null,new Point(0,5),5.2,15);
            d.DrawEllipse(indigo,null,new Point(0,-8),6.4,6.4);
            d.Pop();d.Pop();d.Pop();
        }
    }
}

