"""Procedural SFX for Ringside. Pure numpy/scipy synthesis, no samples: the project owns the output outright.
Usage: python3 synth_sfx.py <outdir>   (writes 16-bit wav files; encode to mp3 with ffmpeg)"""
import sys, numpy as np, soundfile as sf
from scipy import signal
SR=44100
rng=np.random.default_rng(20261220)
def t(d): return np.arange(int(d*SR))/SR
def bp(x,lo,hi,o=2): return signal.sosfilt(signal.butter(o,[lo,hi],'band',fs=SR,output='sos'),x)
def lp(x,f,o=2): return signal.sosfilt(signal.butter(o,f,'low',fs=SR,output='sos'),x)
def hp(x,f,o=2): return signal.sosfilt(signal.butter(o,f,'high',fs=SR,output='sos'),x)
def noise(n): return rng.standard_normal(n)
def norm(x,peak): return x/np.abs(x).max()*peak
def stereo(l,r=None): return np.stack([l, l if r is None else r],1)
def reverb(x,d=0.5,decay=4.0,mix=0.3):
    n=int(d*SR); ir=noise(n)*np.exp(-decay*np.arange(n)/n*3); ir=lp(ir,6000)
    wet=signal.fftconvolve(x,ir)[:len(x)]; wet=wet/np.abs(wet).max()*np.abs(x).max()
    return x*(1-mix)+wet*mix

def bell():
    d=2.5; tt=t(d)
    # boxing ring bell: struck bronze, inharmonic partials, two strikes (ding-ding)
    base=720
    parts=[(1,1.0,2.2),(2.01,0.6,1.7),(2.76,0.7,1.4),(4.07,0.45,1.0),(5.43,0.35,0.8),(6.8,0.2,0.6),(8.9,0.12,0.4)]
    def strike(tt):
        y=np.zeros_like(tt)
        for r,a,dec in parts:
            f=base*r*(1+rng.uniform(-0.002,0.002))
            y+=a*np.sin(2*np.pi*f*tt+rng.uniform(0,6.28))*np.exp(-tt*dec*1.8)
            # slight beating partner
            y+=0.5*a*np.sin(2*np.pi*(f+rng.uniform(1.5,3.5))*tt)*np.exp(-tt*dec*1.8)
        click=hp(noise(len(tt)),2500)*np.exp(-tt*300)*0.8
        return y+click
    y=np.zeros(len(tt))
    for st,g in [(0,1.0),(0.42,0.9),(0.84,0.85)]:
        s=strike(tt[:len(tt)-int(st*SR)]); y[int(st*SR):]+=s*g
    y=reverb(y,0.35,3,0.18)
    y*=np.minimum(1,(tt)/0.002)*np.minimum(1,(d-tt)/0.1)
    y=norm(y,0.32)  # old: max -10 dB
    return stereo(y)

def impact(d,low,thump_dec,body_f,slap,gain,weight):
    tt=t(d); n=len(tt)
    thump=np.sin(2*np.pi*(low+ low*1.2*np.exp(-tt*35))*tt)*np.exp(-tt*thump_dec)  # pitch-dropping sine
    body=bp(noise(n),body_f*0.5,body_f*2.2)*np.exp(-tt*thump_dec*1.4)
    mat=hp(noise(n),1800)*np.exp(-tt*slap)   # mat slap / skin
    crack=lp(hp(noise(n),900),6000)*np.exp(-tt*(slap*2.5))
    y=weight*thump*1.0+0.9*body+0.45*mat+0.5*crack
    # soft saturation for punch
    y=np.tanh(y*1.6)
    y=reverb(y,0.25,3,0.12)
    y*=np.minimum(1,tt/0.0008)*np.minimum(1,(d-tt)/(d*0.15))
    return stereo(norm(y,gain))

def crowd_voice_layer(n,fc,bw,mod_hz,depth):
    x=bp(noise(n),max(60,fc-bw/2),fc+bw/2,2)
    tt=np.arange(n)/SR
    m=1+depth*np.sin(2*np.pi*mod_hz*tt+rng.uniform(0,6.28))
    return x*np.clip(m,0,None)

def seamless(x,xf):
    """Make loop seamless: crossfade tail into head; returns len(x)-xf samples."""
    n=len(x)-xf; fi=np.linspace(0,1,xf)[:,None]
    out=x[:n].copy(); out[:xf]=x[:xf]*fi**0.5 + x[n:]*(1-fi)**0.5
    # equal-power crossfade
    return out

def crowd(d,voices,lo,hi,sweep,gain,cheer_mod):
    total=d+1.0; n=int(total*SR); tt=np.arange(n)/SR
    chans=[]
    for ch in range(2):
        y=np.zeros(n)
        for v in range(voices):
            fc=rng.uniform(lo,hi); bw=fc*rng.uniform(0.4,1.0)
            y+=crowd_voice_layer(n,fc,bw,rng.uniform(0.15,1.2),rng.uniform(0.3,0.8))*rng.uniform(0.4,1)
        # broad wash
        y+=bp(noise(n),200,3500)*0.6
        # slow swell envelope (crowd breathing / chants)
        env=1+cheer_mod*np.sin(2*np.pi*0.23*tt+rng.uniform(0,6))+cheer_mod*0.6*np.sin(2*np.pi*0.51*tt+rng.uniform(0,6))
        y*=np.clip(env,0.2,None)
        # vowel-ish formant colour: emphasise 500 and 1500
        y=y+0.8*bp(y,400,700)+0.6*bp(y,1200,1900)
        chans.append(y)
    x=np.stack(chans,1)
    x=seamless(x,int(1.0*SR))
    return x*gain/np.abs(x).max()

