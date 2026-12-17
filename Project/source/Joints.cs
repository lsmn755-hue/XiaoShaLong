using System;
using System.Windows;
using System.Windows.Media;
namespace TwinDragon {
    sealed partial class IdleRig {
        // The bell sleeve is split at the elbow. Both halves keep an overlapping
        // round cuff so the shoulder and wrist stay connected throughout flexion.
        readonly Geometry[] upper=new Geometry[3],lower=new Geometry[3];
        void Sleeve(DrawingContext d,int side,double flex){Fold(d,side,flex,false);}
        void Fold(DrawingContext d,int side,double flex,bool cheekRest){
            var shape=big?(side<0?leftN:rightN):(side<0?leftQ:rightQ);
            int x=big?819:836, y=big?123:144;
            if(Math.Abs(flex)<.05){
                d.PushClip(shape);Place(d,arms,x,y);d.Pop();return;
            }
            double px=big?(side<0?898:1179):(side<0?921:1179),py=cheekRest?(big?379:365):(big?409:397);
            int k=cheekRest?2:side<0?0:1;
            if(upper[k]==null){
                Geometry joint=new EllipseGeometry(new Point(px,py),big?55:49,big?38:35);
                var top=new RectangleGeometry(new Rect(800,80,480,py-80));
                var bottom=new RectangleGeometry(new Rect(800,py,480,620-py));
                upper[k]=new CombinedGeometry(GeometryCombineMode.Intersect,shape,new CombinedGeometry(GeometryCombineMode.Union,top,joint));
                lower[k]=new CombinedGeometry(GeometryCombineMode.Intersect,shape,new CombinedGeometry(GeometryCombineMode.Union,bottom,joint));
                upper[k].Freeze();lower[k].Freeze();
            }
            d.PushClip(upper[k]);Place(d,arms,x,y);d.Pop();
            d.PushTransform(new RotateTransform(side*flex,px,py));
            d.PushClip(lower[k]);Place(d,arms,x,y);d.Pop();d.Pop();
        }
        static readonly Brush rose=Stage.Ink("#F07385"),cheek=Stage.Ink("#BCB75873"),
                              skin=Stage.Ink("#FFE8DD"),lip=Stage.Ink("#A74461"),tongue=Stage.Ink("#FFADB3");
        static readonly Geometry smile=Shape("M-16,-2 Q0,3 16,-2 C9,22 -11,21 -16,-2 Z");
        static readonly Geometry curl=Shape("M-9,2 Q-4,-5 0,0 Q4,3 9,-3");
        void Expression(DrawingContext d,CarryPose pose){
            if(pose.Blush>.005){
                d.PushOpacity(Math.Min(1,pose.Blush));
                for(int j=0;j<2;j++){
                    double x=(j==0?ex:ex2)+(j==0?-8:8),y=(j==0?ey:ey2)+28;
                    Stage.Glow(d,new Point(x,y),47,23,Color.FromArgb(170,255,91,121));
                    for(int n=-1;n<=1;n++){
                        d.DrawLine(new Pen(cheek,1.8),new Point(x+n*8-3,y+4),new Point(x+n*8+2,y-4));
                    }
                }
                d.Pop();
            }
            if(pose.Pout>.005||pose.Smile>.005){
                d.PushTransform(new TranslateTransform(big?235:219,big?435:427));
                d.PushOpacity(Math.Min(1,pose.Pout+pose.Smile));
                Stage.Glow(d,new Point(),39,17,Color.FromArgb(255,255,232,221));
                if(pose.Pout>.005){
                    d.DrawEllipse(skin,null,new Point(),20,6.4);
                    d.DrawGeometry(null,new Pen(lip,2.5){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},curl);
                }else{
                    d.DrawGeometry(lip,new Pen(lip,1.5),smile);
                    d.DrawEllipse(tongue,null,new Point(0,9),8.9,4);
                }
                d.Pop();d.Pop();
            }
        }
    }
}
