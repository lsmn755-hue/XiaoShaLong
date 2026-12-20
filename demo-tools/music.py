import wave, array, random
from math import sin, exp, tau
from functools import lru_cache
R = 44100
N = 18 * R
mix = [0.0] * N
@lru_cache(None)
def tone(note, bell):
    w = tau * 440 * 2 ** ((note - 69) / 12) / R
    n = int(R * (1.5 if bell else 0.8))
    k = (4.4 if bell else 6.0) / R
    return [min(1,i/180,(n-i)/1100)*exp(-k*i)*(sin(w*i)+0.22*sin(2.003*w*i)+bell*0.11*exp(-12*i/R)*sin(3.97*w*i)) for i in range(n)]
def play(s, buf, gain):
    j = round(s*R)
    for i in range(min(len(buf),N-j)):
        mix[j+i] += gain*buf[i]
rng = random.Random(40)
hat = [(rng.random()-0.5)*exp(-90*i/R)*min(1,i/35) for i in range(3000)]
kick = [sin(tau*(57*t+1.8*(1-exp(-36*t))))*exp(-20*t) for t in (i/R for i in range(13000))]
chords = [(38,57,61,66),(35,54,57,62),(43,59,62,66),(45,55,61,64),(42,57,61,64),(35,54,57,62),(40,55,59,62),(45,55,61,64),(38,57,62,66)]
melody = [(78,0,81,83,0,81,76,0),(74,0,78,0,81,78,0,0),(79,0,78,74,0,71,74,0),(76,0,0,73,76,0,81,0),(78,0,81,85,0,81,76,0),(74,0,78,0,83,81,78,0),(79,0,76,74,0,71,76,0),(73,0,76,79,0,76,73,0),(74,0,81,0,86,0,0,0)]
for b, (ch, notes) in enumerate(zip(chords,melody)):
    s = b*2
    play(s,tone(ch[0],0),0.095)
    for j,p in enumerate(ch[1:]):
        play(s+j*0.045,tone(p,1),0.038)
    for j,p in enumerate(notes):
        if p:
            play(s+j*0.25+(j%2)*0.012,tone(p,1),0.085 if j%2 else 0.108)
    if b < 8:
        play(s+1,tone(ch[0]+12,0),0.055)
        for j in range(4):
            play(s+j*0.5+(0.26 if j%2 else 0.25),hat,0.025)
            if j%2 == 0:
                play(s+j*0.5,kick,0.085)
pcm = array.array('h')
for i,x in enumerate(mix):
    g = 32767*min(1,(N-1-i)/(R*0.68))
    pcm.append(int(g*(x+0.15*(mix[i-8269] if i>=8269 else 0))))
    pcm.append(int(g*(x+0.14*(mix[i-12403] if i>=12403 else 0))))
with wave.open('bg.wav','wb') as out:
    out.setparams((2,2,R,0,'NONE','not compressed'))
    out.writeframes(pcm.tobytes())
