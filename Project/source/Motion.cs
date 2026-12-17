using System;
using System.Windows;
using System.Windows.Media;
using Forms=System.Windows.Forms;
namespace TwinDragon {
    sealed partial class Companion {
        const int Roam=0,Rest=1,Work=2,West=3,East=4;
        Act act=Act.Idle;
        int direction=-1,mode,beat,excursion=-1;
        double phaseTime,runFor=6,subpixel,restTime;
        bool paused;
        Rect workArea;
        double HalfFade {get{return pref.Effects && SystemParameters.ClientAreaAnimation?.125:0;}}
        double StepHeight {get{return layout.H*(journey.Large?1:Stage.Ratio);}}
        // The old and new poses never overlap. This avoids double arms and
        // mirrored ghost feet during a turn. The click target stays live.
        Act next;
        int nextDir;
        double nextSpan;
        bool changing;
        double transition;
        const double Forever=double.PositiveInfinity;
        void Begin(Act a,int sign,double duration){
            if(a==act && (a!=Act.Walk||direction==sign)){
                changing=false;transition=0;runFor=duration;
                return;
            }
            next=a;nextDir=sign;nextSpan=duration;
            
            if(HalfFade<=0){Commit();transition=0;}
            else {changing=true;transition=-HalfFade;}
        }
        void Commit(){
            act=next;direction=nextDir;runFor=nextSpan;phaseTime=0;
            changing=false;
        }
        double Room(int dir){
            return Math.Max(0,dir<0?Left-workArea.Left:workArea.Right-layout.W-Left);
        }
        void Prime(){
            mode=pref.Mode;
            if(mode==West||mode==East)mode=Rest;
            SelectMode(mode,false);
            if(changing){Commit();transition=0;}
        }
        void SelectMode(int which,bool notify){
            CancelFX();
            mode=which;paused=false;beat=0;transition=0;changing=false;
            pref.Mode=which;
            string label="自动活动";
            if(mode==Roam)Begin(Act.Idle,1,notify?3.2:6);
            if(mode==Rest){Begin(Act.Idle,1,Forever);label="原地待机";}
            if(mode==Work){Begin(Act.Type,1,Forever);label="敲键盘";}
            if(mode==West||mode==East){
                int dir=mode==West?-1:1;
                if(Room(dir)<2){
                    dir=-dir;mode=dir<0?West:East;
                    pref.Mode=mode;label="到边缘啦，换个方向";
                }else label=dir<0?"向左走":"向右走";
                Begin(Act.Walk,dir,Forever);
            }
            if(notify){Tip(label,1.25);Queue();if(desk!=null)desk.RefreshStudy();}
        }
        void Pause(){
            if(FXFlying)EndFling();
            paused=!paused;RefreshDesktop();
            Tip(paused?"已暂停 · 再按 P 继续":"继续活动",1.5);
        }
        void NextBeat(){
            if(mode!=Roam)return;
            int b=beat++%6;
            switch(b){
                case 0: case 4:
                    int dir=b==0?(Room(-1)>Room(1)?-1:1):-excursion;
                    if(b==0)excursion=dir;
                    if(Room(dir)<StepHeight*.34)dir=-dir;
                    double cycle=Player.Period(journey.Large);
                    double stride=cycle*Player.Speed(journey.Large)*StepHeight;
                    int steps=Math.Min(6,(int)Math.Floor(2*Room(dir)/stride));
                    if(steps>=1)Begin(Act.Walk,dir,cycle*.5*steps);
                    else Begin(Act.Idle,1,1.6);
                    break;
                case 1:Begin(Act.Idle,1,1.8);break;
                case 2:Begin(Act.Type,1,beat<6?8:12);break;
                case 3:Begin(Act.Idle,1,beat<6?4:9);break;
                default:Begin(Act.Idle,1,18.5);break;
            }
        }
        void Boundary(){
            if(mode==Roam){NextBeat();return;}
            mode=Rest;pref.Mode=Rest;
            Begin(Act.Idle,1,Forever);Queue();
        }
        void MoveFeet(double from,double to){
            bool big=journey.Large;
            double delta=(Player.Distance(big,to)-Player.Distance(big,from))*StepHeight;
            if(delta<.0001)return;
            double nx=Left+subpixel+direction*delta;
            double lo=workArea.Left,hi=Math.Max(lo,workArea.Right-layout.W);
            double exact=Math.Min(hi,Math.Max(lo,nx));
            double rounded=Math.Round(exact*dpiX)/dpiX;
            subpixel=exact-rounded;
            if(Math.Abs(Left-rounded)>.01)Left=rounded;
            if(nx<lo-.001||nx>hi+.001)Boundary();
        }
        void Look(double dt){
            var p=Forms.Control.MousePosition;
            double x=p.X/dpiX-Anchor.X;
            double y=p.Y/dpiY-Anchor.Y+StepHeight*(journey.Large?.82:.67);
            double f=1-Math.Exp(-dt*6.7);
            double reach=Math.Max(160,StepHeight*.94);
            double gain=.38+.62*(1-Stage.Smooth((Math.Sqrt(x*x+y*y)-360)/660));
            Player.GazeX+=(gain*Math.Tanh(x/reach)-Player.GazeX)*f;
            Player.GazeY+=(gain*Math.Tanh(y/reach)-Player.GazeY)*f;
        }
        void Animate(double dt){
            if(transition!=0 || changing){
                transition+=dt;
                if(changing && transition>=0)Commit();
                if(transition>=HalfFade){if(changing)Commit();transition=0;}
                return;
            }
            if(act==Act.Idle){
                restTime+=dt;
                Look(dt);
            }
            double inc=Math.Min(dt,runFor);
            runFor-=inc;
            double from=phaseTime;
            phaseTime+=inc;
            if(act==Act.Walk)MoveFeet(from,phaseTime);
            if(!changing && runFor<=.000001) NextBeat();
        }
        void PaintActor(DrawingContext dc,double x,double bottom,double full,double form){
            double fade=(HalfFade>0 && (transition!=0 || changing))?Stage.Smooth(1-Math.Abs(transition)/HalfFade):0;
            double time=act==Act.Idle?restTime:phaseTime;
            if(fade>0)dc.PushOpacity(1-.995*fade);
            stage.Draw(dc,x+subpixel,bottom,full,form,act,time,direction);
            if(fade>0){
                dc.Pop();
                double h=full*(form>=.5?1:Stage.Ratio);
                var c=new Point(x,bottom-h*.405);
                Stage.Glow(dc,c,h*.39,h*.48,Color.FromArgb((byte)(183*fade),232,219,255));
                for(int i=0;i<10;i++){
                    double t=i*.62831853+transition,r=h*(.23+.08*Math.Sin(i*9.2)+.32*transition);
                    Stage.Star(dc,x+Math.Cos(t)*r,c.Y+Math.Sin(t)*r,fade*h*(i%2==0?.047:.022),Brushes.FloralWhite);
                }
            }
        }
        void Tick(object sender,EventArgs e){
            double now=Now;
            if(tucked||apiOpen||closetOpen||menu||dayHidden||WindowState==WindowState.Minimized){StopFrames();return;}
            if(down&&!dragged){
                if(now-pressedAt<LongPress){last=now;return;}
                dragged=true;StartLift(press,now);
            }
            double elapsed=now-last;
            bool quick=acting>=0||NightQuick||LiftActive||FXFlying||journey.Moving||transition!=0||changing||(!DayVisible&&act==Act.Walk)||(DayGesture&&!DayTyping);
            if(elapsed<(quick?.006:.029))return;
            double dt=Math.Min(.080,elapsed);last=now;
            if(LiftActive)TickLift(dt);
            else if(journey.Moving)journey.Advance(dt);
            else if(!TickAct(dt)&&!paused&&!FXTick(dt)&&!StepDay(dt))Animate(dt);
            if(paused&&acting<0&&!LiftActive&&!journey.Moving&&now>=hintEnd)StopFrames();
            figure.InvalidateVisual();
        }
    }
}