def murmur():
    x=crowd(10.0,60,120,1100,0,1.0,0.15)
    x=lp(x.T,2500,2).T  # darker, distant
    return x/np.abs(x).max()*0.25   # +14 dB: at 0.05 it could not be heard under the music

def roar():
    x=crowd(10.0,110,180,2800,0,1.0,0.35)
    # compress dynamics a little so it reads as loud crowd, not noise
    x=np.tanh(x/np.abs(x).max()*1.1)
    return x/np.abs(x).max()*0.5   # old: max -4 dB; slightly lower, roar is denser than the old file

def gasp():
    d=3.0; tt=t(d); n=len(tt)
    out=[]
    for ch in range(2):
        y=np.zeros(n)
        # many "ooh" voices: harmonic-rich glottal-ish source through formants, swelling then fading
        for v in range(40):
            f0=rng.uniform(110,260); drift=rng.uniform(-0.05,0.08)
            ph=2*np.pi*np.cumsum(f0*(1+drift*tt/d+0.01*np.sin(2*np.pi*rng.uniform(4,6)*tt)))/SR
            src=sum(np.sin(h*ph)/h**1.2 for h in range(1,18))
            src+=0.5*noise(n)
            onset=rng.uniform(0.0,0.35)
            env=np.clip((tt-onset)/0.9,0,1)**1.5*np.exp(-np.clip(tt-onset-0.9,0,None)*1.1)
            y+=src*env*rng.uniform(0.5,1.0)
        # "ooh" formants F1~300 F2~800 (rising slightly to "aah" for the sharp-inhale feel)
        y=bp(y,200,420,2)*1.0+bp(y,650,1000,2)*0.8+bp(y,2200,3000,2)*0.15
        # breathy inhale hiss
        y+=bp(noise(n),2500,7000)*np.clip(tt/0.3,0,1)*np.exp(-tt*2.2)*0.35
        out.append(y)
    y=np.stack(out,1)
    y=reverb(y.T,0.5,3,0.25).T if False else y
    y*=np.minimum(1,(d-tt)/0.5)[:,None]
    return norm(y,0.58)  # old: max -4.8 dB

def sting():
    d=3.0; tt=t(d); n=len(tt)
    # dramatic brass hit: stacked detuned saws (power-chord stab, minor), filter envelope opens fast, long tail + sub boom
    notes=[110.0,164.8,220.0,261.6,329.6]  # A2 E3 A3 C4 E4 : A minor stab
    y=np.zeros(n)
    for f in notes:
        for det in (-0.006,0,0.007):
            ff=f*(1+det)
            ph=2*np.pi*ff*tt
            y+=signal.sawtooth(ph)*0.07
    # brass-like amplitude: quick swell then decay
    amp=(1-np.exp(-tt*60))*np.exp(-tt*1.6)
    # filter sweep via block-wise lowpass crossfade
    out=np.zeros(n); blocks=[(300,0.00),(900,0.03),(2500,0.09),(4500,0.18),(2000,0.5),(900,1.2)]
    # time-varying lowpass: mix several static filtered versions by envelope
    cut=np.interp(tt,[b[1] for b in blocks],[b[0] for b in blocks])
    fl=[(f,lp(y,f,3)) for f in (300,900,2500,4500)]
    for i in range(len(fl)-1):
        (f0,a),(f1,b)=fl[i],fl[i+1]
        w=np.clip((cut-f0)/(f1-f0),0,1)
        sel=(cut>=f0)&(cut<f1+1e-9)
        out[sel]=a[sel]*(1-w[sel])+b[sel]*w[sel]
    out[cut<300]=fl[0][1][cut<300]; out[cut>=4500]=fl[-1][1][cut>=4500]
    out*=amp
    # sub boom and impact noise
    sub=np.sin(2*np.pi*(45+60*np.exp(-tt*8))*tt)*np.exp(-tt*2.4)*0.9
    hit=bp(noise(n),100,2500)*np.exp(-tt*25)*0.35
    cym=hp(noise(n),5000)*np.exp(-tt*4)*0.04
    z=out*1.0+sub+hit+cym
    z=np.tanh(z*0.9)
    z=reverb(z,0.9,3.5,0.2)
    z*=np.minimum(1,(d-tt)/0.4)
    return stereo(norm(z,0.85))  # old max -1.6 dB

if __name__=="__main__":
    o=sys.argv[1]
    sets={"bell":bell(),
      "impact_heavy":impact(1.5,52,9,160,26,0.82,1.4),
      "impact_light":impact(0.6,95,22,260,45,0.66,0.8),
      "crowd_murmur_loop":murmur(),"crowd_roar_loop":roar(),
      "nearfall_gasp":gasp(),"finisher_sting":sting()}
    for k,v in sets.items():
        sf.write(f"{o}/{k}.wav",v,SR,subtype="PCM_16"); print(k,v.shape[0]/SR)
