using System;
using System.Windows;
using System.Windows.Media;

namespace TwinDragon {
    sealed partial class Companion {
        // Lifting temporarily takes over drawing, not the chat/study/sleep state.
        // Screen positions, offsets and velocities are all in device-independent units.
        const double LongPress=.38, DropTime=.46;
        double pressedAt,liftAge,dropAge,bank,bankRate,trail,flap,shock;
        double liftSpeed,liftGrabX,liftGrabY,lastPointerAt;
        Point liftPointer;
        Vector pendingPull,handVelocity;
        bool liftHeld,liftActive,launched;
        int lifts;
        string liftLine,heldLine;
        bool LiftHeld {get{return liftHeld;}}
        bool LiftActive {get{return liftActive;}}
        static double LimitLift(double x,double min,double max){return Math.Max(min,Math.Min(max,x));}

        void StartLift(Point pointer,double now){
            if(LiftHeld)return;
            // Do not leave an almost invisible halfway frame under the pointer.
            journey.Select(journey.Large,true);
            if(changing)Commit();
            transition=0;
            liftHeld=liftActive=true;launched=false;
            liftAge=.032;dropAge=bank=bankRate=trail=flap=shock=liftSpeed=0;
            pendingPull=handVelocity=new Vector();
            liftPointer=pointer;lastPointerAt=now;
            var p=pointer-Anchor;
            liftGrabX=LimitLift(p.X/StepHeight,-.13,.13);
            liftGrabY=LimitLift(-p.Y/StepHeight,.44,.85);
            heldLine=null;
            liftLine=IsSleeping?"唔…天亮了吗？":IsStudying?"带着课本一起走！":fxWaiting?"我还在想呢…":
                act==Act.Type?"等我敲完这个字！":(lifts++%3==0?"诶？要带我去哪儿？":lifts%3==2?"哇，飞起来了！":"小心我的尾巴呀！");
            hintEnd=0;
            figure.InvalidateVisual();Frames();
        }
        void TrackLift(Point pointer,double now){
            if(!liftHeld)return;
            pendingPull+=pointer-liftPointer;
            liftPointer=pointer;lastPointerAt=now;
        }
        void FinishLift(bool cancelled){
            if(!liftActive)return;
            liftHeld=false;
            if(cancelled){
                liftActive=false;
                figure.InvalidateVisual();return;
            }
            dropAge=0;launched=FXFlying;
            // Even a very short mouse flick gets a visible pickup and landing.
            liftAge=Math.Max(.084,liftAge);
            if(launched)liftLine=NightActive?"唔…晃晃悠悠的…":"哇——慢一点！";
            figure.InvalidateVisual();Frames();
        }
        void TickLift(double dt){
            if(!liftActive||dt<=0)return;
            liftAge+=dt;
            if(liftHeld && liftAge>=2.4 && heldLine==null)
                heldLine=NightActive?"唔…再睡一会儿…":liftSpeed>.55?"慢点，我的头发乱啦！":"嘿，我会自己飞哦。";
            if(!paused && act==Act.Idle)restTime+=dt;
            if(!liftHeld && FXFlying){
                double before=fxSpeed;
                AdvanceFling(dt);
                if(before*fxSpeed<0){shock=1;bankRate=-bankRate*.55;}
            }
            if(!liftHeld && !FXFlying){
                dropAge+=dt;
                if(dropAge>=DropTime){
                    liftActive=false;
                    if(murmur&&Now>=hintEnd&&!IsSleeping&&!IsStudying&&!fxWaiting&&!paused){
                        if(launched)Tip("呼，终于停下来了。",1.6);
                        else if(liftAge>1.5)Tip("就待在这里啦。",1.45);
                    }
                    return;
                }
            }
            // Accumulate every pointer event between paints, then filter over real
            // time. One event burst and many tiny deltas produce the same response.
            Vector wanted=new Vector(fxSpeed,0);
            if(liftHeld){
                wanted=pendingPull/dt;
                if(Now-lastPointerAt>.18)wanted=new Vector();
            }
            pendingPull=new Vector();
            if(wanted.Length>2600)wanted*=2600/wanted.Length;
            handVelocity+=(wanted-handVelocity)*(1-Math.Exp(-dt/.064));
            liftSpeed=Math.Tanh(handVelocity.Length/(StepHeight*2.65));
            double speedX=Math.Tanh(handVelocity.X/(StepHeight*2.25));
            double target=(journey.Large?8.0:10.0)*speedX;
            // Damped angular spring about the grab point. Hair and hem follow later.
            for(double left=dt;left>1e-8;left-=.008){
                double step=Math.Min(.008,left);
                bankRate+=step*(235*(target-bank)-19*bankRate);
                bank+=step*bankRate;
                trail+=(bank-trail)*(1-Math.Exp(-step*10));
            }
            flap+=dt*(9.6+6*liftSpeed+4*Math.Exp(-liftAge*3));
            shock=Math.Max(0,shock-dt*3.8);
        }
        static void LandingLight(DrawingContext dc,double x,double y,double h,double time){
            if(time<=0||time>=1)return;
            for(int j=0;j<6;j++){
                int sign=j%2==0?1:-1;
                double s=j/2;
                Stage.Star(dc,x+sign*h*(.080+.043*s+(.110+.019*s)*time),
                    y-h*(.018+(.055+.033*s)*Math.Sin(Math.PI*time)),h*(.021-.003*s)*Math.Sin(Math.PI*time),
                    j%3==0?Wishes.Gold:Wishes.Violet);
            }
        }
        void PaintLift(DrawingContext dc,double x,double floor,double full,double form){
            bool tall=journey.Large;
            double h=StepHeight,t=liftAge;
            double pick=Stage.Smooth(t/.156),settle=Stage.Smooth(dropAge/.376);
            double weight=pick*(1-settle);
            double flight=pick*(1-Stage.Smooth(dropAge/.186));
            double bob=Math.Sin(flap-.75);
            double reaction=1-Stage.Smooth((t-.22)/.48);
            double blink=Math.Max(shock,Math.Max(
                Stage.Smooth((t-.055)/.05)*Stage.Smooth((.225-t)/.095),
                Stage.Smooth((dropAge-.114)/.06)*Stage.Smooth((.307-dropAge)/.088)));
            if(NightActive && acting<0 && NightIndex()>=0){
                // Lift the whole curled pose from its support point. The bed
                // clears the floor before any rotation and lands level again.
                double angle=flight*LimitLift(.39*bank+1.15*Math.Sin(flap*.44),-4.1,4.1);
                double rise=h*flight*(.064+.008*bob);
                if(dropAge>.19 && dropAge<.36)rise+=h*.009*Math.Sin(Math.PI*(dropAge-.19)/.17);
                Stage.Glow(dc,new Point(x,floor-.007*h),h*(.29-.083*flight),h*.021,
                    Color.FromArgb((byte)(76-54*flight),55,40,94));
                dc.PushTransform(new RotateTransform(angle,x,floor-rise-.22*h));
                PaintNight(dc,x,floor-rise,full,form);
                FXPaint(dc,x,floor-rise,full,form);
                dc.Pop();
                if(pref.Effects)LandingLight(dc,x,floor,h,(dropAge-.14)/.32);
                if(murmur){
                    string line=heldLine??liftLine;
                    double a=Stage.Smooth(t/.12)*Stage.Smooth((DropTime-dropAge)/.24);
                    Stage.Hint(dc,line,x,Math.Max(20,floor-h*NightHeight(tall)-rise-30),a,
                        Math.Min(1,(layout.W-8)/Math.Max(172,line.Length*13+44)));
                }
                return;
            }
            bool seated=act==Act.Type;
            double resume=seated?Stage.Smooth((dropAge-.34)/.10):0;
            // Switch to the seated silhouette at the landing beat. Keeping the
            // actor opaque avoids a missing frame or a double face on the way down.
            if(resume>=.5){
                PaintActor(dc,x,floor,full,form);FXPaint(dc,x,floor,full,form);
            }else{
                double pullY=Math.Tanh(handVelocity.Y/(h*2.6));
                double turn=weight*(bank+1.5*Math.Sin(4.2*t)+1.6*pullY);
                double height=flight*Math.Min(18,h*(.055+.008*bob+.010*pullY));
                // Both feet return to the same floor. A little rebound eases the stop.
                if(dropAge>.188&&dropAge<.363)height+=h*.012*Math.Sin((dropAge-.188)*Math.PI/.175);
                double rootX=x+subpixel;
                Stage.Glow(dc,new Point(rootX,floor-.006*h),h*(.247-.068*flight),h*.022,
                    Color.FromArgb((byte)(94-69*flight),52,32,90));
                var c=new CarryPose();
                c.Wing=weight*(-10-13*Math.Sin(flap)-6*reaction-3*liftSpeed);
                c.Arm=weight*(10+5*Math.Sin(flap*.5+.14)+4*reaction+2*liftSpeed);
                c.Hair=weight*(.58*trail+2.6*Math.Sin(4.2*t-.54));
                c.Skirt=weight*(.39*trail+2.3*Math.Sin(4.2*t-.36));
                c.Tail=weight*(-8+8*Math.Sin(flap*.52-.74)+.61*trail);
                c.Head=weight*(-.55*bank+2.1*Math.Sin(4.2*t-.92)+1.8*pullY);
                c.Surprise=weight*Math.Max(reaction,Math.Max(shock,.63*liftSpeed));
                c.Blink=Math.Max(blink,IdleRig.Sleeping?1-weight:0);
                double gx=Player.GazeX*(1-weight)+weight*Math.Tanh(liftGrabX*5+bank*.103);
                double gy=Player.GazeY*(1-weight)+weight*(.64-.96*reaction-.46*liftGrabY+.20*bob);
                dc.PushTransform(new MatrixTransform(h*.001,0,0,h*.001,rootX,floor-height));
                dc.PushTransform(new RotateTransform(turn,1000*liftGrabX,-1000*liftGrabY));
                Player.Rig(tall).Draw(dc,restTime,c.Blink>.96?0:gx,gy,c);
                dc.Pop();dc.Pop();

            }
            if(pref.Effects){
                LandingLight(dc,x,floor,h,(dropAge-.14)/.32);
                if(resume>0)Stage.Glow(dc,new Point(x,floor-h*.42),.38*h,.46*h,
                    Color.FromArgb((byte)(202*Math.Sin(resume*Math.PI)),241,221,255));
                if(reaction>0){
                    double a=Stage.Smooth(t/.086)*reaction;
                    double xx=x+h*(tall?.16:.24),yy=floor-h*(tall?.91:.88)-Math.Min(16,h*.06);
                    Stage.Star(dc,xx,yy,.052*h*a,Wishes.Gold);
                    Stage.Star(dc,xx+.058*h,yy+.053*h,.028*h*a,Wishes.Violet);
                }
            }
            if(murmur){
                string text=launched?liftLine:(heldLine??liftLine);
                double amount=Stage.Smooth(t/.075)*Stage.Smooth((DropTime-dropAge)/.24);
                double spoken=t-dropAge;
                if(!launched&&spoken>2.1)amount*=spoken<2.4?Stage.Smooth((2.4-spoken)/.3):
                    heldLine==null?0:Stage.Smooth((spoken-2.4)/.18)*Stage.Smooth((5.3-spoken)/.45);
                Stage.Hint(dc,text,x,Math.Max(19,floor-h-42),amount,
                    Math.Min(1.09,(layout.W-8)/Math.Max(172,text.Length*13+44)));
            }
        }
    }
}
