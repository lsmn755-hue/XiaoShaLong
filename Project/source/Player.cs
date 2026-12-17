using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    enum Act { Idle, Walk, Type }

    // All forms share one animation clock. Build the garment layers on demand,
    // retaining only the active walking and typing rigs. No copies of a full
    // frame sequence are stored for each dress.
    static class Player {
        static readonly IdleRig[] original=new IdleRig[2], current=new IdleRig[2];
        static Outfit outfit;
        static Walk walk;
        static Typing typing;
        internal static double GazeX=0,GazeY=0;
        internal static Outfit Dress{
            get{return outfit;}
            set{
                if(value==outfit)return;
                current[0]=current[1]=null;
                walk=null;typing=null;outfit=value;
            }
        }
        internal static double Speed(bool big){return Walk.Stride(big)*.001/Period(big);}
        internal static double Period(bool big){return Walk.Period(big);}
        internal static double Distance(bool big,double seconds){return Math.Max(0,seconds)*Speed(big);}
        static IdleRig Original(bool big){
            int n=big?1:0;
            return original[n]??(original[n]=new IdleRig(big));
        }
        internal static IdleRig Rig(bool big){
            int n=big?1:0;
            return current[n]??(current[n]=Original(big).Styled(outfit));
        }
        internal static ImageSource Portrait(Outfit dress,bool big,int pixelHeight){
            int sz=Math.Min(1400,Math.Max(64,pixelHeight));
            var frame=new RenderTargetBitmap(sz,sz,96,96,PixelFormats.Pbgra32);
            var v=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
            using(var d=v.RenderOpen()){
                double h=sz*.961;
                d.PushTransform(new MatrixTransform(h*.001,0,0,h*.001,sz*.5,sz*.982));
                Original(big).Styled(dress).Draw(d,.45,0,0,new CarryPose{Posed=true});
                d.Pop();
            }
            frame.Render(v);frame.Freeze();return frame;
        }
        internal static void Draw(DrawingContext d,Act act,bool big,double seconds,double x,double floor,double standingHeight,int direction){
            double h=standingHeight;
            Stage.Glow(d,new Point(x,floor-.006*h),h*(act==Act.Type?.43:act==Act.Walk?.202:.247),
                       h*.024,Color.FromArgb(94,52,32,90));
            d.PushTransform(new MatrixTransform(act==Act.Walk&&direction<0?-h*.001:h*.001,0,0,h*.001,x,floor));
            if(act==Act.Walk){
                if(walk==null)walk=new Walk(outfit);
                walk.Draw(d,big,seconds/Period(big));
            }else if(act==Act.Type){
                if(typing==null)typing=new Typing(outfit);
                typing.Draw(d,big,seconds/4.0);
            }else Rig(big).Draw(d,seconds,GazeX,GazeY);
            d.Pop();
        }
    }
}