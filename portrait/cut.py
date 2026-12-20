"""Vertical edit. All displayed windows, chat text, and pets come from real screen captures."""
from pathlib import Path
import subprocess as sp
import imageio_ffmpeg,base64,sys,re
ff=imageio_ffmpeg.get_ffmpeg_exe()
def run(*args):
    sp.run([ff,'-nostdin','-hide_banner','-loglevel','error','-y',*args],check=True)
def ass_time(x):
    i=round(x*100)
    return f'0:{i//6000:02d}:{i//100%60:02d}.{i%100:02d}'
# duration, source, in, out, viewport, title, action caption, channel
shots=[
 (1.7,0,1.04,2.74,'full','桌面上这条龙，会接话吗？','中键点她，打开聊天窗','Qwen2.5 本地模型'),
 (2.9,0,2.74,5.94,'chat','给小猫起个名字','“给一只爱睡觉的小猫取个名字。”','Qwen2.5 本地模型'),
 (1.8,0,5.94,12.78,'pet','等她想一想','等待回复片段已加速','Qwen2.5 本地模型'),
 (2.3,0,12.78,15.08,'bubble','她取名叫“喵星小王子”','这名字，她还记得吗？','Qwen2.5 本地模型'),
 (3.1,0,16.45,19.66,'chat','再问一句，不提名字','“用它的名字，跟它说一句晚安。”','Qwen2.5 本地模型'),
 (1.0,0,19.66,22.04,'bubble','看她怎么接','等待回复片段已加速','Qwen2.5 本地模型'),
 (3.6,0,22.04,25.64,'bubble','她接上了！','“晚安，喵星小王子！”','Qwen2.5 本地模型'),
 (2.5,1,12.2,14.8,'chat','换个话题，试试记名字','告诉她，以后叫我大力','本机互动  /  长期记忆'),
 (1.8,1,16.1,18.35,'chat','我叫什么？','刚才的称呼存下了吗？','本机互动  /  长期记忆'),
 (2.4,1,18.51,20.48,'memory','她还记得“大力”','“我记得你说过‘以后叫我大力’。”','本机互动  /  长期记忆'),
 (2.7,1,24.44,29.98,'wardrobe','顺手换件衣服','六套衣服里，今天穿连帽衫','桌宠换装'),
 (2.8,1,31.8,35.92,'move','摸摸头，再挪个位置','拖到哪儿，就陪你到哪儿','桌面互动'),
 (2.0,0,25.72,27.70,'chat','最后，说一句晚安','发送“晚安”，她就准备睡了','本机互动  /  晚安'),
 (3.4,0,28.75,32.10,'pet','好啦，她也睡了','晚安，明天见。','本机互动  /  晚安'),
]
styles=r"""[Script Info]
ScriptType: v4.00+
PlayResX: 1080
PlayResY: 1920
WrapStyle: 2
ScaledBorderAndShadow: yes
[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Ink,Microsoft YaHei,72,&H00FFFCFC,&H00FFFFFF,&H00000000,&H00000000,-1,0,0,0,100,100,0,0,1,0,0,5,0,0,0,1
Style: Note,Microsoft YaHei,44,&H00F3DAD1,&H00FFFFFF,&H00000000,&H00000000,0,0,0,0,100,100,1,0,1,0,0,5,0,0,0,1
Style: Accent,Microsoft YaHei,46,&H00A8DDFF,&H00FFFFFF,&H00000000,&H00000000,-1,0,0,0,100,100,2,0,1,0,0,5,0,0,0,1
[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""
def event(a,b,style,x,y,t):
    return f'Dialogue: 0,{ass_time(a)},{ass_time(b)},{style},,0,0,0,,'+r'{\pos('+str(x)+','+str(y)+')}' +t+'\n'
t=0
commands=[]
for i,(dur,source,start,end,kind,title,caption,channel) in enumerate(shots):
    styles+=event(t,t+dur,'Ink',512,254,title)
    styles+=event(t,t+dur,'Note',510,1529,caption)
    styles+=event(t,t+dur,'Accent',512,1617,channel)
    t=round(t+dur,3)
    # Keep all message pixels untouched. Only pan/crop/scale the source frame.
    region={
        'full':(1024,768,0,0,1080),
        'chat':(456,636,186,76,846),
        'bubble':(456,456,186,78,932),
        'memory':(456,442,186,152,932),
        'pet':(374,382,650,346,918),
        'wardrobe':(944,640,0,46,1080),
        'move':(750,516,274,208,1080),
    }[kind]
    w,h,x,y,tw=region
    cmds=f'trim=start={start}:end={end},setpts=(PTS-STARTPTS)*{dur/(end-start):.7f},fps=30,tpad=stop_mode=clone:stop_duration=0.25,trim=end_frame={round(dur*30)},setpts=N/(30*TB),crop={w}:{h}:{x}:{y},scale={tw}:-2:flags=lanczos,setsar=1,pad=1080:1920:(ow-iw)/2:(oh-ih)/2-32:color=0x191630,format=yuv420p'
    commands.append(f'[{source}:v]'+cmds+f'[s{i}]')
styles+=event(0,t,'Note',510,152,'小傻龙 4.0     /     Windows 实录')
Path('title.ass').write_text(styles,encoding='utf-8-sig')
commands.append(''.join('[s%d]'%i for i in range(len(shots)))+f'concat=n={len(shots)}:v=1:a=0,ass=title.ass[film]')
commands.append('[2:a]atrim=duration='+str(t)+',afade=t=out:st='+str(t-1.5)+':d=1.5,volume=0.8[sound]')
movie='XiaoShaLong-Chat.mp4'
run('-filter_complex_threads','3','-i','Chat.mp4','-i','LocalMemory.mp4','-stream_loop','1','-i','bg.wav','-filter_complex',';'.join(commands),'-map','[film]','-map','[sound]','-c:v','libx264','-threads','3','-crf','16','-preset','veryfast','-pix_fmt','yuv420p','-c:a','aac','-b:a','160k','-movflags','+faststart',movie)
run('-xerror','-i',movie,'-f','null','-')
print("Video:",t,Path(movie).stat().st_size,flush=True)
run('-i',movie,'-vf','fps=1/2,scale=242:430:flags=lanczos,tile=4x4','-frames:v','1','-q:v','2','check.jpg')
encoded=base64.b64encode(Path('check.jpg').read_bytes()).decode()
for offset in range(0,len(encoded),1200):
    print('PROOF:'+encoded[offset:offset+1200])
# A small, self-contained preview for the private viewer. The download stays full quality.
for quality in (28,31,35,39):
    run('-i',movie,'-vf','fps=8,scale=234:416:flags=lanczos','-an','-preset','medium','-crf',str(quality),'-pix_fmt','yuv420p','-movflags','+faststart','phone.mp4')
    if Path('phone.mp4').stat().st_size<187000:break
run('-xerror','-i','phone.mp4','-f','null','-')
data=base64.b64encode(Path('phone.mp4').read_bytes()).decode()
print('PREVIEW_BYTES',len(Path('phone.mp4').read_bytes()))
for n in range(0,len(data),1100):print('PHONE:'+data[n:n+1100])
