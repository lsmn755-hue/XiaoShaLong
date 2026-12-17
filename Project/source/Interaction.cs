using System;
using System.Windows;
using System.Windows.Media;

namespace TwinDragon {
    sealed partial class Companion {
        // A temporary pose is independent of the user's selected movement mode.
        // A short reaction can play over a study session or a pending reply.
        string fxSession="",fxMoment="";
        bool fxWaiting,fxOwnsPose,fxRestorePause,fxSavedLarge;
        Act fxSavedAct;
        double fxSavedPhase,fxTimer,fxClock;
        internal bool IsSleeping {get{return fxSession=="sleep";}}
        internal bool IsStudying {get{return fxSession=="study";}}
        internal string ReactionKind {
            get{return NightActive?fxSession:fxMoment!=""?fxMoment:fxWaiting?"thinking":fxSession;}
        }

        internal void React(string kind){
            if(closed)return;
            if(kind=="wake"||kind=="study"||kind=="sleep")dayNap=false;
            if(kind=="study"||kind=="sleep")day.ResetWork();
            if(kind!="done")DayInterruption();
            if(NightActive && (kind=="thinking"||kind=="done")){
                fxWaiting=kind=="thinking";return;
            }
            if(kind!="done" || ActingKey=="think")StopAct();
            if(NightActive && (kind=="pet"||kind=="feed")){
                nightRub=0;nightFood=kind=="feed";Frames();return;
            }
            if(kind=="sleep" || kind=="wake" || kind=="study")clickDelay.Stop();
            if(kind=="sleep")StartNight();
            switch(kind){
                case "pet":case "feed":
                    fxMoment=kind;fxTimer=0;break;
                case "sleep":case "study":
                    fxSession=kind;fxMoment="";fxClock=0;fxTimer=0;break;
                case "thinking":
                    fxWaiting=true;break;
                case "done":
                    if(!fxWaiting)return;
                    fxWaiting=false;break;
                case "wake":
                    if(IsSleeping)StartMorning();
                    else if(!NightActive)fxSession=fxMoment="";
                    break;
                default:return;
            }
            if(FXFlying)EndFling();
            ApplyReaction();
            if(kind=="thinking"&&autoAct&&!IsSleeping)Perform("think");
            figure.InvalidateVisual();Frames();
        }
        void ApplyReaction(){
            string kind=ReactionKind;
            if(kind==""){RestoreReaction();return;}
            if(!fxOwnsPose){
                // If an action change is in progress, return to the requested pose.
                if(changing)Commit();
                transition=0;
                fxOwnsPose=true;fxSavedAct=act;fxSavedPhase=phaseTime;
                fxSavedLarge=journey.Large;fxRestorePause=paused;
            }
            paused=false;
            var pose=(kind=="thinking"||kind=="study")?Act.Type:Act.Idle;
            if(pose!=act){act=pose;phaseTime=0;}
            IdleRig.Sleeping=kind=="sleep";
        }
        void RestoreReaction(){
            if(!fxOwnsPose)return;
            IdleRig.Sleeping=false;
            fxOwnsPose=false;
            act=fxSavedAct;
            phaseTime=fxSavedPhase;
            if(act==Act.Walk && fxSavedLarge!=journey.Large){
                double rate=Player.Period(journey.Large)/Player.Period(fxSavedLarge);
                phaseTime*=rate;runFor*=rate;
            }
            if(fxRestorePause)paused=true;
        }
        void CancelFX(){
            DayInterruption();dayNap=false;
            StopAct();
            if(!down)FinishLift(true);
            if(FXFlying)EndFling();
            fxSession=fxMoment=""; fxWaiting=false;
            RestoreReaction();
        }

