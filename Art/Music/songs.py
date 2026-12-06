import sys; sys.path.insert(0,'/home/user/scripts')
from synth import *
OUT=sys.argv[1]
def chord_notes(root,kind):
    iv={'maj':[0,4,7],'min':[0,3,7],'maj7':[0,4,7,11],'m7':[0,3,7,10],'7':[0,4,7,10]}[kind]
    r=midi(root); return [r+i for i in iv]

# ---------- A: Sunny marimba, C major 112 bpm ----------
def song_a():
    s=Song(112,32)
    prog=[('C3','maj'),('G2','maj'),('A2','min'),('F2','maj')]
    progB=[('F2','maj'),('G2','maj'),('E2','min'),('A2','min'),('F2','maj'),('G2','maj'),('C3','maj'),('C3','maj')]
    chords=[prog[i%4] for i in range(4)]+[prog[i%4] for i in range(8)]+progB+[prog[i%4] for i in range(8)]+[prog[i%4] for i in range(4)]
    for bar,(root,kind) in enumerate(chords):
        b0=bar*4; c=chord_notes(root,kind); up=[n+12 for n in c]
        # broken marimba chord in eighths
        pat=[up[0],up[1],up[2],up[1]+12 if len(up)>2 else up[1],up[2],up[1],up[2],up[1]]
        pat=[up[0],up[2],up[1]+12,up[2],up[0]+12,up[2],up[1]+12,up[2]]
        for i,n in enumerate(pat):
            s.add('comp',marimba,n,b0+i*0.5,0.5,0.42 if i%2 else 0.55,-0.35)
        # bass
        r=c[0]
        s.add('bass',bass,r,b0,1.4,1.0); s.add('bass',bass,r+7,b0+1.5,0.5,0.6); s.add('bass',bass,r,b0+2,1.4,0.9); s.add('bass',bass,r+12,b0+3.5,0.5,0.55)
        # drums
        s.add('kick',kick,None,b0,1,1.0); s.add('kick',kick,None,b0+2,1,0.8)
        for i in range(8): s.add('shk',shaker,None,b0+i*0.5,0.5,0.9 if i%2 else 0.5,0.4)
        if bar>=4 and bar<28: s.add('snap',snap,None,b0+1,1,0.9,0.15); s.add('snap',snap,None,b0+3,1,0.9,0.15)
    A=["E5:.5 G5:.5 C6:1 B5:.5 G5:.5 A5:1","G5:1.5 D5:.5 G5:1 r:1","A5:.5 C6:.5 E6:1 D6:.5 C6:.5 A5:1","C6:1.5 A5:.5 F5:1 r:1",
       "E5:.5 G5:.5 C6:1 D6:.5 E6:.5 D6:1","B5:1.5 G5:.5 D6:1 r:1","C6:.5 B5:.5 A5:1 E5:.5 G5:.5 A5:1","A5:1 G5:1 F5:.5 E5:.5 D5:1"]
    B=["A5:1 A5:.5 G5:.5 F5:1 A5:1","B5:1 B5:.5 A5:.5 G5:1 D6:1","E6:1.5 D6:.5 B5:1 G5:1","A5:2 r:1 E5:1",
       "F5:.5 A5:.5 C6:1 A5:.5 C6:.5 F6:1","D6:.5 B5:.5 G5:1 B5:.5 D6:.5 G6:1","E6:1 D6:.5 C6:.5 D6:1 E6:1","C6:2 r:2"]
    T=["r:2 G5:.5 C6:.5 E6:1","D6:2 r:2","r:2 E6:.5 C6:.5 A5:1","G5:2 r:2"]
    for i,m in enumerate(A): s.melody('lead',marimba,4+i,m,1.0,0.15)
    for i,m in enumerate(B): s.melody('lead',marimba,12+i,m,1.0,0.15); s.melody('glock',glock,12+i,m,0.35,0.3)
    for i,m in enumerate(A): s.melody('lead',marimba,20+i,m,1.0,0.15)
    for i,m in enumerate(A[4:]): s.melody('glock',glock,24+i,m,0.3,0.3)
    for i,m in enumerate(T): s.melody('glock',glock,28+i,m,0.5,0.3)
    return s,{'comp':0.6,'bass':0.5,'kick':0.45,'shk':0.25,'snap':0.3,'lead':0.95,'glock':0.5},{'comp':0.25,'lead':0.3,'glock':0.45,'bass':0.02,'kick':0.0,'shk':0.1,'snap':0.25}

