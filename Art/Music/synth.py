import numpy as np, wave
SR=44100
rng=np.random.default_rng(7)
NOTE={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def midi(n):
    if isinstance(n,(int,float)): return n
    base=NOTE[n[0]]; i=1
    while i<len(n) and n[i] in '#b': base+= 1 if n[i]=='#' else -1; i+=1
    return base+12*(int(n[i:])+1)
def hz(n): return 440*2**((midi(n)-69)/12)
def tt(d): return np.arange(int(SR*d))/SR
def attack(s,a=0.003):
    n=max(1,int(SR*a)); s[:n]*=np.linspace(0,1,n); return s
def partials(f,d,parts):
    x=tt(d); s=np.zeros_like(x)
    for ratio,amp,tau in parts:
        if f*ratio<17000: s+=amp*np.sin(2*np.pi*f*ratio*x+rng.uniform(0,6.28))*np.exp(-x/tau)
    return s
def marimba(f,dur):
    tau=0.5*(400/f)**0.5
    return attack(partials(f,max(dur,1.0),[(1,1,tau),(3.93,0.3,tau*0.2),(9.2,0.08,0.01)]),0.002)
def glock(f,dur):
    return attack(partials(f,1.6,[(1,1,0.6),(2.76,0.25,0.18),(5.4,0.1,0.06),(8.9,0.05,0.02)]),0.001)
def pluck(f,dur,bright=1.0):
    x=tt(max(dur,0.6)+0.4); s=np.zeros_like(x)
    for k in range(1,14):
        if f*k>16000: break
        s+=(1/k**(1.3/bright))*np.sin(2*np.pi*f*k*x)*np.exp(-x*(2.2+0.9*k*k/bright))
    # damp after note length
    rel=np.ones_like(x); n=int(SR*dur); 
    if n<len(x): rel[n:]=np.exp(-(np.arange(len(x)-n)/SR)/0.06)
    return attack(s*rel,0.002)
def epiano(f,dur):
    x=tt(dur+0.8); I=1.6*np.exp(-x/0.25)
    s=np.sin(2*np.pi*f*x+I*np.sin(2*np.pi*f*x))*np.exp(-x/1.4)+0.25*np.sin(2*np.pi*f*7*x)*np.exp(-x/0.03) if f*7<17000 else np.sin(2*np.pi*f*x)*np.exp(-x/1.4)
    rel=np.ones_like(x); n=int(SR*dur)
    if n<len(x): rel[n:]=np.exp(-(np.arange(len(x)-n)/SR)/0.18)
    return attack(s*rel,0.004)
def bass(f,dur):
    x=tt(dur+0.15)
    s=np.sin(2*np.pi*f*x)+0.25*np.sin(4*np.pi*f*x)+0.08*np.sin(6*np.pi*f*x)
    env=np.exp(-x/max(dur,0.3)*0.8); n=int(SR*dur)
    env[n:]*=np.exp(-(np.arange(len(x)-n)/SR)/0.04)
    return attack(s*env,0.006)
def kick(_f=0,_d=0):
    x=tt(0.35); f=58+90*np.exp(-x/0.03)
    return np.sin(2*np.pi*np.cumsum(f)/SR)*np.exp(-x/0.12)
def hp_noise(d):
    n=rng.standard_normal(int(SR*d)); return np.diff(np.diff(n,prepend=0),prepend=0)/4
def shaker(_f=0,_d=0):
    x=tt(0.09); e=np.minimum(x/0.012,1)*np.exp(-x/0.025); return hp_noise(0.09)*e
def hat(_f=0,_d=0):
    x=tt(0.06); return hp_noise(0.06)*np.exp(-x/0.012)
def clap(_f=0,_d=0):
    x=tt(0.25); n=rng.standard_normal(len(x))
    # band-ish: difference of smoothed noise
    k=np.ones(6)/6; b=np.convolve(n,k,'same')-np.convolve(n,np.ones(30)/30,'same')
    e=np.exp(-x/0.07); 
    for off in (0.0,0.011,0.022):
        i=int(off*SR); e[i:i+int(0.006*SR)]+=0.8
    return b*e
def snap(_f=0,_d=0):
    x=tt(0.12); return (hp_noise(0.12)*0.6+np.sin(2*np.pi*1800*x)*0.3)*np.exp(-x/0.03)

class Song:
    def __init__(s,bpm,bars,swing=0.0):
        s.spb=60/bpm; s.bars=bars; s.L=int(SR*bars*4*s.spb); s.swing=swing
        s.tracks={}
    def t(s,beat):
        b=beat%1.0
        if s.swing and abs(b-0.5)<1e-6: beat+=s.swing
        return beat*s.spb
    def add(s,track,inst,note,beat,dur_beats,vel=1.0,pan=0.0):
        L,R=s.tracks.setdefault(track,[np.zeros(s.L+SR*4),np.zeros(s.L+SR*4)])
        f=hz(note) if note is not None else 0
        sig=inst(f,dur_beats*s.spb)*vel
        i=int(SR*s.t(beat)); n=min(len(sig),len(L)-i)
        gl=np.cos((pan+1)*np.pi/4); gr=np.sin((pan+1)*np.pi/4)
        L[i:i+n]+=sig[:n]*gl; R[i:i+n]+=sig[:n]*gr
    def melody(s,track,inst,bar0,text,vel=1.0,pan=0.0,octave=0):
        beat=bar0*4
        for tok in text.split():
            n,d=tok.split(':'); d=float(d)
            if n!='r': s.add(track,inst,midi(n)+12*octave,beat,d,vel*rng.uniform(0.9,1.05),pan)
            beat+=d
        return beat
    def render(s,mix,rev_send,out,lufs=-16.0):
        import subprocess,os
        L=np.zeros(s.L+SR*4); R=np.zeros_like(L); sl=np.zeros_like(L); sr=np.zeros_like(L)
        for name,(a,b) in s.tracks.items():
            g=mix.get(name,1.0); L+=a*g; R+=b*g; r=rev_send.get(name,0.2); sl+=a*g*r; sr+=b*g*r
        # reverb IR: decaying noise, different per channel
        n=int(SR*1.8); x=np.arange(n)/SR
        def ir():
            v=rng.standard_normal(n)*np.exp(-x/0.42); v[:int(0.02*SR)]=0
            v=np.convolve(v,np.ones(8)/8,'same'); return v/np.sqrt(np.sum(v**2))
        N=1<<int(np.ceil(np.log2(len(L)+n)))
        wl=np.fft.irfft(np.fft.rfft(sl,N)*np.fft.rfft(ir(),N),N)[:len(L)]
        wr=np.fft.irfft(np.fft.rfft(sr,N)*np.fft.rfft(ir(),N),N)[:len(L)]
        L+=wl*0.9; R+=wr*0.9
        # wrap tail onto loop start for a seamless loop
        def wrap(v):
            o=v[:s.L].copy(); tail=v[s.L:]; o[:len(tail)]+=tail; return o
        L=wrap(L); R=wrap(R)
        def hpf(v,fc=45):
            V=np.fft.rfft(v); fr=np.fft.rfftfreq(len(v),1/SR); V*=1/np.sqrt(1+(fc/np.maximum(fr,1e-3))**4); return np.fft.irfft(V,len(v))
        L=hpf(L); R=hpf(R)
        st=np.stack([L,R],1); st/=np.max(np.abs(st))
        tmp=out+'.tmp.wav'
        def write(arr,p):
            with wave.open(p,'wb') as w:
                w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((np.clip(arr,-1,1)*32767).astype('<i2').tobytes())
        write(st*0.5,tmp)
        r=subprocess.run(['ffmpeg','-hide_banner','-i',tmp,'-af','ebur128','-f','null','-'],capture_output=True,text=True).stderr
        I=float(r.split('Integrated loudness:')[1].split('I:')[1].split('LUFS')[0])
        gain=10**((lufs-I)/20)*0.5
        y=st*gain; y=np.tanh(y) if np.max(np.abs(y))>0.9 else y
        write(y*0.97 if np.max(np.abs(y))>0.97 else y,out)
        os.remove(tmp)
        return I, s.L/SR
