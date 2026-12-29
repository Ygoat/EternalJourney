"""武器の音を実際の連射間隔で並べ、K特性（ITU-R BS.1770）の聴感音量を測る。
音量は WeaponSoundCatalog の今の値を使う。リポジトリの場所で実行する:  python tools/sound/loudness.py
1挺で撃ったときの「平均」が、どの武器も -18 LUFS 前後にそろうようにする"""
import glob
import re

import numpy as np
import soundfile as sf

D="assets/sounds/synth/"
src=next(s for s in (open(p,encoding="utf-8").read() for p in glob.glob("src/cores/models/audio/*.cs")) if "class WeaponSoundCatalog" in s)
G={n:float(g) for n,g in re.findall(r'"shot_(\w+)\.tres", (-?[\d.]+)f',src)}
B={n:float(g) for n,g in re.findall(r'Beam\("(\w+)", (-?[\d.]+)f',src)}
SG=float(re.search(r"START_GAIN_DB = (-?[\d.]+)f",src)[1])
IV={"normal":.08,"penetrate":.08,"scatter":.28,"explosion":.75}
def K(x,r):
    n=len(x); f=np.fft.rfftfreq(n,1/r); z=np.exp(-2j*np.pi*f/r)
    def bq(b,a): return (b[0]+b[1]*z+b[2]*z*z)/(1+a[0]*z+a[1]*z*z)
    # 高域の棚（+4dB, 1681Hz）と低域の切り（38Hz）を r に合わせて作る
    A=10**(3.99984/20); k=np.tan(np.pi*1681.97/r); q=.70717; vb=A**.49966
    a0=1+k/q+k*k; H1=bq([(A+vb*k/q+k*k)/a0,2*(k*k-A)/a0,(A-vb*k/q+k*k)/a0],[2*(k*k-1)/a0,(1-k/q+k*k)/a0])
    k=np.tan(np.pi*38.135/r); q=.50033; a0=1+k/q+k*k; H2=bq([1,-2,1],[2*(k*k-1)/a0,(1-k/q+k*k)/a0])
    return np.fft.irfft(np.fft.rfft(x)*H1*H2,n)
def lufs(x,r):
    y=K(np.pad(x,(0,r)),r)[:len(x)]; w=int(.4*r); c=np.cumsum(np.r_[0,y**2]); m=(c[w:]-c[:-w])/w
    return -.691+10*np.log10(m.max()+1e-12), -.691+10*np.log10(np.mean(y[r//2:]**2)+1e-12)
def load(n): 
    x,r=sf.read(D+n+".wav",always_2d=True); return x.mean(1),r
def stream(name,guns,gain):
    xs=[load(f"shot_{name}_{i}") for i in range(5)]; r=xs[0][1]; out=np.zeros(r*7); ev=[]
    rng=np.random.default_rng(1)
    for g in range(guns): ev+=list(np.arange(rng.random()*IV[name],6,IV[name]))
    last=-1
    for k,t in enumerate(sorted(ev)):
        if t-last<.06: continue
        last=t; x=xs[k%5][0]; i=int(t*r); out[i:i+len(x)]+=x[:len(out)-i]
    return out[:6*r]*10**(gain/20),r
for n,g in G.items():
    one=lufs(*stream(n,1,g)); two=lufs(*stream(n,2,g)); x,r=load(f"shot_{n}_0"); s=lufs(np.pad(x,(0,r))*10**(g/20),r)[0]
    print(f"shot {n:10s} gain{g:6.1f}  1発 {s:6.1f}  1挺 最大{one[0]:6.1f} 平均{one[1]:6.1f}  2挺 最大{two[0]:6.1f} 平均{two[1]:6.1f}")
for n,g in B.items():
    x,r=load("beam_"+n); x=np.tile(x,6)[:6*r]*10**(g/20); s,rs=load("start_"+n); s=lufs(np.pad(s,(0,rs))*10**(SG/20),rs)[0]
    print(f"beam {n:10s} gain{g:6.1f}  出だし {s:6.1f}  照射中 最大{lufs(x,r)[0]:6.1f} 平均{lufs(x,r)[1]:6.1f}")
