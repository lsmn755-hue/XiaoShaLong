using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace TwinDragon {
    sealed partial class Companion {
        internal static readonly string[] Ways={"think","comfort","shy","tease","jealous","firm","sorry","happy","curious"};
        internal static readonly string[] Names={"托腮思考","张手安慰","害羞傲娇","俏皮吐槽","偷偷吃醋","坚持判断","低头认错","开心庆祝","歪头好奇"};
        static readonly double[] lengths={3.42,3.48,3.30,2.88,3.45,2.98,3.78,2.92,3.07};
        static readonly string[] lines={
            "唔，先把条件理一理。","累了就靠一会儿吧。","哼，尾巴是自己摇的。","这下连我的龙角都打结了。","就一点点，尾巴尖那么多。","我有个不同的看法。","这次是我弄错了，我来改。","做到了！击个掌！","咦？后来呢？"
        };
        int acting=-1;
        double actAge,actJump;
        bool autoAct=true;
        internal bool AutoAct {
            get{return autoAct;}
            set{autoAct=value;if(!value)StopAct();KeepOptions();}
        }
        internal string ActingKey {get{return acting<0?"":Ways[acting];}}
        void StopAct(){
            if(acting<0)return;
            acting=-1;actAge=0;figure.InvalidateVisual();
        }
        internal void Perform(string key){
            if(closed)return;
            int k=Array.IndexOf(Ways,key);
            if(k<0){if(key=="calm")StopAct();return;}
            if(changing)Commit();
            transition=0;
            acting=k;actAge=actJump=0;
            // The underlying walk, focus timer and sleep state are not changed.
            // A response arriving mid-drag waits until the feet have landed.
            if(!LiftActive && FXFlying)EndFling();
            Frames();figure.InvalidateVisual();
        }
        internal string ShowAct(string key){
            int k=Array.IndexOf(Ways,key);
            if(k<0){StopAct();hintEnd=0;return "好，我安静待一会儿。";}
            Perform(key);
            Tip(lines[k],lengths[k]);
            return lines[k];
        }
        internal void Respond(string key){
            if(autoAct&&!paused&&!NightActive&&Array.IndexOf(Ways,key)>=0)Perform(key);
        }
        internal void Choices(ItemsControl list){
            for(int n=0;n<Ways.Length;n++){
                string key=Ways[n];
                list.Items.Add(Entry(Names[n],delegate{ShowAct(key);}));
            }
            list.Items.Add(new Separator());
            list.Items.Add(Entry("随对话做动作",delegate{AutoAct=!AutoAct;},AutoAct));
        }
        void ActorMenu(ContextMenu menuBox){
            var m=new MenuItem{Header="性格动作",Padding=new Thickness(6,5,13,5)};
            Choices(m);
            menuBox.Items.Add(m);
        }
        bool TickAct(double dt){
            if(acting<0)return false;
            actAge+=dt;
            if(!paused)restTime+=dt;
            if(actAge>=lengths[acting])StopAct();
            return true;
        }
        static double Beat(double t,double start,double peak,double end){
            return Stage.Smooth((t-start)/(peak-start))*Stage.Smooth((end-t)/(end-peak));
        }
        void PaintAct(DrawingContext dc,double x,double floor){
            bool big=journey.Large;
            double t=actAge,len=lengths[acting],h=StepHeight;
            double inPose=Stage.Smooth(t/.49),fade=Stage.Smooth((len-t)/.58);
            double w=inPose*fade,sway=Math.Sin(t*3.75),look=0,up=0,hop=0;
            double phase=Stage.Smooth((t-.15)/.45)*Stage.Smooth((len-t)/.70);
            var p=new CarryPose{Posed=true};
            switch(ActingKey){
                case "think":{
                    // Fingers come up under the jaw, then the eyes glance up and back.
                    double resolve=Stage.Smooth((t-1.95)/.55);
                    p.Head=9*w-5*w*resolve;p.Lean=10*w;
                    p.Chin=true;p.RightArm=(big?33:38)*w;p.RightElbow=(big?151:153)*phase;
                    p.Bow=.16*w;
                    p.LeftArm=14*w;p.LeftElbow=75*phase;
                    p.Wing=9*w;p.Tuck=.42*w;p.Tail=(-17+4*sway)*w;
                    look=-.98+1.49*resolve;up=-.84+.98*resolve;
                    p.Blink=Beat(t,1.87,1.97,2.13);
                    break;
                }
                case "comfort":{
                    double open=Stage.Smooth((t-.14)/.59)*Stage.Smooth((len-t)/.76);
                    double nod=Beat(t,.53,1.13,1.68)+.5*Beat(t,1.85,2.23,2.65);
                    p.Head=-6*w;p.Lean=-10*w;p.Bow=.46*nod;
                    p.Arm=29*open;p.LeftElbow=-6*w;p.RightElbow=-6*w;
                    p.Wing=(-24+3*sway)*open;p.Hair=-1.8*w;
                    p.Blush=.65*w;p.Blink=Beat(t,.6,.93,1.46);p.Tail=-9*w;
                    up=.2+.4*nod;
                    break;
                }
                case "shy":{
                    double peek=Stage.Smooth((t-1.43)/.55);
                    p.Bow=(.65-.52*peek)*w;p.Head=(8+2*sway)*w;p.Lean=9*w;
                    p.LeftArm=27*w;p.LeftElbow=142*phase;
                    p.RightArm=26*w;p.RightElbow=141*phase;
                    p.Wing=19*w;p.Tuck=.78*w;p.Tail=(-10+11*Math.Sin(10.8*t))*w;
                    p.Blush=w;p.Pout=w*(1-peek);p.Blink=Stage.Smooth((t-.2)/.14)*Stage.Smooth((1.57-t)/.18);
                    look=-.95+1.73*peek;up=.86-.90*peek;
                    break;
                }
                case "tease":{
                    double wink=Stage.Smooth((t-.44)/.17)*Stage.Smooth((1.57-t)/.2);
                    p.Wink=wink;p.Head=-10*w+Beat(t,1.46,1.71,2.2)*5;
                    p.LeftArm=-30*w;p.LeftElbow=-28*phase;p.RightArm=12*w;p.RightElbow=74*phase;
                    p.Lean=-15*w;p.Blush=.55*w;p.Smile=w;
                    p.Wing=-10*w;p.Tail=(-14+8*Math.Sin(6.7*t))*w;
                    look=.85;up=-.52;
                    break;
                }
                case "jealous":{
                    double peek=Stage.Smooth((t-1.54)/.47);
                    p.Head=(-9+13*peek)*w;p.Lean=(-18+12*peek)*w;
                    p.LeftArm=34*w;p.RightArm=32*w;p.LeftElbow=84*phase;p.RightElbow=61*phase;
                    p.Pout=w;p.Tuck=.52*w;p.Wing=13*w;p.Blush=.6*w;
                    p.Tail=(-13-17*Beat(t,.4,.65,.89)-15*Beat(t,.92,1.16,1.45)+5*sway)*w;
                    p.Blink=Stage.Smooth((t-.48)/.09)*Stage.Smooth((1.21-t)/.13);
                    look=-1+2*peek;up=-.5+.66*peek;
                    break;
                }
                case "firm":{
                    // Small head shake, one measured gesture, then a steady gaze.
                    double point=Beat(t,.28,1.20,2.5);
                    p.Head=5.1*Math.Sin(7.3*t)*w*Stage.Smooth((1.78-t)/.53);
                    p.Lean=-11.5*Math.Sin(7.3*t)*w*Stage.Smooth((1.78-t)/.53);
                    p.LeftArm=8*w;p.LeftElbow=70*phase;p.RightArm=-15*w;
                    p.RightElbow=-(12*w+50*point);p.Wing=-14*w;p.Still=w;p.Tail=-5*w;
                    p.Pout=.74*w;up=-.17;p.Blink=Beat(t,1.62,1.74,1.87);
                    break;
                }
                case "sorry":{
                    double bow=Stage.Smooth((t-.18)/.67)*Stage.Smooth((len-t-.22)/.79);
                    p.Bow=bow;p.Head=3*bow;p.LeftArm=15*w;p.RightArm=15*w;
                    p.LeftElbow=34*phase;p.RightElbow=33*phase;
                    p.Tuck=.98*w;p.Still=w;p.Wing=22*w;p.Tail=6*w;
                    p.Blink=Stage.Smooth((t-.33)/.20)*Stage.Smooth((2.54-t)/.28);
                    up=.95*bow;p.Pout=.98*w;
                    break;
                }
                case "happy":{
                    double a=Math.Max(0,Math.Min(1,(t-.23)/.58));
                    double b=Math.Max(0,Math.Min(1,(t-1.04)/.49));
                    hop=(4*a*(1-a)+.61*4*b*(1-b));
                    p.Bow=.33*Beat(t,0,.14,.29)+.37*Beat(t,.74,.90,1.05)+.22*Beat(t,1.49,1.62,1.78);
                    p.Arm=30*w+7*hop;p.LeftElbow=-27*w-hop*17;p.RightElbow=-27*w-hop*17;
                    p.Head=w*6.3*Math.Sin(5*t);p.Hair=2.3*Math.Sin(t*6)*w;
                    p.Wing=(-21-9*Math.Sin(12*t))*w;p.Tail=(-14+11*Math.Sin(9*t))*w;
                    p.Blush=w;p.Smile=w;up=-.5;
                    p.Blink=Beat(t,.37,.55,.85)+Beat(t,1.16,1.30,1.58);
                    break;
                }
                case "curious":{
                    double change=Stage.Smooth((t-1.09)/.47);
                    p.Head=(12-21*change)*w;p.Lean=(21-38*change)*w;
                    p.Hair=w*(5-9*Stage.Smooth((t-1.21)/.54));
                    p.RightArm=-14*w;p.LeftArm=6*w;p.LeftElbow=38*phase;
                    p.Surprise=.88*w;p.Tail=(-18+6*sway)*w;
                    p.Wing=(-8-6*sway)*w;p.Blink=Beat(t,1.12,1.24,1.37);
                    look=.93-1.82*change;up=-.36;
                    break;
                }
            }
            double amp=big?1:1.07;
            p.Head*=amp;p.Tail*=amp;
            p.Blink=Math.Max(p.Blink,IdleRig.Sleeping?1-w:0);
            double height=hop*Math.Min(16,.063*h);
            actJump=height;
            double root=x+subpixel;
            Stage.Glow(dc,new Point(root,floor-.006*h),h*(.247-.055*hop),h*.022,Color.FromArgb((byte)(94-55*hop),52,32,90));
            dc.PushTransform(new MatrixTransform(h*.001,0,0,h*.001,root,floor-height));
            Player.Rig(big).Draw(dc,restTime,Player.GazeX*(1-w)+look*w,Player.GazeY*(1-w)+up*w,p);
            if(pref.Effects)Emblems(dc,big,t,phase);
            dc.Pop();
        }
        static readonly Brush plum=Stage.Ink("#665292");
        void Emblems(DrawingContext d,bool big,double t,double w){
            if(w<.005)return;
            d.PushOpacity(w);
            double x=big?194:296,y=(big?-873:-755)+12*Math.Sin(t*4.4);
            switch(ActingKey){
                case "think":
                    if(t<2.12){
                        for(int j=0;j<3;j++){
                            double r=11+4*Math.Sin(t*7-1.2*j);
                            d.DrawEllipse(Wishes.Light,new Pen(plum,4),new Point(x+34*j,y-13*j),r,r);
                        }
                    }else{
                        double r=Stage.Smooth((t-2.12)/.25);
                        Stage.Glow(d,new Point(x+35,y-17),112,112,Color.FromArgb(86,255,211,82));
                        Stage.Star(d,x+35,y-18,57*r,Wishes.Gold);Stage.Star(d,x+86,y+12,23*r,Wishes.Light);
                    }
                    break;
                case "comfort":
                    Wishes.HeartAt(d,-x-28,y-16*t,30+9*Math.Sin(5.6*t),-.20);
                    Wishes.HeartAt(d,-x+13,y-37-20*t,16,.31);
                    break;
                case "happy":
                    for(int j=0;j<8;j++){
                        double u=(t*.88+j*.27)%1;
                        Stage.Star(d,(j%2==0?1:-1)*(x+62+52*u+29*Math.Cos(2*t+j)),y+262-(353+59*Math.Cos(j))*u,
                            (j%3==0?35:21)*Math.Sin(u*Math.PI),j%2==0?Wishes.Gold:Wishes.Light);
                    }
                    break;
                case "tease":
                    Stage.Star(d,x-25,y,46,Wishes.Gold);Stage.Star(d,x+23,y-44,21,Wishes.Light);
                    break;
                case "shy":
                    Wishes.HeartAt(d,x+4,y+12,27+6*Math.Sin(t*7),.20);
                    break;
                case "jealous":
                    for(int i=0;i<3;i++){
                        var a=new Point(-x-64+i*41,y-47);
                        d.DrawLine(new Pen(plum,14),a,new Point(a.X-11,a.Y+56-i*11));
                        d.DrawLine(new Pen(Wishes.Light,6),a,new Point(a.X-11,a.Y+56-i*11));
                    }
                    break;
                case "curious":
                    Stage.Center(d,Stage.Label("？",113,plum,true),x+19,y+5);
                    Stage.Center(d,Stage.Label("？",105,Wishes.Light,true),x+19,y);break;
            }
            d.Pop();
        }
    }
}
