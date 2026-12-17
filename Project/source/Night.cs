using System;
using System.Windows;
using System.Windows.Media;
namespace TwinDragon {
    sealed partial class Companion {
        // This clock advances only when the sleep performance owns the stage.
        // Pausing, picking her up and changing form don't restart the dream.
        double nightTime, morningTime, nightRub=10;
        bool nightFood;
        int morningFrom;
        double dreamAt;
        int dreamNumber;
        static readonly string[] dreams={
            "嗯…这朵云好软…","尾巴…借你盖一半…","再睡五分钟嘛…","小声点…星星睡着啦…"
        };
        bool NightActive {get{return IsSleeping||fxSession=="morning";}}
        bool NightQuick {get{return NightActive&&(!IsSleeping||nightTime<3.5||nightRub<2||Math.Abs(TurnDistance())<.6);}}
        void StartNight(){
            nightTime=0;morningTime=0;nightRub=10;nightFood=false;
            dreamNumber=(int)(DateTime.Now.TimeOfDay.TotalMinutes%4);
            dreamAt=24+2*4* (dreamNumber%2);
            Drowsy.Warm(journey.Large);
        }
        void StartMorning(){
            morningFrom=NightIndex();
            fxSession="morning";fxMoment="";nightRub=10;morningTime=0;
            // If interrupted before sitting, straighten up from the same bend.
            if(morningFrom<0)morningTime=3.34-.87*nightTime/.88;
            else if(morningFrom==0)morningTime=.56;
            else if(morningFrom==1)morningTime=.28;
        }
        void NightTick(double dt){
            nightRub+=dt;
            restTime+=dt*.54;
            if(IsSleeping){
                nightTime+=dt;
                if(nightTime>=dreamAt){
                    if(murmur&&!fxWaiting&&nightRub>3&&Now>=hintEnd&&!clickDelay.IsEnabled
                      && (desk==null||!desk.IsVisible) && Math.Abs(TurnDistance())>2){
                        Tip(dreams[dreamNumber%4],3.1);
                    }
                    dreamNumber++;
                    dreamAt+=74+(dreamNumber*13)%41;
                }
            }else{
                morningTime+=dt;
                if(morningTime>=3.34){
                    fxSession="";
                    Player.GazeX=Player.GazeY=0;
                    ApplyReaction();
                    if(desk!=null)desk.RefreshStudy();
                }
            }
        }
        // A first turn soon after settling, then longer, unequal stretches of quiet.
        double TurnDistance(){
            if(nightTime<27)return nightTime-11.17;
            double c=(nightTime-27)%84;
            return c<43?c-20:c-66;
        }
        bool OnSide(){
            if(nightTime<27)return nightTime>=11.17;
            double c=(nightTime-27)%84;
            return c<20 || c>=66;
        }
        int NightIndex(){
            if(IsSleeping){
                if(nightTime<.88)return -1;
                if(nightTime<1.95)return 0;
                if(nightTime<2.72)return 1;
                return OnSide()?3:2;
            }
            if(morningTime<.28)return morningFrom;
            if(morningTime<.48)return 1;
            if(morningTime<1.38)return 4;
            if(morningTime<2.46)return 5;
            return -1;
        }
        double NightHeight(bool big){
            int k=NightIndex();
            double y=k<0?1:Drowsy.Get(big,k).Height;
            if(IsSleeping && k>=2)y+=big?.17:.14;
            return Math.Min(1,y);
        }
        bool HitNight(bool big,Point local){
            int key=NightIndex();
            return key<0?Player.Rig(big).OnHead(local):Drowsy.Get(big,key).Contains(local);
        }
        // The feet remain planted during the knee bend, even on the desk edge.
        void NightStand(DrawingContext d,bool big){
            double t=IsSleeping?nightTime:(3.34-morningTime);
            double tired=Stage.Smooth(t/.6),fold=Stage.Smooth((t-.42)/.48);
            var p=new CarryPose{Posed=true,Still=tired,Tuck=.87*tired,
                Sit=fold,Bow=.78*fold+.18*tired,Head=-6*tired,Lean=-7*tired,
                Hair=-1.8*tired,Tail=-13*tired,Wing=12*tired,Blink=Stage.Smooth((t-.24)/.34),
                LeftArm=20*tired,RightArm=18*tired,LeftElbow=91*tired,RightElbow=40*tired};
            if(IsSleeping){
                p.Surprise=Stage.Smooth((t-.46)/.39);
            }else if(morningFrom>=0){
                p.Smile=.8*tired;
                p.Tuck=.44*fold;
                p.Wing=-14*Beat(t,.04,.42,.83);
                p.Arm=42*Beat(t,.03,.47,1.02);
                p.LeftElbow=p.RightElbow=8*tired;
                p.LeftArm=p.RightArm=0;
                p.Blink=Stage.Smooth((t-.56)/.32);
            }
            Player.Rig(big).Draw(d,restTime,0,.5*tired,p);
        }
        double NightCut(){
            if(IsSleeping){
                return Math.Max(Math.Max(Beat(nightTime,.70,.88,1.10),.35*Beat(nightTime,1.79,1.95,2.11)),
                        Math.Max(.60*Beat(nightTime,2.54,2.72,2.91),.24*Beat(TurnDistance(),-.27,0,.30)));
            }
            if(morningFrom<0)return 0;
            return Math.Max(Math.Max(.55*Beat(morningTime,.14,.30,.57),.44*Beat(morningTime,1.19,1.38,1.60)),
                       Beat(morningTime,2.26,2.46,2.68));
        }
        bool PaintNight(DrawingContext d,double x,double bottom,double full,double form){
            if(!NightActive)return false;
            bool big=form>=.5;
            int k=NightIndex();
            double h=full*(big?1:Stage.Ratio),q=h/1000.0;
            double phase=(IsSleeping?nightTime:morningTime)+(LiftActive?.32*liftAge:0);
            double rub=Beat(nightRub,0,.33,1.84);
            double pulse=4*form*(1-form);
            double roll=IsSleeping?Beat(TurnDistance(),-.42,0,.44):0;
            double veil=pref.Effects?NightCut():0;
            d.PushTransform(new MatrixTransform(q,0,0,q,x+subpixel,bottom));
            double width=k<0?220:Math.Min(496,Drowsy.Get(big,k).Width*.50);
            if(!LiftActive)Stage.Glow(d,new Point(0,-4),width,19,Color.FromArgb(88,59,31,97));
            d.PushOpacity((1-.27*veil)*(1-.72*Math.Pow(pulse,7)));
            if(k<0)NightStand(d,big);
            else{
                var bed=Drowsy.Get(big,k);
                double twitch=0;
                if(k==2||k==3){
                    double a=(nightTime+7.36)%13.66;
                    twitch=Beat(a,0,.088,.33)+.59*Beat(a,.37,.45,.72);
                }
                double sway=(IsSleeping?1:-1)*Math.Sign(TurnDistance())*roll;
                bed.Draw(d,phase,nightRub,rub,sway,twitch,IsSleeping);
            }
            d.Pop();
            if(veil>0||pulse>0){
                double a=Math.Max(veil,pulse*pulse);
                double cy=k<0?-480:-Math.Min(470,Math.Max(260,NightHeight(big)*523));
                Stage.Glow(d,new Point(0,cy),460,Math.Min(460,-cy),Color.FromArgb((byte)(a*(pulse>0?233:124)),244,226,255));
                for(int n=0;n<12;n++){
                    double u=n*2.399+phase*.98+form*2.6;
                    double xx=Math.Cos(u)*(220+158*a);
                    double yy=cy+Math.Sin(u)*(98+82*a);
                    Stage.Star(d,xx,yy,(n%3==0?34:16)*a,n%2==0?Wishes.Light:Wishes.Gold);
                }
            }
            d.Pop();return true;
        }
        static readonly FormattedText[] zs={
            Stage.Label("z",36,Wishes.Purple,true),Stage.Label("z",36,Wishes.Light,true),
            Stage.Label("z",47,Wishes.Purple,true),Stage.Label("z",47,Wishes.Light,true)
        };
        // Render close to the pillow instead of leaving a moon at standing height.
        void NightStars(DrawingContext d,bool big){
            int k=NightIndex();if(k<0)return;
            var s=Drowsy.Get(big,k);
            double t=nightTime;
            double hush=Stage.Smooth((t-2.74)/.62)*(IsSleeping?1:Stage.Smooth((.25-morningTime)/.25));
            if(hush>.001){
                double px=big?-42:297,py=(big?-411:-549)+10*Math.Sin(t*1.22);
                d.PushOpacity(hush);
                Stage.Glow(d,new Point(px,py),86,86,Color.FromArgb(76,255,206,110));
                d.PushTransform(new MatrixTransform(39,0,0,39,px,py));
                d.DrawGeometry(Wishes.Gold,Wishes.HeartEdge,Wishes.Moon);d.Pop();
                Stage.Star(d,px+21,py-21,16,Wishes.Light);
                Stage.Star(d,px+54,py+13,10+4*Math.Sin(2.5*t),Wishes.Gold);
                for(int i=0;i<3;i++){
                    double p=(t*.306+i/3.0)%1;
                    double xx=px+36+93*p+9*Math.Sin(t*1.8+p*5),yy=py-14-127*p;
                    int f=p<.46?0:2;
                    d.PushOpacity(Math.Sin(Math.PI*p));
                    Stage.Center(d,zs[f],xx+2,yy+3);Stage.Center(d,zs[f+1],xx,yy);
                    d.Pop();
                }
                d.Pop();
            }
            if(nightRub<2){
                for(int j=0;j<3;j++){
                    double p=(nightRub-.21*j)/1.46;if(p<=0||p>=1)continue;
                    double xx=s.Face.X+(j%2==0?-1:1)*(big?102:157)+20*Math.Sin(5*p+j);
                    double yy=s.Face.Y-68-p*113;
                    double a=Math.Sin(p*Math.PI);
                    d.PushOpacity(a);Wishes.HeartAt(d,xx,yy,(nightFood?23:31)*Math.Sqrt(a),.22*Math.Sin(j+p*3));d.Pop();
                }
            }
            if(!IsSleeping&&k==5){
                double v=Beat(morningTime,1.38,1.82,2.41);
                for(int i=0;i<6;i++){
                    int dir=i%2==0?1:-1;
                    Stage.Star(d,dir*(223+54*(i/2)+44*v),-533-(i/2)*68-37*v,(i<2?38:21)*v,i%3==0?Wishes.Gold:Wishes.Light);
                }
            }
        }
    }
}