        // Keep a short input history rather than deriving velocity from one
        // event. A held pointer at the edge should still give a soft landing.
        readonly double[] fxXs=new double[32],fxTs=new double[32];
        int fxCount;
        double fxSpeed;
        bool FXFlying {get{return fxSpeed!=0;}}
        void FXPress(){
            if(FXFlying)EndFling();
            fxCount=0;SampleDrag(press.X,Now);
        }
        void SampleDrag(double x,double t){
            int start=0;
            while(start<fxCount&&(t-fxTs[start]>.145 || fxCount-start>=fxXs.Length))start++;
            if(start>0){
                fxCount-=start;
                Array.Copy(fxTs,start,fxTs,0,fxCount);
                Array.Copy(fxXs,start,fxXs,0,fxCount);
            }
            if(fxCount>0 && t-fxTs[fxCount-1]<.003)fxCount--;
            fxXs[fxCount]=x;fxTs[fxCount++]=t;
        }
        double ThrowVelocity(double t){
            if(fxCount<2)return 0;
            int lastSample=fxCount-1;
            double delta=t-fxTs[0],x=fxXs[lastSample];
            if(delta<.018 || delta>.175 || t-fxTs[lastSample]>.060)return 0;
            int moving=lastSample-1;
            while(moving>=0&&Math.Abs(x-fxXs[moving])<3.5)moving--;
            if(moving<0||t-fxTs[moving]>.083)return 0;
            double dx=x-fxXs[0],v=dx/delta;
            if(Math.Abs(dx)<30||Math.Abs(v)<480||v*(x-fxXs[moving])<=0)return 0;
            return Math.Sign(v)*Math.Min(2080,Math.Abs(v)*.91);
        }
        void FXRelease(bool wasDrag){
            if(!wasDrag)return;
            // A deliberate drop ends a manual walk. During automatic play
            // it starts a new quiet interval at the chosen desktop position.
            if(mode==West||mode==East||mode==Roam){
                if(mode!=Roam)mode=Rest;
                if(fxOwnsPose){fxSavedAct=Act.Idle;fxSavedPhase=0;}
                else {act=Act.Idle;phaseTime=0;}
                runFor=mode==Roam?8:Forever;beat=0;transition=0;changing=false;
            }
            fxSpeed=paused||workArea.Width<=layout.W+6?0:ThrowVelocity(Now);
            if(FXFlying)Frames();
            figure.InvalidateVisual();
        }
        void EndFling(){
            fxSpeed=0;subpixel=0;
            if(!closed)Queue();
        }
        void AdvanceFling(double dt){
            double lo=workArea.Left,hi=Math.Max(lo,workArea.Right-layout.W);
            if(hi-lo<6){EndFling();return;}
            double speed=fxSpeed,decay=Math.Exp(-3.72*dt);
            double x=Left+subpixel+speed*(1-decay)/3.72;
            fxSpeed*=decay;
            if(x<lo||x>hi){
                double edge=x<lo?lo:hi;
                x=edge-(x-edge)*.46;fxSpeed*=-.46;
            }
            x=Math.Max(lo,Math.Min(hi,x));
            double round=Math.Max(lo,Math.Min(hi,Math.Round(x*dpiX)/dpiX));
            subpixel=x-round;
            if(Math.Abs(Left-round)>.001)Left=round;
            if(Math.Abs(fxSpeed)<16)EndFling();
        }

        bool FXTick(double dt){
            bool sailing=FXFlying;
            if(sailing)AdvanceFling(dt);
            if(!fxOwnsPose){
                if(!sailing)return false;
                if(act==Act.Idle){restTime+=dt;Look(dt);}
                if(act==Act.Type)phaseTime+=dt;
                return true;
            }
            fxClock+=dt;
            string kind=ReactionKind;
            if(NightActive){NightTick(dt);return true;}
            if(fxMoment!=""){
                fxTimer+=dt;
                if(fxTimer>=(kind=="pet"?2.15:2.6)){
                    fxMoment="";
                    ApplyReaction();
                    return true;
                }
            }
            if(act==Act.Type){phaseTime+=dt;return true;}
            restTime+=dt;
            double yaw=0,pitch=0;
            if(kind=="pet"){
                IdleRig.Sleeping=fxTimer>.25&&fxTimer<1.05;
                pitch=-.57*Math.Sin(Math.PI*Math.Min(1,fxTimer/1.53));
                yaw=.42*Math.Sin(5*fxTimer);
            }else{
                IdleRig.Sleeping=fxTimer>1.14&&fxTimer<1.47;
                yaw=-.8*(1-Stage.Smooth((fxTimer-.68)/.53));
                pitch=.92-.82*Stage.Smooth((fxTimer-.7)/.54);
            }
            double f=1-Math.Exp(-dt*8);
            Player.GazeX+=(yaw-Player.GazeX)*f;
            Player.GazeY+=(pitch-Player.GazeY)*f;
            return true;
        }

