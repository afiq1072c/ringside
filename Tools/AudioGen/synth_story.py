"""The story's music and sounds, made in code: no samples, so the project owns them outright.
Usage: python3 Tools/AudioGen/synth_story.py [out_dir]   (needs numpy and ffmpeg; without out_dir writes into Resources)

story_kite   the kite melody: a felt piano and a music box in A minor, 3/4; strings join the second time round (loops)
story_crane  Silas Crane: a low drone, a semitone that will not resolve, a watch ticking (loops)
story_phone  four rings of an old wall phone    story_fall   a body on the mat, then one bell
story_snap   a kite string going                story_wind, story_rain, story_room, story_clock, story_van   loops"""
import os, subprocess, sys, tempfile, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(20261222)
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Ringside/Resources/Ringside")


def t(d): return np.arange(int(d * SR)) / SR
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)


def filt(x, lo=None, hi=None, order=2):
    """Band edges by FFT with a Butterworth-shaped slope."""
    f = np.fft.rfftfreq(len(x), 1 / SR); g = np.ones_like(f)
    if hi: g /= np.sqrt(1 + (f / hi) ** (2 * order))
    if lo: g *= np.sqrt(1 - 1 / (1 + (f / lo) ** (2 * order)))
    return np.fft.irfft(np.fft.rfft(x) * g, len(x))


def reverb(x, seconds, mix, bright=3500):
    """Stereo room: decaying noise, a different one for each ear."""
    n = int(seconds * SR); size = len(x) + n; out = []
    for _ in range(2):
        ir = filt(rng.standard_normal(n), 120, bright) * np.exp(-6.5 * np.arange(n) / n)
        ir /= np.sqrt((ir ** 2).sum())
        out.append(np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size))
    dry = np.concatenate([x, np.zeros(n)])
    return np.stack([dry * (1 - mix) + w * mix for w in out], 1)


def wrap(y, n):
    """Fold the tail back over the start so the loop has no seam."""
    out = y[:n].copy()
    tail = y[n:]
    while len(tail):
        k = min(n, len(tail)); out[:k] += tail[:k]; tail = tail[k:]
    return out


def piano(m, d, v):
    f = hz(m); tt = t(d); y = np.zeros_like(tt)
    for k in range(1, 9):
        fk = f * k * np.sqrt(1 + 0.0004 * k * k)
        if fk > 9000: break
        y += np.sin(2 * np.pi * fk * tt + rng.uniform(0, 6.28)) * np.exp(-tt * (0.9 + 0.55 * k)) / k ** 1.7
    knock = filt(rng.standard_normal(len(tt)), 80, 500) * np.exp(-tt * 70) * 0.25  # the felt
    return (y + knock) * np.minimum(1, tt / 0.012) * np.minimum(1, (d - tt) / 0.08) * v


def box(m, d, v):
    f = hz(m); tt = t(d)
    y = sum(a * np.sin(2 * np.pi * f * r * tt) * np.exp(-tt * k) for r, a, k in ((1, 1, 2.2), (3.01, 0.35, 5), (6.2, 0.12, 9)))
    return y * np.minimum(1, tt / 0.003) * np.minimum(1, (d - tt) / 0.05) * v


def strings(m, d, v, attack=0.9):
    f = hz(m); tt = t(d); y = np.zeros_like(tt)
    for cents in (-7, 0, 6):
        vib = 1 + 0.0025 * np.sin(2 * np.pi * (4.7 + cents * 0.03) * tt)
        ph = 2 * np.pi * np.cumsum(f * 2 ** (cents / 1200) * vib) / SR
        for k in range(1, 12): y += np.sin(ph * k + cents) / k ** 1.5
    env = np.minimum(1, tt / attack) * np.minimum(1, (d - tt) / 1.0)
    return filt(y, 90, 1500) * np.clip(env, 0, 1) * v / 3


