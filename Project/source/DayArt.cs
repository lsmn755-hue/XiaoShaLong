using System;
using System.Windows;
using System.Windows.Media;

namespace TwinDragon {
    sealed partial class Companion {
        // A long exhale and asymmetric arm lift. The sleeve is hinged at the
        // existing elbow so both cuffs remain attached throughout the stretch.
        static void Stretch(DrawingContext dc,bool big,double t,double rest){
            double open=Stage.Smooth((t-.34)/1.28)*Stage.Smooth((5.52-t)/1.38);
            double follow=Stage.Smooth((t-.66)/1.18)*Stage.Smooth((5.24-t)/1.08);
            double side=Math.Sin((t-1.12)*1.65)*open;
            var p=new CarryPose{Posed=true,Arm=49*open,
                LeftArm=4*side,RightArm=-7*side,LeftElbow=-33*follow,RightElbow=-38*follow,
                Hair=2*side,Lean=15*side,Head=6*side-5*open,Tail=-15*follow+side*6,
                Wing=-18*open,Still=open*.72,Bow=.24*Beat(t,0,.41,.96)+.26*Beat(t,4.34,5.17,5.94),
                Blink=Stage.Smooth((t-.54)/.32)*Stage.Smooth((3.90-t)/.47),Smile=.76*open};
            Player.Rig(big).Draw(dc,rest,Player.GazeX*(1-open),-.68*open,p);
            for(int i=0;i<4;i++){
                double f=Beat(t,1.03+i*.45,1.58+i*.45,2.51+i*.45);
                Stage.Star(dc,(i%2==0?1:-1)*((big?273:332)+i*16),(big?-876:-712)-42*f,31*f,Wishes.Gold);
            }
        }
        void DrawDay(DrawingContext dc,double x,double y,double height,double form){
            bool big=form>=.5;
            double h=height*(big?1:Stage.Ratio),unit=h/1000;
            double px=x+subpixel;
            if(DayTyping){
                double time=dayTypeOffset+dayElapsed;
                double light=dayBend&&!journey.Moving?Beat(dayElapsed,.17,.32,.55):0;
                if(!DaySitting){
                    double f=Stage.Smooth(dayElapsed/.35);
                    var p=new CarryPose{Posed=true,Sit=f,Bow=.45*f,Head=5*f,Lean=8*f,Blink=light,
                        Wing=12*f,Tuck=.57*f,Tail=-9*f,LeftArm=12*f,RightArm=14*f,LeftElbow=52*f,RightElbow=48*f};
                    Stage.Glow(dc,new Point(px,y-.006*h),.26*h,.024*h,Color.FromArgb(94,52,32,90));
                    dc.PushTransform(new MatrixTransform(unit,0,0,unit,px,y));
                    Player.Rig(big).Draw(dc,restTime,Player.GazeX*(1-f),.7*f,p);dc.Pop();
                }else{
                    stage.Draw(dc,px,y,height,form,Act.Type,time,1);
                    dc.PushOpacity(Stage.Smooth(Math.Abs(form-.5)/.235)*Stage.Smooth(dayElapsed/.57));
                    dc.PushTransform(new MatrixTransform(unit,0,0,unit,px,y));
                    FocusArt.Draw(dc,big,dayScene==DayScene.Board,time);
                    dc.Pop();dc.Pop();
                }
                if(light>.001){
                    var center=new Point(px,y-.45*h);
                    Stage.Glow(dc,center,h*.5,h*.5,Color.FromArgb((byte)(206*light),246,230,255));
                    for(int i=0;i<7;i++){
                        double a=i*.898+dayElapsed;
                        Stage.Star(dc,px+.34*h*Math.Cos(a),center.Y+.33*h*Math.Sin(a),.037*h*light,Wishes.Light);
                    }
                }
                return;
            }
            if(journey.Moving||dayScene==DayScene.QuietIdle){
                stage.Draw(dc,px,y,height,form,Act.Idle,restTime,1);return;
            }
            Stage.Glow(dc,new Point(px,y-.006*h),.247*h,.024*h,Color.FromArgb(94,52,32,90));
            dc.PushTransform(new MatrixTransform(unit,0,0,unit,px,y));
            if(dayScene==DayScene.Stretch)Stretch(dc,big,dayElapsed,restTime);
            else Leisure.Draw(dc,big,dayScene==DayScene.Hello?"hello":dayScene==DayScene.Play?"play":"yawn",dayElapsed,restTime);
            dc.Pop();
        }
    }
}
