"""武器の音を実際の連射間隔で並べ、K特性（ITU-R BS.1770）の聴感音量を測る。
音量は WeaponSoundCatalog の今の値を使う。リポジトリの場所で実行する:  python tools/sound/loudness.py
1挺で撃ったときの「平均」が、どの武器も -18 LUFS 前後にそろうようにする"""
import glob
import re

import numpy as np
import soundfile as sf

D="assets/sounds/synth/"
cs=lambda pat,cls: next(s for s in (open(p,encoding="utf-8").read() for p in glob.glob(pat)) if "class "+cls in s)
src=cs("src/cores/models/audio/*.cs","WeaponSoundCatalog")
# 武器 → (音の素材, 音量, 高さ)
G={w:(n,float(g),float(p or 1)) for w,n,g,p in re.findall(r'WeaponType\.(\w+)\] = new\(SETS \+ "shot_(\w+)\.tres", (-?[\d.]+)f(?:, ([\d.]+)f)?',src)}
B={w:(n,float(g),float(p or 1)) for w,n,g,p in re.findall(r'WeaponType\.(\w+)\] = Beam\("(\w+)", (-?[\d.]+)f(?:, ([\d.]+)f)?',src)}
SG=float(re.search(r"START_GAIN_DB = (-?[\d.]+)f",src)[1])
# 撃つ間隔はカタログの値から、クルーの補正ぶん（2割）速めて測る。溜めて撃つ武器はそのまま
IV={w:float(i)*(1 if c else .8) for w,i,c in re.findall(r"WeaponType\.(\w+), WeaponKind.*?new WeaponSpec\([\d.]+f, ([\d.]+)f(?:, Pellets: \d+)?(, IsCharge: true)?",cs("src/cores/models/weapon/*.cs","WeaponCatalog"),re.S)}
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
def load(n,pitch=1.):
    x,r=sf.read(D+n+".wav",always_2d=True); x=x.mean(1)
    return (np.interp(np.arange(0,len(x)-1,pitch),np.arange(len(x)),x) if pitch!=1 else x),r
def stream(w,guns):
    name,gain,pitch=G[w]; xs=[load(f"shot_{name}_{i}",pitch) for i in range(5)]; r=xs[0][1]; out=np.zeros(r*9); ev=[]
    rng=np.random.default_rng(1)
    for g in range(guns): ev+=list(np.arange(rng.random()*IV[w],8,IV[w]))
    last=-1
    for k,t in enumerate(sorted(ev)):
        if t-last<.06: continue
        last=t; x=xs[k%5][0]; i=int(t*r); out[i:i+len(x)]+=x[:len(out)-i]
    return out[:8*r]*10**(gain/20),r
for w,(n,g,p) in G.items():
    one=lufs(*stream(w,1)); two=lufs(*stream(w,2)); x,r=load(f"shot_{n}_0",p); s=lufs(np.pad(x,(0,r))*10**(g/20),r)[0]
    print(f"shot {w:13s} 間隔{IV[w]:5.2f} gain{g:6.1f}  1発 {s:6.1f}  1挺 最大{one[0]:6.1f} 平均{one[1]:6.1f}  2挺 最大{two[0]:6.1f} 平均{two[1]:6.1f}")
for w,(n,g,p) in B.items():
    x,r=load("beam_"+n,p); x=np.tile(x,6)[:6*r]*10**(g/20); s,rs=load("start_"+n,p); s=lufs(np.pad(s,(0,rs))*10**(SG/20),rs)[0]
    print(f"beam {w:13s} gain{g:6.1f}  出だし {s:6.1f}  照射中 最大{lufs(x,r)[0]:6.1f} 平均{lufs(x,r)[1]:6.1f}")
