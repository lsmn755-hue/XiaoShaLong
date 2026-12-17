using System;
using System.Windows;
using System.Windows.Media;

namespace TwinDragon {
    // Shared by the automatic work poses and their local previews. Coordinates
    // are relative to the same seated ground plane as Player.Draw(Act.Type).
    internal static class FocusArt {
        const double Tau=Math.PI*2;
        static Geometry Path(string s){var p=Geometry.Parse(s);p.Freeze();return p;}
        static Brush Fade(string a,string b,double angle){
            var brush=new LinearGradientBrush(Stage.ColorOf(a),Stage.ColorOf(b),angle);brush.Freeze();return brush;
        }
        static Pen Line(string c,double width){
            var p=new Pen(Stage.Ink(c),width){EndLineCap=PenLineCap.Round,StartLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            p.Freeze();return p;
        }
        static readonly Brush cream=Stage.Ink("#FFF6D6"),mint=Stage.Ink("#9EFFF0"),ice=Stage.Ink("#DEEEFF"),
             glass=Fade("#34ADFFFF","#0BAA7FDB",75),pin=Stage.Ink("#FFDF95"),arm=Stage.Ink("#713D69");
        static readonly Pen rim=Line("#5B335F",3.9),brow=Line("#522751",5.1),
            temple=Line("#60345F",4.1),trim=Line("#F7BFA3",1.7),flash=Line("#D6FFFFFF",3);
        // Asymmetric three-quarter frames. Transparent lenses leave the lids,
        // pupils and expression visible even in the smallest character size.
        static readonly Geometry lensesQ=Path("M395,424 Q397,407 432,405 C458,403 483,410 484,427 C485,454 469,477 444,477 C418,477 393,457 395,424 Z M505,430 C506,414 522,407 543,406 Q573,405 568,430 C566,454 550,473 530,474 C509,474 502,450 505,430 Z");
        static readonly Geometry lensesN=Path("M1287,253 Q1288,233 1326,238 C1347,241 1366,248 1362,265 C1357,286 1341,299 1320,295 C1299,291 1284,277 1287,253 Z M1374,274 C1378,264 1392,259 1409,263 Q1434,270 1423,286 C1414,301 1399,308 1384,303 C1374,299 1370,286 1374,274 Z");
        static readonly Geometry browQ=Path("M395,425 Q397,407 432,405 C458,403 483,410 484,427 M505,430 C506,414 522,407 543,406 Q573,405 568,430");
        static readonly Geometry browN=Path("M1287,253 Q1288,233 1326,238 C1347,241 1366,248 1362,265 M1374,274 C1378,264 1392,259 1409,263 Q1434,270 1423,286");
        static readonly Geometry armQ=Path("M355,441 Q371,433 395,428 M484,434 Q495,426 505,434");
        static readonly Geometry armN=Path("M1248,248 Q1268,249 1287,255 M1362,268 Q1370,265 1374,276");
        static readonly Geometry accentQ=Path("M405,457 Q418,477 444,476 Q470,475 479,451 M511,461 Q528,487 556,456 M363,438 L393,428");
        static readonly Geometry accentN=Path("M1292,270 Q1305,296 1328,294 Q1344,294 1354,281 M1376,293 Q1393,315 1419,290 M1255,249 L1285,255");
        static readonly Geometry glintQ=Path("M405,426 L413,416 M415,420 L419,415 M545,415 L549,412");
        static readonly Geometry glintN=Path("M1297,253 L1305,246 M1306,249 L1310,246 M1402,270 L1407,267");

        // Mirror the 120 sampled shoulder transforms in Typing.Draw. Advancing
        // independently between baked frames would make the frames jitter.
        static readonly double[] near={.01,.28,.56,.79,1.11,1.42,1.78,1.96,2.69,2.94,3.23,3.64};
        static readonly double[] far={.13,.44,.71,.94,1.29,1.62,1.87,2.56,2.82,3.05,3.46,3.81};
        static double Tap(double[] score,double t){
            double v=0;
            foreach(double at in score){
                double dt=t-at;dt-=4*Math.Round(dt/4);
                v=Math.Max(v,Stage.Smooth(1+dt/(dt<0?.078:-.109)));
            }
            return v;
        }
        static MatrixTransform[] Joints(bool big){
            var joints=new MatrixTransform[120];
            double s=big?.83:1.16;
            for(int i=0;i<120;i++){
                double phase=i/120.0,t=phase*4;
                double breath=Math.Sin(Tau*phase-.38),p=Stage.Smooth((t-1.95)/.29)*Stage.Smooth((2.8-t)/.38);
                double angle=-.81*breath-1.43*p+.12*(Tap(near,t)+Tap(far,t)-.8)+.21*Math.Sin(Tau*phase*3);
                var m=Matrix.Identity;
                m.RotateAt(angle,big?1298:435,big?538:603);
                m.Translate(big?-1292:-391,(big?-876:-858)-2.6*breath-1.6*p);
                m.Scale(s,s);
                joints[i]=new MatrixTransform(m);joints[i].Freeze();
            }
            return joints;
        }
        static readonly MatrixTransform[] framesN=Joints(true),framesQ=Joints(false);
        static void Glasses(DrawingContext dc,bool big,double t){
            int frame=(int)(Math.Floor(t*30+.50000001)%120);
            dc.PushTransform((big?framesN:framesQ)[frame]);
            dc.DrawGeometry(null,temple,big?armN:armQ);
            dc.DrawGeometry(glass,rim,big?lensesN:lensesQ);
            dc.DrawGeometry(null,brow,big?browN:browQ);
            dc.DrawGeometry(null,trim,big?accentN:accentQ);
            dc.DrawGeometry(null,flash,big?glintN:glintQ);
            Point hinge=big?new Point(1287,255):new Point(395,428);
            dc.DrawEllipse(pin,null,hinge,4.8,4.8);
            Stage.Star(dc,hinge.X,hinge.Y,5.5+7*Math.Pow(.5+.5*Math.Cos(Tau*(t-2.28)/4),21),cream);
            dc.Pop();
        }

        static readonly Brush shade=Stage.Ink("#40231E48"),pcb=Fade("#248376","#103750",60),
            chip=Fade("#343154","#181732",50),window=Fade("#59488D","#22234F",68);
        static readonly Pen edge=Line("#F9F3FF",4.5),copper=Line("#FFCB86",5),pins=Line("#FFF3BA",4),
            brackets=Line("#FEFBFF",10),slash=Line("#8EFFF0",9),cursor=Line("#FFD991",8);
        static readonly Geometry paths=Path("M-24,-13 H-45 L-58,-26 H-72 M-24,4 H-62 M-24,19 H-40 L-56,35 H-72 M24,-13 H41 L58,-30 H64 M24,4 H73 M24,19 H47 L65,37 M-9,-18 V-46 M8,18 V43");
        static readonly Geometry leads=Path("M-30,-13 H-21 M-30,0 H-21 M-30,13 H-21 M30,-13 H21 M30,0 H21 M30,13 H21 M-13,-30 V-21 M0,-30 V-21 M13,-30 V-21 M-13,30 V21 M0,30 V21 M13,30 V21");
        static readonly Geometry left=Path("M-34,-15 L-61,7 L-34,29");
        static readonly Geometry right=Path("M19,-15 L46,7 L19,29");
        static readonly Geometry stroke=Path("M-18,35 L3,-22");
        static readonly Color amber=Color.FromArgb(204,255,180,52);
        static readonly Point lamp=new Point(63,-33);
        static void Board(DrawingContext d,double time){
            d.DrawRoundedRectangle(pcb,edge,new Rect(-90,-58,180,116),13,13);
            d.DrawGeometry(null,copper,paths);
            d.DrawGeometry(null,pins,leads);
            d.DrawRoundedRectangle(chip,pins,new Rect(-22,-22,44,44),5,5);
            d.DrawEllipse(mint,null,new Point(-9,-9),5,5);
            d.DrawEllipse(cream,null,new Point(-68,4),7,7);
            d.DrawEllipse(cream,null,new Point(66,37),7,7);
            d.DrawEllipse(pin,null,lamp,11,11);
            double pulse=.5+.5*Math.Cos(Tau*time/1.7);
            d.PushOpacity(.1+.9*pulse*pulse);
            Stage.Glow(d,lamp,34,34,amber);
            d.DrawEllipse(cream,null,lamp,8,8);
            Stage.Star(d,lamp.X,lamp.Y,29,Brushes.White);
            d.Pop();
        }
        static void Code(DrawingContext d,double time){
            d.DrawRoundedRectangle(window,edge,new Rect(-95,-58,190,116),19,19);
            d.DrawEllipse(pin,null,new Point(-73,-37),5,5);
            d.DrawEllipse(mint,null,new Point(-56,-37),5,5);
            d.DrawEllipse(ice,null,new Point(-39,-37),5,5);
            d.DrawGeometry(null,brackets,left);
            d.DrawGeometry(null,slash,stroke);
            d.DrawGeometry(null,brackets,right);
            d.PushOpacity(.22+.78*Stage.Smooth(.5+1.12*Math.Cos(time*Tau/1.15)));
            d.DrawLine(cursor,new Point(61,33),new Point(77,33));
            d.Pop();
        }
        internal static void Draw(DrawingContext dc,bool big,bool board,double seconds){
            if(board)Glasses(dc,big,seconds);
            double scale=big?.91:1.16;
            double x=big?300:376,y=(big?-514:-516)+7*Math.Sin(Tau*seconds/3.9);
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,x,y));
            dc.DrawRoundedRectangle(shade,null,new Rect(-91,-53,184,120),18,18);
            if(board)Board(dc,seconds);else Code(dc,seconds);
            Stage.Star(dc,-73,-87,14+8*Math.Sin(seconds*3),board?pin:ice);
            Stage.Star(dc,-46,-77,7+4*Math.Cos(seconds*3),board?mint:cream);
            dc.Pop();
        }
    }
}
