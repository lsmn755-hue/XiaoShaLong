"""Capture only the isolated Windows CI desktop. This script never runs on the owner's PC."""
import sys, ctypes as c, subprocess as sp, os, time, math
from pathlib import Path
from ctypes import wintypes as w
if os.environ.get('GITHUB_ACTIONS') != 'true' or os.environ.get('RUNNER_OS') != 'Windows':
    raise SystemExit('Use a fresh Windows Actions host for this recording.')
import imageio_ffmpeg
u=c.windll.user32
u.SetProcessDPIAware()
u.FindWindowW.restype=w.HWND
u.FindWindowW.argtypes=[w.LPCWSTR,w.LPCWSTR]
u.GetForegroundWindow.restype=w.HWND
u.GetWindowRect.argtypes=[w.HWND,c.POINTER(w.RECT)]
u.GetClientRect.argtypes=[w.HWND,c.POINTER(w.RECT)]
u.ClientToScreen.argtypes=[w.HWND,c.POINTER(w.POINT)]
u.GetWindowThreadProcessId.argtypes=[w.HWND,c.POINTER(w.DWORD)]
u.SetForegroundWindow.argtypes=[w.HWND]
u.IsWindowVisible.argtypes=[w.HWND]
u.WindowFromPoint.argtypes=[w.POINT]
u.WindowFromPoint.restype=w.HWND
u.GetAncestor.argtypes=[w.HWND,w.UINT]
u.GetAncestor.restype=w.HWND
u.PostMessageW.argtypes=[w.HWND,w.UINT,w.WPARAM,w.LPARAM]
sleep=time.sleep
W,H=u.GetSystemMetrics(0),u.GetSystemMetrics(1)
print("Display",W,H,"taskbar",bool(u.FindWindowW("Shell_TrayWnd",None)),flush=True)
if W<800 or H<590: raise RuntimeError("No suitable display.")
def pid(handle):
    p=w.DWORD()
    u.GetWindowThreadProcessId(handle,c.byref(p))
    return p.value
def visible(name):
    h=u.FindWindowW(None,'小傻龙 · '+name)
    return h if h and u.IsWindowVisible(h) and pid(h)==pet.pid else None
def expect(name,timeout=10):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        h=visible(name)
        if h: return h
        if pet.poll() is not None: break
        sleep(.08)
    raise RuntimeError("Missing "+name)
def rect(h):
    r=w.RECT()
    if not u.GetWindowRect(h,c.byref(r)):raise RuntimeError("Invalid window")
    return r.left,r.top,r.right,r.bottom
def move(x,y,dt=.42):
    pt=w.POINT()
    u.GetCursorPos(c.byref(pt))
    x,y=round(x),round(y)
    start=time.perf_counter()
    while True:
        a=min(1,(time.perf_counter()-start)/dt)
        f=a*a*(3-2*a)
        u.SetCursorPos(round(pt.x+(x-pt.x)*f),round(pt.y+(y-pt.y)*f))
        if a>=1:break
        sleep(.011)
    u.GetCursorPos(c.byref(pt))
    if abs(pt.x-x)>2 or abs(pt.y-y)>2:raise RuntimeError("Pointer did not move")
def click(x,y,owner,twice=False):
    move(x,y)
    sleep(.10)
    target=u.WindowFromPoint(w.POINT(round(x),round(y)))
    if u.GetAncestor(target,2)!=owner:raise RuntimeError("Unexpected window at click "+str((x,y)))
    for i in range(1+int(twice)):
        u.mouse_event(2,0,0,0,0);sleep(.06);u.mouse_event(4,0,0,0,0);sleep(.08)
def control(h,x,y):
    box=w.RECT()
    u.GetClientRect(h,c.byref(box))
    origin=w.POINT()
    u.ClientToScreen(h,c.byref(origin))
    width=832 if h==panel else 870
    s=min(box.right/width,box.bottom/536)
    return round(origin.x+box.right/2+s*(x-width/2)),round(origin.y+box.bottom/2+s*(y-268))
def button(h,x,y,delay):
    click(*control(h,x,y),h);sleep(delay)
def key(code):
    if u.GetForegroundWindow()!=actor: u.SetForegroundWindow(actor);sleep(.15)
    if u.GetForegroundWindow()!=actor:raise RuntimeError("Pet must be in foreground")
    u.keybd_event(code,0,0,0);sleep(.055);u.keybd_event(code,0,2,0)
def head(big):
    x,y,r,b=rect(actor)
    return (x+r)//2,round(b-10-(b-y-68)*(.835 if big else .572))
def frame(t):
    print("Capture",round(time.monotonic()-t0,2),t,flush=True)
def drag(x,y,x1,y1,win,duration):
    move(x,y,.42)
    if u.GetAncestor(u.WindowFromPoint(w.POINT(x,y)),2)!=win: raise RuntimeError("Drag outside pet")
    u.mouse_event(2,0,0,0,0)
    try:
        sleep(.09);move(x1,y1,duration);sleep(.17)
    finally:u.mouse_event(4,0,0,0,0)