# ---------- B: Picnic ukulele, G major 100 bpm swing ----------
def song_b():
    s=Song(100,32,swing=0.08)
    pA=[('G3','maj'),('E3','min'),('C3','maj'),('D3','maj')]
    pB=[('C3','maj'),('D3','maj'),('B2','min'),('E3','min'),('C3','maj'),('D3','maj'),('G3','maj'),('G3','maj')]
    chords=pA+pA+pA+pB+pA+pA+pA
    strum=[(0,1,1.0,'d'),(1,0.5,0.7,'d'),(1.5,0.5,0.6,'u'),(2.5,0.5,0.6,'u'),(3,0.5,0.8,'d'),(3.5,0.5,0.6,'u')]
    for bar,(root,kind) in enumerate(chords):
        b0=bar*4; c=chord_notes(root,kind)
        voic=sorted([n if n>=midi('G4')-5 else n+12 for n in c]); voic=[n+12 if n<60 else n for n in voic]
        for beat,d,v,dirn in strum:
            notes=voic if dirn=='d' else voic[::-1]
            for k,n in enumerate(notes):
                s.add('uke',lambda f,dd: pluck(f,dd,1.3),n,b0+beat+k*0.025,d,v*0.55,-0.3+0.15*k)
        r=c[0]-12 if c[0]>=midi('E3') else c[0]
        while r<midi('E2'): r+=12
        s.add('bass',bass,r,b0,0.9,1.0); s.add('bass',bass,r+7,b0+2,0.9,0.8); s.add('bass',bass,r+12 if bar%2 else r+7,b0+3.5,0.4,0.5)
        s.add('kick',kick,None,b0,1,0.9); s.add('kick',kick,None,b0+2.5,1,0.5)
        if bar>=4: s.add('clap',clap,None,b0+1,1,0.8,0.1); s.add('clap',clap,None,b0+3,1,0.8,0.1)
        for i in range(8): s.add('hat',hat,None,b0+i*0.5,0.5,0.8 if i%2 else 0.45,0.45)
    A=["B5:.5 D6:.5 B5:.5 G5:.5 A5:1 B5:1","G5:1.5 E5:.5 G5:1 r:1","E6:.5 D6:.5 C6:.5 B5:.5 A5:1 G5:1","A5:2 F#5:1 r:1",
       "B5:.5 D6:.5 G6:1 F#6:.5 E6:.5 D6:1","B5:1.5 G5:.5 E5:1 r:1","C6:.5 E6:.5 D6:.5 C6:.5 B5:1 A5:1","A5:1 B5:.5 A5:.5 F#5:1 D5:1"]
    B=["E5:1 G5:1 C6:1.5 B5:.5","A5:1 F#5:1 D6:1.5 C6:.5","B5:1 D6:1 F#6:1 E6:1","G6:2 E6:1 r:1",
       "E6:.5 D6:.5 C6:1 G5:.5 A5:.5 C6:1","D6:.5 C6:.5 A5:1 F#5:.5 A5:.5 D6:1","B5:1 D6:1 G6:2","r:4"]
    T=["r:2 D6:.5 B5:.5 G5:1","E5:2 r:2","r:2 E6:.5 D6:.5 C6:1","A5:2 r:2"]
    for i,m in enumerate(A): s.melody('lead',glock,4+i,m,0.9,0.2,-12)
    for i,m in enumerate(B): s.melody('lead',glock,12+i,m,0.9,0.2,-12); s.melody('lead2',lambda f,d: pluck(f,d,2.0),12+i,m,0.45,-0.2,-12)
    for i,m in enumerate(A): s.melody('lead',glock,20+i,m,0.9,0.2,-12)
    for i,m in enumerate(A): s.melody('lead2',lambda f,d: pluck(f,d,2.0),20+i,m,0.35,-0.2,-12)
    for i,m in enumerate(T): s.melody('lead',glock,28+i,m,0.7,0.2,-12)
    return s,{'uke':0.9,'bass':0.38,'kick':0.35,'clap':0.35,'hat':0.2,'lead':1.2,'lead2':0.6},{'uke':0.2,'lead':0.35,'lead2':0.25,'bass':0.02,'kick':0,'clap':0.3,'hat':0.1}

