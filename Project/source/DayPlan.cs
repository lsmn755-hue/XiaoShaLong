using System;
using System.IO;
using System.Globalization;

namespace TwinDragon {
    [Flags]
    enum DayOption { On=1, Greeting=2, Apps=4, Breaks=8, Fullscreen=16, Away=32, Late=64, All=127 }
    enum DayScene { None, Code, Board, QuietIdle, Hello, Play, Yawn, Stretch, Nap, Wake }

    // This policy only sees a coarse category and the age of the last input.
    // The clock, observations and time spent in each session stay in memory.
    sealed class DayPlan {
        internal const double BreakInterval=45*60, AwayInterval=120, NapInterval=600;
        internal DayOption Flags=DayOption.All;
        internal double FocusSeconds {get;private set;}
        internal bool Conceal {get;private set;}
        internal DayScene Background {get;private set;}
        double lastSample=-1,awayFromWork;
        int normalFrames,stableFrames,playCount;
        bool working;
        ForegroundKind candidate;
        DateTime night=DateTime.MinValue;
        double nextNudge=45;
        internal bool Has(DayOption option){return (Flags&option)==option;}
        internal bool Enabled {get{return Has(DayOption.On);}}
        internal bool TrackWork {get{return Enabled&&(Has(DayOption.Apps)||Has(DayOption.Breaks));}}
        internal bool TrackIdle {get{return Enabled&&(Has(DayOption.Away)||Has(DayOption.Breaks)||Has(DayOption.Late));}}
        internal bool TrackScreen {get{return Enabled&&Has(DayOption.Fullscreen);}}
        const string Header="TwinDragon/Companion/1";
        internal void Read(string path){
            try{
                if(!File.Exists(path)||new FileInfo(path).Length>128)return;
                var a=File.ReadAllLines(path);
                int n;
                if(a.Length==2&&a[0]==Header&&Int32.TryParse(a[1],NumberStyles.None,CultureInfo.InvariantCulture,out n)
                    &&n>=0&&n<=(int)DayOption.All)Flags=(DayOption)n;
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        internal bool Write(string path){
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                if(File.Exists(path)){
                    if(new FileInfo(path).Length>128)return false;
                    using(var reader=File.OpenText(path))if(reader.ReadLine()!=Header)return false;
                }
                File.WriteAllLines(path,new[]{Header,((int)Flags).ToString(CultureInfo.InvariantCulture)});
                return true;
            }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
        }
        internal void ResetWork(){working=false;FocusSeconds=awayFromWork=0;}
        internal void ResetObservation(){
            stableFrames=normalFrames=playCount=0;candidate=ForegroundKind.Other;
            Background=DayScene.None;Conceal=false;lastSample=-1;working=false;
        }
        internal static bool IsWork(ForegroundKind k){return k==ForegroundKind.Board||k==ForegroundKind.Code;}
        internal static bool Obscures(DeskSample s){
            // A known editor in distraction-free mode is still a workspace.
            return s.Kind==ForegroundKind.Game||(s.Fullscreen&&!IsWork(s.Kind)&&s.Kind!=ForegroundKind.Self);
        }
        static DayScene AsScene(ForegroundKind kind){
            return kind==ForegroundKind.Code?DayScene.Code:kind==ForegroundKind.Board?DayScene.Board:DayScene.None;
        }

        // now is monotonic. Only time-of-night cues use the civil clock.
        // eligible controls automatic activity. interruptible also protects speech and gestures.
        internal DayScene Poll(DeskSample s,double now,DateTime local,bool eligible,bool interruptible,bool nap){
            double dt=lastSample<0?0:Math.Max(0,now-lastSample);
            lastSample=now;
            if(!Enabled){ResetObservation();ResetWork();return DayScene.None;}
            if(dt>=300){ResetWork();stableFrames=0;}
            if(TrackScreen&&Obscures(s)){Conceal=true;normalFrames=0;}
            else if(!TrackScreen||++normalFrames>=2){Conceal=false;normalFrames=2;}
            bool idleKnown=s.Idle>=0;
            bool away=Has(DayOption.Away)&&s.Idle>=AwayInterval;
            if(idleKnown&&s.Idle<AwayInterval)playCount=0;
            if(!eligible||Conceal||away){
                stableFrames=0;
                Background=eligible&&!Conceal&&away?DayScene.QuietIdle:DayScene.None;
            }else{
                ForegroundKind app=Has(DayOption.Apps)?s.Kind:ForegroundKind.Other;
                if(candidate!=app){candidate=app;stableFrames=1;}
                else if(stableFrames<4)stableFrames++;
                if(stableFrames>=(IsWork(app)?2:4))Background=AsScene(app);
            }

            bool active=eligible&&!Conceal&&idleKnown&&s.Idle<60&&IsWork(s.Kind)&&Has(DayOption.Breaks);
            if(!Has(DayOption.Breaks)||s.Idle>=300)ResetWork();
            if(active){
                if(!working&&awayFromWork+dt>=300)ResetWork();
                if(working&&dt<=4)FocusSeconds=Math.Min(BreakInterval,FocusSeconds+dt);
                awayFromWork=0;
            }else{
                awayFromWork+=dt;
                if(awayFromWork>=300)ResetWork();
            }
            working=active;

            if(Conceal)return DayScene.None;
            if(nap){
                if(interruptible&&(!Has(DayOption.Away)||(idleKnown&&s.Idle<30)))return DayScene.Wake;
                return DayScene.None;
            }
            if(!eligible||!interruptible)return DayScene.None;
            if(away){
                if(s.Idle>=NapInterval)return DayScene.Nap;
                if((playCount==0||playCount==1&&s.Idle>=360)&&s.Idle<NapInterval-10){
                    playCount=s.Idle>=360?2:1;return DayScene.Play;
                }
                return DayScene.None;
            }
            if(active&&FocusSeconds>=BreakInterval){
                ResetWork();nextNudge=now+180;
                return DayScene.Stretch;
            }
            if(Has(DayOption.Late)&&idleKnown&&s.Idle<45&&now>=nextNudge&&(local.Hour>=23||local.Hour<5)){
                var evening=local.AddHours(-5).Date;
                if(night!=evening){night=evening;return DayScene.Yawn;}
            }
            return DayScene.None;
        }
    }
}