        static class Wishes {
            internal static readonly Brush Bloom=Stage.Ink("#FFE0DE"),Peach=Stage.Ink("#FF86AA"),
                Light=Stage.Ink("#FFF9EF"), Shadow=Stage.Ink("#483B2558"),Gold=Stage.Ink("#FFF1AE"),
                Purple=Stage.Ink("#75609E"), Rice=Stage.Ink("#FFFDF6"), Pink=Stage.Ink("#FFB3AC"),
                Nori=Stage.Ink("#365558"),Night=Stage.Ink("#30394B"), Violet=Stage.Ink("#C6ADFD");
            internal static readonly Pen HeartEdge=new Pen(Light,.087), Outline=new Pen(Purple,.071);
            internal static readonly Geometry Heart=Shape("M0,.86 C-.31,.54 -1,.18 -1,-.36 C-1,-.98 -.28,-1.10 0,-.59 C.28,-1.10 1,-.98 1,-.36 C1,.18 .31,.54 0,.86 Z");
            internal static readonly Geometry Ball=Shape("M-.91,.23 L-.34,-.68 Q0,-1.21 .39,-.64 L.96,.28 Q1.06,.82 .58,.83 L-.57,.83 Q-1.08,.82 -.91,.23 Z");
            internal static readonly Geometry Moon=Shape("M.15,-1 A1,1 0 1,0 .95,.36 A.83,.83 0 0,1 .15,-1 Z");
            internal static readonly Geometry Book=Shape("M0,-.40 Q-.42,-.71 -.96,-.65 L-.96,.45 Q-.44,.37 0,.65 Q.44,.37 .96,.45 L.96,-.65 Q.42,-.71 0,-.4 Z");
            static Geometry Shape(string s){var g=Geometry.Parse(s);g.Freeze();return g;}
            static Wishes(){HeartEdge.Freeze();Outline.Freeze();}
            internal static void HeartAt(DrawingContext d,double x,double y,double r,double angle){
                double s=r*Math.Sin(angle),c=r*Math.Cos(angle);
                d.PushTransform(new MatrixTransform(c,s,-s,c,x,y));
                d.DrawGeometry(Peach,HeartEdge,Heart);
                d.DrawEllipse(Bloom,null,new Point(-.55,-.51),.14,.17);
                d.Pop();
            }
            internal static void Hearts(DrawingContext d,double t,bool tall){
                for(int i=0;i<5;i++){
                    double p=(t-.17*i)/1.42;
                    if(p<=0||p>1)continue;
                    double sign=i%2==0?1:-1;
                    double x=sign*((tall?112:194)+86*p+32*Math.Sin(5.4*p+i*.81));
                    double y=(tall?-800:-717)-(201+20*Math.Sin(i))*p;
                    double w=Stage.Smooth(p/.14)*Stage.Smooth((1-p)/.33);
                    d.PushOpacity(w);
                    HeartAt(d,x,y,(29+(i%3)*9)*(1-.29*p),sign*(.18+.19*Math.Cos(p*5)));
                    Stage.Star(d,x+sign*42,y+22,17*Math.Sin(Math.PI*p),Gold);
                    d.Pop();
                }
            }
            internal static void Feed(DrawingContext d,double t,bool tall){
                double p=Stage.Smooth((t-.19)/1.06);
                double x=-313*(1-p), y=-430+((tall?-750:-575)+430)*p-23*Math.Sin(p*Math.PI);
                double r=(tall?62-28*p:73-28*p)*Stage.Smooth(t/.23)*(1-Stage.Smooth((t-1.17)/.28));
                if(r>.1){
                    double sn=Math.Sin(-.42*(1-p))*r,cs=Math.Cos(-.42*(1-p))*r;
                    d.PushTransform(new MatrixTransform(cs,sn,-sn,cs,x,y));
                    d.DrawEllipse(Shadow,null,new Point(0,.83),.83,.11);
                    d.DrawGeometry(Rice,Outline,Ball);
                    d.DrawRoundedRectangle(Nori,null,new Rect(-.36,.26,.72,.56),.06,.06);
                    d.DrawRoundedRectangle(Night,null,new Rect(-.33,.47,.66,.32),.04,.04);
                    for(int i=-1;i<=1;i+=2){
                        d.DrawEllipse(Night,null,new Point(i*.32,-.09),.064,.093);
                        d.DrawEllipse(Pink,null,new Point(i*.51,.07),.095,.06);
                    }
                    d.DrawEllipse(Peach,null,new Point(0,.05),.091,.058);
                    d.Pop();
                    Stage.Star(d,x-r*.84,y-r*.74,r*.37,Gold);
                }
                if(t>1.23){
                    double a=(t-1.23)/1.37,amount=Math.Sin(Math.PI*a);
                    for(int i=0;i<8;i++){
                        int side=i%2==0?1:-1;
                        double px=side*(52+a*(126+i*21)),py=y+(i/2-1)*74*a+16*Math.Sin(a*5);
                        Stage.Star(d,px,py,(i%3==0?21:13)*amount,i%3==0?Light:Gold);
                    }
                    if(amount>.002)HeartAt(d,167+86*a,y-16-143*a,33*amount,.22);
                }
            }
            internal static void Focus(DrawingContext d,double t,bool tall,bool thinking){
                double x=tall?270:299,y=(tall?-526:-603)+5*Math.Cos(2.87*t);
                if(thinking){
                    for(int j=-1;j<=1;j++){
                        double z=.5+.5*Math.Cos(6*t-j*1.2);
                        var pos=new Point(x+j*37,y-z*20);
                        d.DrawEllipse(Purple,null,pos,11+z*4,11+z*4);
                        d.DrawEllipse(j==0?Gold:Light,null,pos,8+z*4,8+z*4);
                    }
                }else{
                    d.PushTransform(new MatrixTransform(52,0,0,52,x,y));
                    d.DrawGeometry(Light,Outline,Book);
                    d.DrawLine(Outline,new Point(0,-.40),new Point(0,.65));
                    for(int side=-1;side<=1;side+=2){
                        for(int i=0;i<3;i++){
                            double line=-.21+i*.206;
                            d.DrawLine(Outline,new Point(.19*side,line),new Point(.74*side,line-.125));
                        }
                    }
                    d.DrawRoundedRectangle(Peach,null,new Rect(.47,-.57,.15,.39),.04,.04);
                    d.Pop();
                    Stage.Star(d,x-50,y-40,17+9*Math.Sin(t*3),Gold);
                    Stage.Star(d,x+57,y+20,12+6*Math.Cos(t*3),Light);
                }
            }
        }
        void FXPaint(DrawingContext dc,double x,double floor,double full,double form){
            if(!fxOwnsPose||journey.Moving)return;
            bool tall=form>=.5;
            double unit=full*(tall?1:Stage.Ratio)/1000.0;
            dc.PushTransform(new MatrixTransform(unit,0,0,unit,x+subpixel,floor));
            switch(ReactionKind){
                case "pet":Wishes.Hearts(dc,fxTimer,tall);break;
                case "feed":Wishes.Feed(dc,fxTimer,tall);break;
                case "sleep":case "morning":NightStars(dc,tall);break;
                case "study":Wishes.Focus(dc,fxClock,tall,false);break;
                case "thinking":Wishes.Focus(dc,fxClock,tall,true);break;
            }
            dc.Pop();
        }
    }
}