# Only work in the isolated test VM. Minimize console windows before recording.
u.ShowWindowAsync.argtypes=[w.HWND,c.c_int]
EnumProc=c.WINFUNCTYPE(w.BOOL,w.HWND,w.LPARAM)
@EnumProc
def minimize_console(h,unused):
    cls=c.create_unicode_buffer(140)
    u.GetClassNameW(w.HWND(h),cls,140)
    title=c.create_unicode_buffer(140)
    u.GetWindowTextW(w.HWND(h),title,140)
    # A fresh VM sometimes shows a paging-file notice. Hide it without changing any settings.
    if u.IsWindowVisible(h) and cls.value=='#32770' and title.value=='System Properties':
        u.ShowWindowAsync(h,0)
    if u.IsWindowVisible(h) and cls.value in ('ConsoleWindowClass','CASCADIA_HOSTING_WINDOW_CLASS'):
        u.ShowWindowAsync(h,6)
    return 1
u.EnumWindows(minimize_console,0)
sleep(.8)
app=next(Path('Project/out').glob('*.exe'))
pet=sp.Popen([str(app.resolve()),'--settings'])
rec=None
try:
    panel=expect("控制中心",22)
    actor=expect("桌面伙伴")
    sleep(.4)
    # Move the options window to the left so the transparent pet remains visible.
    x,y,r,b=rect(panel)
    u.SetWindowPos(w.HWND(panel),0,12,max(5,y),0,0,0x1|0x4)
    u.SetForegroundWindow(panel)
    sleep(.35)
    u.EnumWindows(minimize_console,0)
    sleep(.35)
    print("Panel",rect(panel),"pet",rect(actor),flush=True)
    button(panel,471,381,.35)
    # The always-on-top pet can cover the wardrobe on a 1024px display.
    button(panel,762,258,.32)
    ff=imageio_ffmpeg.get_ffmpeg_exe()
    cap=[ff,'-y','-hide_banner','-loglevel','error','-f','gdigrab','-framerate','30','-draw_mouse','1','-video_size',f'{W//2*2}x{H//2*2}','-i','desktop','-c:v','libx264','-crf','17','-pix_fmt','yuv420p','-preset','veryfast','-threads','3','-t','42','Desktop.mp4']
    u.EnumWindows(minimize_console,0)
    sleep(.3)
    rec=sp.Popen(cap,stdin=sp.PIPE)
    t0=time.monotonic()
    sleep(1.2)
    if rec.poll() is not None:raise RuntimeError('gdigrab could not start')
    frame('Switch to full size')
    button(panel,201,487,1.24)
    frame('Open the wardrobe')
    button(panel,149,426,.2)
    closet=expect("换装",5)
    sleep(.65)
    frame('White coat')
    button(closet,604,350,.88)
    frame('Hoodie')
    button(closet,766,164,.94)
    tx,ty=control(closet,775,497)
    if u.GetAncestor(u.WindowFromPoint(w.POINT(tx,ty)),2)==closet:
        button(closet,775,497,.88)
    elif u.GetForegroundWindow()==closet:
        u.keybd_event(13,0,0,0);sleep(.09);u.keybd_event(13,0,2,0);sleep(.8)
    else:raise RuntimeError("The wardrobe is not active")
    if visible('换装'):raise RuntimeError('Outfit not applied')
    u.EnumWindows(minimize_console,0)
    frame('Close the panel')
    a,b=control(panel,815,0)
    click(a,b-14,panel)
    sleep(.55)
    if visible('控制中心'):raise RuntimeError('Control center did not close')
    print("Pet bounds before interaction",rect(actor),flush=True)
    frame('Pet head click')
    click(*head(True),actor)
    sleep(1.6)
    frame("Drag across the desktop")
    old=rect(actor)
    drag(*head(True),int(.48*W),int(.39*H),actor,1.35)
    sleep(.55)
    if abs(rect(actor)[0]-old[0])<60:raise RuntimeError("The pet did not move")
    frame("Double click")
    click(*head(True),actor,twice=True);sleep(1.25)
    frame('Type')
    key(0x54)
    move(int(.29*W),int(.67*H))
    sleep(1.9)
    frame('Walk')
    key(0x27)
    sleep(2.3)
    frame("Stop")
    key(0x28);sleep(1.05)
    if rec.poll() is not None:raise RuntimeError("Capture stopped unexpectedly")
finally:
    if rec and rec.poll() is None:
        rec.stdin.write(b'q\n');rec.stdin.flush();rec.wait(timeout=16)
    if pet.poll() is None:
        h=visible('桌面伙伴')
        if h:u.PostMessageW(h,0x10,0,0)
if rec.returncode:raise RuntimeError('Video encoder failed')
