import re, subprocess, numpy as np, soundfile as sf
from kokoro_onnx import Kokoro
SRC="/home/user/Ringside/.claude/worktrees/agent-a88ba6241af034a0f/Assets/Ringside/Resources/Ringside/Voice/SOURCES.md"
rows=re.findall(r"\| (vo_\w+\.ogg) \| (.*?) \|",open(SRC).read())
print(len(rows))
k=Kokoro("/tmp/claude-0/k/kokoro-v1.0.onnx","/tmp/claude-0/k/voices-v1.0.bin")
def shout(t):
    # exclamatory lines read more energetically; keep NEW CHAMPION caps
    return t
FX=("highpass=f=90,acompressor=threshold=-24dB:ratio=3.5:attack=4:release=90:makeup=3,"
    "equalizer=f=3000:t=q:w=1.2:g=3,equalizer=f=180:t=q:w=1:g=2,"
    "asetrate=24000*0.97,aresample=44100,"
    "aecho=0.8:0.55:35|110:0.22|0.10,")
def run(a):
    return subprocess.run(a,capture_output=True,text=True)
for name,text in rows:
    t=text
    spd=1.18 if "!" in t else 1.1
    s,sr=k.create(t,voice="am_fenrir",speed=spd,lang="en-us")
    raw=f"/tmp/claude-0/k/raw/{name[:-4]}.wav"; sf.write(raw,s,sr)
    base=["ffmpeg","-y","-v","error","-i",raw,"-af"]
    trim="silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.02,areverse,silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.02,areverse,"
    chain=trim+FX
    tmp="/tmp/claude-0/k/tmp.wav"
    run(base+[chain+"alimiter=limit=0.9",tmp,"-ar","44100","-ac","1"])
    r=run(["ffmpeg","-nostats","-i",tmp,"-af","volumedetect","-f","null","-"]).stderr
    m=float(re.search(r"mean_volume: (-?[\d.]+)",r).group(1))
    g=-20-m
    out=f"/tmp/claude-0/k/out/{name}"
    r=run(["ffmpeg","-y","-v","error","-i",tmp,"-af",f"volume={g}dB,alimiter=limit=0.7:level=false","-ac","1","-ar","44100","-c:a","libvorbis","-b:a","80k",out])
    r2=run(["ffmpeg","-nostats","-i",out,"-af","volumedetect","-f","null","-"]).stderr
    mm=re.search(r"mean_volume: (-?[\d.]+)",r2).group(1); mx=re.search(r"max_volume: (-?[\d.]+)",r2).group(1)
    d=run(["ffprobe","-v","error","-show_entries","format=duration","-of","csv=p=0",out]).stdout.strip()
    print(name,d,mm,mx,r.stderr[:80])
