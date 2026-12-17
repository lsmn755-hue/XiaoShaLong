using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;

namespace TwinDragon {
    // Joint offsets for a carried dragon. An all-zero sample is the normal idle pose.
    struct CarryPose {
        internal double Wing,Arm,Hair,Skirt,Tail,Head,Blink,Surprise;
        internal bool Posed,Chin;
        internal double Sit,Bow,Lean,Still,Tuck,Wink,Blush,Pout,Smile;
        internal double LeftArm,RightArm,LeftElbow,RightElbow;
    }
    // Coordinates are local joint frames, in drawing units per 1000 units of standing height.
    sealed partial class IdleRig {
        internal static bool Sleeping;
        // Reuse the last visible neck joint, including the bow and head tilt.
        Point neckHit;
        double hitAngle;
        internal bool OnHead(Point local){
            Point neck=neckHit.Y==0?new Point(0,big?-759:-586):neckHit;
            double angle=hitAngle*Math.PI/180,co=Math.Cos(angle),sn=Math.Sin(angle);
            Vector v=local-neck;
            double scale=big?.563:.944;
            double x=(v.X*co+v.Y*sn)/scale,y=(v.X*sn-v.Y*co)/scale;
            // Units in the original head atlas, relative to the chin.
            if(y<4||y>442||Math.Abs(x)>215)return false;
            if(y<42)return Math.Abs(x)<63+3.25*y;
            return y<345||Math.Abs(x)<200-(y-345)*.56;
        }
        readonly bool big;
        Tailor suit;
        internal IdleRig Styled(Outfit outfit){
            // Shared frozen textures, separate neck hit position per preview.
            var actor=(IdleRig)MemberwiseClone();
            actor.suit=outfit==Outfit.Pearl?null:new Tailor(outfit,big);
            actor.neckHit=new Point();actor.hitAngle=0;
            return actor;
        }
        readonly BitmapSource head,hair,arms,skirts,wing,tail;
        readonly BitmapSource[] iris=new BitmapSource[2];
        readonly double ex,ey,ex2,ey2;
        static readonly Brush lash=Stage.Ink("#552042"),lashLight=Stage.Ink("#863755");
        static readonly Brush glint=Stage.Ink("#EEFFF8D7");
        static readonly Brush[] lids=new Brush[2];
        static readonly double tau=Math.PI*2;
        internal IdleRig(bool b){
            big=b;
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(b?"IdleN.png":"IdleQ.png")){
                var img=new FormatConvertedBitmap(BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad),PixelFormats.Bgra32,null,0);
                int wid=img.PixelWidth, hei=img.PixelHeight;
                if(wid!=1254 || hei!=1254)throw new Exception("Idle atlas resolution");
                var pix=new byte[wid*hei*4];img.CopyPixels(pix,wid*4,0);
                for(int i=3;i<pix.Length;i+=4){int a=pix[i];pix[i]=(byte)(a<27?0:a>244?255:a);}
                var src=new FormatConvertedBitmap(BitmapSource.Create(wid,hei,96,96,PixelFormats.Bgra32,null,pix,wid*4),PixelFormats.Pbgra32,null,0);
                src.Freeze();
                if(b){
                    head=Part(src,5,58,433,574);hair=Part(src,440,34,819,612);
                    arms=Part(src,819,123,1254,590);skirts=Part(src,0,645,461,1228);
                    wing=Part(src,429,699,825,1179);tail=Part(src,825,694,1240,1182);
                    ex=176;ey=385;ex2=285;ey2=379;
                }else{
                    head=Part(src,3,34,432,557);hair=Part(src,432,35,836,610);
                    arms=Part(src,836,144,1254,555);skirts=Part(src,0,642,432,1218);
                    wing=Part(src,432,672,833,1167);tail=Part(src,833,693,1247,1168);
                    ex=161;ey=381;ex2=274;ey2=376;
                }
                iris[0]=Part(src,(int)ex-24,(int)ey-22,(int)ex+24,(int)ey+21);
                iris[1]=Part(src,(int)ex2-24,(int)ey2-22,(int)ex2+24,(int)ey2+21);
            }
            for(int j=0;j<2;j++){
                var l=new LinearGradientBrush(Stage.ColorOf(j==0?"#F6C6C8":"#F3C0CC"),Stage.ColorOf("#FFE1E2"),90);
                l.Freeze();lids[j]=l;
            }
        }
        static BitmapSource Part(BitmapSource src,int x,int y,int x2,int y2) {
            int w=x2-x,h=y2-y;
            byte[] data=new byte[w*h*4];
            src.CopyPixels(new Int32Rect(x,y,w,h),data,w*4,0);
            var cut=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,data,w*4);
            cut.Freeze();return cut;
        }
        static void Joint(DrawingContext d,double x,double y,double a,double sx,double sy,double ox,double oy){
            double sn=Math.Sin(a*Math.PI/180),cs=Math.Cos(a*Math.PI/180);
            double aa=cs*sx,ab=sn*sx,ba=-sn*sy,bb=cs*sy;
            d.PushTransform(new MatrixTransform(aa,ab,ba,bb,x-aa*ox-ba*oy,y-ab*ox-bb*oy));
        }
        static void Place(DrawingContext d, BitmapSource img,int x,int y) {
            d.DrawImage(img,new Rect(x,y,img.PixelWidth,img.PixelHeight));
        }
        static double Blink(double delta) {
            if(delta<0 || delta>0.214)return 0;
            return Stage.Smooth(delta<0.078?delta/.078:(.214-delta)/.112);
        }
        static double Closed(double t) {
            double f=t%15.31;
            return Math.Max(Math.Max(Blink(f-1.54),Blink(f-5.23)),Math.Max(Math.Max(Blink(f-5.57),Blink(f-8.93)),Blink(f-12.94)));
        }
        static StreamGeometry Lid(double k, bool fill){
            var p=new StreamGeometry();
            double top=-23+46*k;
            using(var c=p.Open()){
                c.BeginFigure(new Point(-33,-5+12*k),fill,fill);
                c.BezierTo(new Point(-18,top-3),new Point(13,top),new Point(28,1+8*k),true,true);
                if(fill){
                    c.LineTo(new Point(24,-7),true,false);
                    c.BezierTo(new Point(15,-35),new Point(-24,-37),new Point(-44,-10),true,true);
                    c.LineTo(new Point(-51,-10),true,false);
                }
            }p.Freeze();return p;
        }
        void Eyes(DrawingContext d,double both,double gaze,double up,double wink){
            for(int j=0;j<2;j++){
                double close=j==1?Math.Max(both,wink):both;
                double x=j==0?ex:ex2, y=j==0?ey:ey2;
                if(Math.Abs(gaze)+Math.Abs(up)>0.01) {
                    d.PushClip(new EllipseGeometry(new Point(x,y+0.5),big?20:21,15.8));
                    d.DrawImage(iris[j],new Rect(x-24+gaze*2.7,y-22+up*1.5,48,43));
                    d.Pop();
                }
                if(close>0.003){
                    Joint(d,x,y,j==0?4:-5,j==0?1:-1,1,0,0);
                    d.PushOpacity(Stage.Smooth(close/.34));
                    d.DrawGeometry(lids[j],null,Lid(close,true));
                    if(close>.84){
                        d.PushOpacity(Stage.Smooth((close-.84)/.16));
                        d.DrawEllipse(lids[j],null,new Point(-.7,8),28,13.0);
                        d.Pop();
                    }
                    double ax=-33,ay=-5+12*close;
                    var pen=new Pen(lash,3.0+close*1.3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                    d.DrawGeometry(null,pen,Lid(close,false));
                    d.DrawLine(new Pen(lash,3),new Point(ax+1,ay+1),new Point(ax-7,ay-4));
                    d.DrawLine(new Pen(lashLight,2),new Point(ax+6,ay+3),new Point(ax+1,ay-4));
                    d.Pop();d.Pop();
                }
            }
        }
        static Geometry Shape(string s){var g=Geometry.Parse(s);g.Freeze();return g;}
        static readonly Geometry skirtClip=Shape("M0 642 H420 V1025 H461 V1228 H0Z");
        // Follow the interstice between each bell sleeve and the bodice.
        static readonly Geometry chestN=Shape("M817 120 H1254 V302 H1112 L1102 369 L1117 441 H963 L975 362 L970 302 H817Z");
        static readonly Geometry leftN=Shape("M817 298 H970 L975 362 L963 441 L996 464 V590 H817Z");
        static readonly Geometry rightN=Shape("M1112 298 H1254 V590 H1092 V463 L1117 441 L1102 369Z");
        static readonly Geometry chestQ=Shape("M830 140 H1254 V322 H1113 L1115 375 L1106 427 H992 L983 375 L986 322 H830Z");
        static readonly Geometry leftQ=Shape("M830 318 H986 L983 375 L992 427 L1010 446 V555 H830Z");
        static readonly Geometry rightQ=Shape("M1113 318 H1254 V555 H1080 V446 L1106 427 L1115 375Z");
        void Shoulder(DrawingContext d,double waist,double breeze,double breath){
            Joint(d,0,waist,(big?.58:.82)*breeze,big?.705:.72,(big?.705:.72)+breath*.017,big?1041:1052,392);
        }
        internal void Draw(DrawingContext d,double t,double gaze,double up){
            Draw(d,t,gaze,up,new CarryPose {Blink=Sleeping?1:0});
        }
        internal void Draw(DrawingContext d,double t,double gaze,double up,CarryPose carry){
            double a=t*tau/3.94, b=t*tau/6.46, breeze=Math.Sin(b+.33*Math.Sin(a*.4));
            double breath=Math.Sin(a-.22*Math.Cos(a))*.92+.08*Math.Sin(a*2-.85);
            double sway=3.4*breeze+1.8*Math.Sin(a*.44);
            double nod=0.80*Math.Sin(a-.72)+breeze*1.08+up*2.6+carry.Head;
            double naturalWaist=big?-617:-441;
            double sit=carry.Sit*(big?160:132);
            double waist=naturalWaist+sit;
            double bow=carry.Bow*(big?47:39);
            double shoulderY=waist-(big?142:149)-5.2*breath+bow*.42;
            double dx=sway+gaze*3.5+carry.Lean;
            double pearl=0.5+0.5*Math.Sin(t*3.32);
            // Tail swings from a low hidden root; its tip traces an elliptical arc.
            double ta=Math.Sin(b*1.33-.4);
            double ts=big?.70:.735;
            Joint(d,suit==null?(big?79:101):(big?17:23),big?-204:-146,(big?2:9)+carry.Tail+(1-carry.Still)*(5.8*ta+1.42*Math.Sin(a+.22)),ts*((suit==null?.96:1.14)+.036*Math.Sin(b*1.33)*(1-carry.Still)),ts,big?849:854,big?1081:1073);
            Place(d,tail,big?825:833,big?694:693); d.Pop();
            for(int side=-1;side<=1;side+=2){
                double span=big?.714:.75;
                double wv=Math.Sin(a*.76-.75+.10*side)+0.24*Math.Sin(a*1.52-.5);
                double angle=(big?-2:-4)+(5.7*wv+1.8*breath)*(1-carry.Still)+carry.Wing;
                Joint(d,sway+side*(big?83:97),shoulderY+(big?137:89),side*angle,side*span*(.99+.044*Math.Cos(a*.76))*(1-carry.Tuck*.58),span*(big?.88:.824),big?457:451,big?920:922);
                Place(d,wing,big?429:432,big?699:672);
                d.Pop();
            }
            // Back curls lag shoulder and head; the hem and both feet remain planted.
            double hw=big?497:571,hh=big?570:644;
            Joint(d,dx*0.85,shoulderY-(big?139:206),-1.28*Math.Sin(b-.68)+.3*nod+carry.Hair,hw/hair.PixelWidth,hh/hair.PixelHeight,hair.PixelWidth*.5,0);
            Place(d,hair,0,0);d.Pop();
            double turn=carry.Lean*.22;
            if(suit!=null){
                suit.Body(d,skirts,breath,breeze,waist,shoulderY,turn,bow,carry.Skirt);
            }else{
            if(turn!=0||bow!=0)d.PushTransform(new MatrixTransform(1,0,-turn*.01745,1,turn*.01745*waist,bow*.42));
            Shoulder(d,waist,breeze,breath);
            d.PushClip(big?chestN:chestQ);
            Place(d,arms,big?819:836,big?123:144);d.Pop();d.Pop();
            if(turn!=0||bow!=0)d.Pop();
            double legScale=-naturalWaist/(big?522.0:516.0);
            if(carry.Skirt!=0)d.PushTransform(new RotateTransform(carry.Skirt,0,waist));
            // The dress slides over the bent knee. Ankles and boots stay on the floor.
            if(sit>0){
                d.PushClip(new RectangleGeometry(new Rect(-460,naturalWaist+100,920,-naturalWaist)));
                Joint(d,0,0,0,big?.95:legScale,legScale,big?228:216,big?1216:1202);
                if(big)d.PushClip(skirtClip);
                Place(d,skirts,0,big?645:642);if(big)d.Pop();d.Pop();d.Pop();
                d.PushClip(new RectangleGeometry(new Rect(-460,-800,920,800+waist+228)));
            }
            Joint(d,0,sit,0,big?.95:legScale,legScale,big?228:216,big?1216:1202);
            if(big)d.PushClip(skirtClip);
            Place(d,skirts,0,big?645:642);if(big)d.Pop();d.Pop();
            if(sit>0)d.Pop();
            if(carry.Skirt!=0)d.Pop();
            }
            if(turn!=0||bow!=0)d.PushTransform(new MatrixTransform(1,0,-turn*.01745,1,turn*.01745*waist,bow*.42));
            Shoulder(d,waist,breeze,breath);
            for(int side=-1;side<=1;side+=2){
                double x=(big?1041:1052)+side*(big?124:115),y=big?300:320;
                double loose=-side*carry.Arm+.6*carry.Hair+1.02*Math.Sin(b-.74+side*.39)+side*.78*Math.Sin(a-.54);
                double cap=side<0?carry.LeftArm:carry.RightArm;
                double elbow=side<0?carry.LeftElbow:carry.RightElbow;
                Joint(d,x,y,loose+side*cap,1,big?1.205:1.06,x,y);
                if(suit!=null)suit.Arm(d,arms,side,x,y,elbow,carry.Chin&&side>0);
                else if(carry.Chin&&side>0)Fold(d,side,elbow,true);else Sleeve(d,side,elbow);
                d.Pop();
            }
            d.Pop();
            if(turn!=0||bow!=0)d.Pop();
            double neck=shoulderY+(big?0:4)+bow*.58;
            double faceScale=big?.563:.944;
            neckHit=new Point(dx,neck-1.8*Math.Sin(a-.43));hitAngle=nod;
            Joint(d,neckHit.X,neckHit.Y,nod,faceScale,faceScale,big?230:218,big?478:466);
            Place(d,head,big?5:3,big?58:34);
            if(suit!=null)suit.Pin(d);
            Expression(d,carry);
            Eyes(d,Math.Max(carry.Blink,carry.Posed?0:Closed(t)),gaze,up,carry.Wink);
            if(carry.Surprise>.01){
                // On pickup the small smile parts, then returns as she balances.
                double y=big?435:427;
                d.PushOpacity(carry.Surprise);
                d.DrawEllipse(lashLight,null,new Point(big?235:219,y),8.3,3.5+6.1*carry.Surprise);
                d.DrawEllipse(lids[0],null,new Point(big?235:219,y+4),5.3,3.1);
                d.Pop();
            }
            d.Pop();
            d.PushOpacity(Math.Pow(pearl,5)*.95);
            Stage.Star(d,2,waist-1,9.5,glint);
            d.Pop();
        }
    }
}