def kite():
    beat = 60 / 66; bar = 3 * beat
    chords = [(45, 52, 57), (41, 48, 57), (48, 52, 55), (43, 50, 55), (45, 52, 57), (41, 48, 57), (38, 50, 53), (40, 52, 56),
              (41, 48, 57), (43, 50, 59), (48, 52, 55), (45, 52, 60), (41, 48, 57), (43, 50, 55), (45, 52, 57), (45, 52, 57)]
    tune = [[(69, 1), (72, 1), (76, 1)], [(81, 2), (79, 1)], [(76, 3)], [(74, 2), (71, 1)],
            [(72, 1), (76, 1), (81, 1)], [(84, 2), (81, 1)], [(77, 2), (76, 1)], [(71, 3)],
            [(81, 2), (84, 1)], [(83, 2), (79, 1)], [(76, 2), (79, 1)], [(81, 3)],
            [(77, 1), (76, 1), (74, 1)], [(74, 2), (71, 1)], [(69, 3)], []]
    n = int(32 * bar * SR); y = np.zeros(n + 6 * SR)
    def add(at, s):
        i = int(at * SR); y[i:i + len(s)] += s[:len(y) - i]
    for rep in range(2):
        for b in range(16):
            t0 = (rep * 16 + b) * bar + rng.uniform(0, 0.012)
            lo, mid, hi = chords[b]
            add(t0, piano(lo, 3.6, 0.40)); add(t0 + beat, piano(mid, 2.4, 0.20)); add(t0 + 2 * beat, piano(hi, 2.2, 0.18))
            at = t0
            for m, d in tune[b]:
                add(at + rng.uniform(0, 0.02), piano(m, 3.2, 0.42))
                if rep == 1 or b % 4 == 0: add(at, box(m + 12, 2.2, 0.075))
                at += d * beat
            if rep == 1:
                for m in (lo, mid, hi): add(t0, strings(m, bar + 1.1, 0.10))
                if b in (4, 5, 8, 9, 10, 11): add(t0, strings(tune[b][0][0], bar + 1.0, 0.09, 0.6))
    out = wrap(reverb(filt(y, 40, 5200), 2.8, 0.30), n)
    return out * 0.42 / np.abs(out).max() * 1.6


def crane():
    d = 24.0; n = int(d * SR); y = np.zeros(n + 5 * SR); tt = t(d)
    lfo = 0.75 + 0.25 * np.sin(2 * np.pi * tt * 2 / d)
    for f, a in ((55.0, 1), (55.0 + 1 / 8, 0.8), (110.0, 0.35), (82.5, 0.3)):  # whole cycles in 24 s, so it loops
        y[:n] += np.sin(2 * np.pi * f * tt) * a * lfo * 0.30
    for at, m, v in ((2, 57, 0.16), (2, 58, 0.12), (10, 64, 0.12), (10, 65, 0.10), (17, 57, 0.15), (17, 58, 0.13)):
        s = strings(m, 6.5, v, 2.6); y[int(at * SR):int(at * SR) + len(s)] += s
    for k in range(24):  # his watch
        c = filt(rng.standard_normal(int(0.05 * SR)), 2200, 7000) * np.exp(-t(0.05) * 160) * (0.10 if k % 2 else 0.07)
        i = int((k + 0.2) * SR); y[i:i + len(c)] += c
    out = wrap(reverb(y, 2.2, 0.25, 2500), n)
    return out / np.abs(out).max() * 0.5


def phone():
    d = 9.0; y = np.zeros(int(d * SR))
    for r in range(4):
        tt = t(1.6); s = np.zeros_like(tt)
        for k in range(24):  # the clapper between two bells
            st = k * 0.05; f = 1180 if k % 2 else 1420; q = tt[tt >= st] - st
            s[len(tt) - len(q):] += (np.sin(2 * np.pi * f * q) + 0.4 * np.sin(2 * np.pi * f * 2.76 * q)) * np.exp(-q * 9)
        i = int(r * 2.1 * SR); y[i:i + len(s)] += s
    out = reverb(filt(y, 300, 3800), 1.0, 0.35, 3000)[:int(d * SR)]
    return out / np.abs(out).max() * 0.35


def fall():
    d = 6.0; tt = t(d)
    thud = np.sin(2 * np.pi * (42 + 60 * np.exp(-tt * 28)) * tt) * np.exp(-tt * 6) + 0.5 * filt(rng.standard_normal(len(tt)), 60, 700) * np.exp(-tt * 12)
    q = np.clip(tt - 1.5, 0, None); bell = np.zeros_like(tt)
    for r, a, k in ((1, 1, 0.7), (2.01, 0.6, 0.9), (2.76, 0.6, 1.2), (4.07, 0.3, 1.8), (5.43, 0.2, 2.6)):
        bell += a * np.sin(2 * np.pi * 620 * r * q) * np.exp(-q * k)
    bell *= tt > 1.5
    out = reverb(np.tanh(thud * 1.5) + bell * 0.20, 2.6, 0.35)[:int(d * SR)]
    out *= np.minimum(1, (d - tt) / 1.0)[:, None]
    return out / np.abs(out).max() * 0.6


