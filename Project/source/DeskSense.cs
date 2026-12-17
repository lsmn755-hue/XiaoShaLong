using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TwinDragon {
    enum ForegroundKind { Other, Code, Board, Self, Game }

    struct DeskSample {
        internal ForegroundKind Kind;
        internal bool Fullscreen;
        internal double Idle; // Seconds. A disabled or unavailable sensor returns -1.
    }

    // Sampled from the UI timer. No input hooks, window text, screen capture or
    // activity log. Cache only the current window's classification, not its name.
    static class DeskSense {
        [StructLayout(LayoutKind.Sequential)]
        struct LastInput {internal uint Size,Tick;}
        [StructLayout(LayoutKind.Sequential)]
        struct Pixel {internal int X,Y;}
        [StructLayout(LayoutKind.Sequential)]
        internal struct Bounds {internal int Left,Top,Right,Bottom;}
        [StructLayout(LayoutKind.Sequential)]
        struct Display {internal uint Size;internal Bounds Screen,Work;internal uint Flags;}

        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput info);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Bounds bounds);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window,ref Pixel point);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor,ref Display info);

        static IntPtr currentWindow;
        static uint currentPid;
        static ForegroundKind currentKind;
        static bool shell;

        internal static double SecondsSince(uint now,uint then){
            // Win32 millisecond counters roll over every 49.7 days. A reported
            // input timestamp slightly in the future must not cause an auto-nap.
            uint delta=unchecked(now-then);
            return delta>Int32.MaxValue?-1:delta*.001;
        }
        static double Inactive(){
            var info=new LastInput{Size=(uint)Marshal.SizeOf(typeof(LastInput))};
            return GetLastInputInfo(ref info)?SecondsSince(unchecked((uint)Environment.TickCount),info.Tick):-1;
        }
        internal static ForegroundKind Classify(string name,out bool system){
            system=false;
            if(String.IsNullOrEmpty(name))return ForegroundKind.Other;
            if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
            switch(name.ToLowerInvariant()){
                case "explorer":case "shellexperiencehost":case "startmenuexperiencehost":
                case "lockapp":case "logonui":case "searchhost":case "searchapp":
                    system=true;return ForegroundKind.Other;
                case "code":case "code - insiders":case "code-insiders":case "code - exploration":
                case "code - oss":case "code-oss":case "vscodium":case "vscodium - insiders":
                    return ForegroundKind.Code;
                case "lceda":case "lceda-pro":case "easyeda":case "easyeda-pro":
                case "jlceda":case "jlceda-pro":case "嘉立创eda":case "嘉立创eda(专业版)":
                    return ForegroundKind.Board;
                case "gta5":case "gta5_enhanced":case "gta5_legacy":
                case "hogwartslegacy":case "hogwartslegacy-win64-shipping":
                case "rdr2":case "cyberpunk2077":case "eldenring":case "witcher3":
                case "cs2":case "dota2":case "league of legends":case "valorant-win64-shipping":
                case "fortniteclient-win64-shipping":case "yuanshen":case "genshinimpact":
                case "starrail":case "zenlesszonezero":
                    return ForegroundKind.Game;
                default:return ForegroundKind.Other;
            }
        }
        static void Identify(IntPtr window,uint pid){
            if(currentWindow==window&&currentPid==pid)return;
            currentWindow=window;currentPid=pid;currentKind=ForegroundKind.Other;shell=false;
            if(pid==GetCurrentProcessId()){currentKind=ForegroundKind.Self;return;}
            if(window==GetDesktopWindow()||window==GetShellWindow()){shell=true;return;}
            try{
                using(var process=Process.GetProcessById(unchecked((int)pid))){
                    currentKind=Classify(process.ProcessName,out shell);
                }
            }catch(ArgumentException){} // The foreground process may exit during sampling.
            catch(InvalidOperationException){}
            catch(System.ComponentModel.Win32Exception){}
            catch(System.Security.SecurityException){}
            catch(NotSupportedException){}
        }
        internal static bool CoversScreen(Bounds screen,int x,int y,int width,int height){
            return width>0&&height>0&&Math.Abs((long)x-screen.Left)<=2&&Math.Abs((long)y-screen.Top)<=2
                && Math.Abs((long)x+width-screen.Right)<=2&&Math.Abs((long)y+height-screen.Bottom)<=2;
        }
        static bool Full(IntPtr window){
            if(IsZoomed(window))return false;
            var monitor=MonitorFromWindow(window,0);
            var display=new Display{Size=(uint)Marshal.SizeOf(typeof(Display))};
            if(monitor==IntPtr.Zero||!GetMonitorInfo(monitor,ref display))return false;
            // Use the client rectangle to exclude an ordinary decorated window.
            // Its origin can be negative on secondary monitors.
            Bounds b;
            var origin=new Pixel();
            return GetClientRect(window,out b)&&ClientToScreen(window,ref origin)
                && CoversScreen(display.Screen,origin.X,origin.Y,b.Right-b.Left,b.Bottom-b.Top);
        }
        internal static DeskSample Read(bool apps,bool fullscreen,bool idle){
            var sample=new DeskSample{Idle=idle?Inactive():-1};
            if(!apps&&!fullscreen){currentWindow=IntPtr.Zero;return sample;}
            var window=GetForegroundWindow();
            uint pid;
            if(window==IntPtr.Zero||!IsWindowVisible(window)||IsIconic(window)
                ||GetWindowThreadProcessId(window,out pid)==0||pid==0){
                currentWindow=IntPtr.Zero;
                return sample;
            }
            Identify(window,pid);
            if(shell)return sample;
            if(currentKind==ForegroundKind.Self||(currentKind==ForegroundKind.Game?fullscreen:apps))
                sample.Kind=currentKind;
            sample.Fullscreen=fullscreen&&currentKind!=ForegroundKind.Self&&Full(window);
            return sample;
        }
    }
}