# ---------- C: Calm shelf, F major 84 bpm ----------
def song_c():
    s=Song(84,24)
    p=[('F3','maj7'),('D3','m7'),('G3','m7'),('C3','7')]
    chords=p*6
    for bar,(root,kind) in enumerate(chords):
        b0=bar*4; c=chord_notes(root,kind)
        v=[n if n>=midi('E3') else n+12 for n in c]; v=sorted(v)
        for n in v: s.add('ep',epiano,n,b0,2.2,0.32,-0.2)
        for n in v[1:]: s.add('ep',epiano,n,b0+2.5,1.2,0.2,-0.2)
        for n in v[1:]: s.add('ep',epiano,n,b0+3.5,0.4,0.14,-0.2)
        if 4<=bar<22:
            arp=[v[0]+12,v[1]+12,v[2]+12,v[-1]+12,v[2]+12,v[1]+12,v[2]+12,v[-1]+12]
            for i,n in enumerate(arp): s.add('arp',lambda f,d: pluck(f,d,0.8),n,b0+i*0.5,0.4,0.35 if i%2 else 0.45,0.45)
        r=c[0]-12 if c[0]>=midi('E3') else c[0]
        while r<midi('E2'): r+=12
        s.add('bass',bass,r,b0,1.8,1.0); s.add('bass',bass,r+7,b0+2,1.0,0.75); s.add('bass',bass,r+5 if bar%4==3 else r+12,b0+3,0.9,0.55)
        if bar>=2: s.add('kick',kick,None,b0,1,0.7); s.add('kick',kick,None,b0+2.5,1,0.35)
        for i in range(8): s.add('hat',shaker,None,b0+i*0.5,0.5,0.6 if i%2 else 0.3,0.35)
        if 4<=bar<22: s.add('rim',snap,None,b0+3,1,0.5,-0.1)
    A=["A5:1 C6:1 E6:1.5 r:.5","D6:1.5 C6:.5 A5:2","Bb5:1 D6:1 F6:1 E6:.5 D6:.5","C6:3 r:1",
       "A5:.5 C6:.5 F6:1 E6:.5 C6:.5 A5:1","F5:1 A5:1 D6:2","D6:.5 F6:.5 Bb5:1 A5:.5 G5:.5 F5:1","E5:2 G5:1 r:1"]
    A2=A[:5]+["F6:1.5 E6:.5 D6:2","Bb5:1 A5:1 G5:1 C6:1","F5:3 r:1"]
    for i,m in enumerate(A): s.melody('lead',glock,4+i,m,0.75,0.15,-12)
    for i,m in enumerate(A2): s.melody('lead',glock,12+i,m,0.75,0.15,-12); s.melody('lead2',marimba,12+i,m,0.4,-0.15,-12)
    T=["r:2 C6:.5 A5:.5 F5:1","r:4","r:2 D6:.5 Bb5:.5 G5:1","r:4"]
    for i,m in enumerate(T): s.melody('lead',glock,20+i,m,0.55,0.15,-12)
    return s,{'ep':1.0,'arp':0.6,'bass':0.32,'kick':0.3,'hat':0.18,'rim':0.25,'lead':1.2,'lead2':0.55},{'ep':0.3,'arp':0.4,'lead':0.45,'lead2':0.3,'bass':0.02,'kick':0,'hat':0.1,'rim':0.3}

which=sys.argv[2:] or ['a','b','c']
for k in which:
    s,mix,rev={'a':song_a,'b':song_b,'c':song_c}[k]()
    print(k, s.render(mix,rev,f'{OUT}/music_{k}.wav'))