def snap():
    d = 1.6; tt = t(d)
    y = filt(rng.standard_normal(len(tt)), 900, 8000) * np.exp(-tt * 90) + 0.6 * np.sin(2 * np.pi * (340 + 500 * np.exp(-tt * 30)) * tt) * np.exp(-tt * 14)
    out = reverb(y, 1.2, 0.3)[:int(d * SR)] * np.minimum(1, (d - tt) / 0.3)[:, None]
    return out / np.abs(out).max() * 0.35


def loop_noise(d, lo, hi, gust, peak):
    n = int(d * SR); tt = t(d); ch = []
    for k in range(2):
        x = filt(rng.standard_normal(n), lo, hi)  # an FFT filter on a whole block is already seamless
        g = 1 + gust * np.sin(2 * np.pi * tt * 2 / d + k * 0.4) * np.sin(2 * np.pi * tt * 3 / d + 1)
        ch.append(x * g)
    y = np.stack(ch, 1)
    return y / np.abs(y).max() * peak


def rain():
    y = loop_noise(12, 500, 7000, 0.1, 0.16); n = len(y)
    for _ in range(500):  # near drops
        i = rng.integers(0, n); s = np.sin(2 * np.pi * rng.uniform(1500, 4200) * t(0.02)) * np.exp(-t(0.02) * 260) * rng.uniform(0.02, 0.10)
        idx = (i + np.arange(len(s))) % n; y[idx, rng.integers(0, 2)] += s
    return y


def room():
    """An empty room: air in the walls, a little mains hum, now and then the building settling."""
    y = loop_noise(20, 60, 420, 0.25, 0.11); tt = t(20)[:, None]
    y += 0.012 * np.sin(2 * np.pi * 50 * tt) + 0.006 * np.sin(2 * np.pi * 100 * tt)
    for at in (6.3, 14.8):
        s = filt(rng.standard_normal(int(0.5 * SR)), 90, 600) * np.exp(-t(0.5) * 14) * 0.10
        i = int(at * SR); y[i:i + len(s)] += s[:, None]
    return y


def clock():
    """A kitchen at night: the same air, and a wall clock."""
    y = loop_noise(20, 60, 420, 0.2, 0.09)
    for k in range(20):
        s = filt(rng.standard_normal(int(0.12 * SR)), 900, 4200) * np.exp(-t(0.12) * 75) * (0.16 if k % 2 else 0.12) + np.sin(2 * np.pi * 420 * t(0.12)) * np.exp(-t(0.12) * 60) * 0.05
        i = int((k + 0.3) * SR); y[i:i + len(s)] += s[:, None]
    return y


def van():
    """The back seat of an old van at night: the engine, the tyres, and the joints in the road."""
    n = 16; tt = t(n)[:, None]; y = loop_noise(n, 80, 1100, 0.15, 0.10)
    wobble = 1 + 0.18 * np.sin(2 * np.pi * tt * 3 / n) + 0.10 * np.sin(2 * np.pi * tt * 7 / n)
    for f, a in ((46, 0.045), (92, 0.040), (138, 0.022), (184, 0.012), (276, 0.005)): y += a * wobble * np.sin(2 * np.pi * f * tt + f)
    for k in range(6):  # front wheels, then the back ones
        for d, g in ((0.0, 0.10), (0.16, 0.08)):
            s = filt(rng.standard_normal(int(0.25 * SR)), 50, 380) * np.exp(-t(0.25) * 26) * g
            i = int((0.9 + k * n / 6 + d) * SR); y[i:i + len(s)] += s[:, None]
    return y


def save(name, y, folder):
    y = np.clip(y, -1, 1); os.makedirs(folder, exist_ok=True)
    with tempfile.NamedTemporaryFile(suffix=".wav") as f:
        with wave.open(f.name, "wb") as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype("<i2").tobytes())
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", f.name, "-c:a", "libvorbis", "-q:a", "4", os.path.join(folder, name + ".ogg")], check=True)
    print(name, round(len(y) / SR, 1), "s")


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else None
    music, audio = out or os.path.join(ROOT, "Music"), out or os.path.join(ROOT, "Audio")
    save("story_kite", kite(), music); save("story_crane", crane(), music)
    save("story_phone", phone(), audio); save("story_fall", fall(), audio); save("story_snap", snap(), audio)
    save("story_wind", loop_noise(16, 120, 900, 0.55, 0.22), audio); save("story_rain", rain(), audio)
    save("story_room", room(), audio); save("story_clock", clock(), audio)
    save("story_van", van(), audio)
