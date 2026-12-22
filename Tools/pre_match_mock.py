#!/usr/bin/env python3
"""The pre-match screen without Unity: real pictures, texts and odds from `PixelPreview -- <dir> poster`, laid out in HTML
with the measures of FightPosterLayout / TaleOfTheTapeScreen. Usage: pre_match_mock.py <dir> <chromium> [width height]
After `poster film` it also writes <name>.gif with the signature moves playing on the video screen."""
import json, pathlib, re, subprocess, sys
from html import escape

out = pathlib.Path(sys.argv[1]).resolve(); chrome = sys.argv[2]
VW, VH = (int(sys.argv[3]), int(sys.argv[4])) if len(sys.argv) > 4 else (1920, 1080)  # window shape, as in Unity: the stage is scaled to fit
root = pathlib.Path(__file__).resolve().parent.parent / "Assets/Ringside"
fonts = root / "Resources/Ringside/Fonts"
src = (root / "Scripts/Animation/Core/Pixel/FightPosterArt.cs").read_text()
def const(n): return int(re.search(r"\b%s = (\d+)" % n, src.split("class FightPosterLayout")[1]).group(1))
PAPER, INK, YEL, RED, SOFT, A, B = "#fff7eb", "#1a1221", "#ffcc42", "#e63833", "#c2b8cc", "#f24d40", "#408cfa"
TOP = 702; M = const("Margin"); NW = const("NameWidth"); INFO = TOP + 16; ODDS = const("OddsTop"); OH = const("OddsHeight")
PT, PH, PW, PG, BW = (const(n) for n in ("PlanTop", "PlanHeight", "PlanWidth", "PlanGap", "BellWidth"))
SX, SY, SW, SH, CH = 696, 150, 528, 264, 42
RT, RH, TS = const("RowTop"), const("RowHeight"), const("TapeSide")
words = lambda s: re.sub(r"(?<=[a-z])(?=[A-Z])", " ", s)

def t(text, x, y, w, h, size, col, al="left", font="O", outline=0, wrap=False, extra=""):
    j = {"left": "flex-start", "right": "flex-end", "center": "center"}[al]
    o = f"-webkit-text-stroke:{outline*1.4}px {INK};paint-order:stroke fill;" if outline else ""
    inner = f"white-space:{'normal' if wrap else 'nowrap'};{'' if outline or wrap else 'overflow:hidden;text-overflow:ellipsis;'}text-align:{al}"
    return f'<div style="position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;display:flex;align-items:center;justify-content:{j};font:{size}px/1.15 {font};color:{col};{o}{extra}"><span style="max-width:100%;{inner}">{escape(str(text))}</span></div>'

def img(f, x, w): return f'<img src="{f}" style="position:absolute;left:{x}px;top:0;width:{w}px;image-rendering:pixelated">'

def page(n, d, shot, still, png):
    h = []
    h += [f'<img src="{n}_back.png" style="position:absolute;left:-480px;top:-204px;width:2880px;image-rendering:pixelated">', img(f"{n}_a.png", 0, 900), img(f"{n}_b.png", 1020, 900), img(f"{n}_tape.png", 672, 576)]
    h.append(f'<img src="{still}" style="position:absolute;left:{SX}px;top:{SY}px;width:{SW}px;image-rendering:pixelated">')
    if shot >= 0:
        s = d["shots"][shot]; room = max(0, SW - 40 - int(len(s["move"]) * 36 * .42))
        h.append(f'<div style="position:absolute;left:{SX}px;top:{SY+SH}px;width:{SW}px;height:{CH}px;background:{B if s["right"] else A}"></div>')
        h.append(t(s["move"].upper(), SX + 12, SY + SH, SW - 24, CH, 36, PAPER, "left", "D") + t(s["by"], SX + SW - 12 - room, SY + SH, room, CH, 19, PAPER, "right"))
    else: h.append(t("SIGNATURE MOVES", SX + 12, SY + SH, SW - 24, CH, 36, PAPER, "left", "D"))
    y = RT
    for lab, a, b in d["rows"]:
        h.append(t(lab, 876, y, 168, RH, 28, INK, "center", "D"))
        for v, o, x, al, col in ((a, b, 864 - TS, "right", A), (b, a, 1056, "left", B)):
            h.append(t(v, x, y - 1, TS, 38, 42 if v > o else 34, YEL if v > o else PAPER if v == o else SOFT, al, "D"))
            h.append(f'<div style="position:absolute;left:{x}px;top:{y+36}px;width:{TS}px;height:6px;background:#fff3;display:flex;justify-content:{"flex-end" if al=="right" else "flex-start"}"><i style="width:{v}%;background:{col}"></i></div>')
        y += RH
    h.append(f'<div style="position:absolute;left:-480px;top:{TOP}px;width:2880px;height:{1620-204-TOP}px;box-sizing:border-box;background:#140e1c;border-top:6px solid {PAPER}"></div>')
    h.append(t(d["head"], 160, 6, 1600, 78, 76, YEL, "center", "D", 5, extra="letter-spacing:3px;"))
    h.append(t(d["place"], 460, 82, 1000, 30, 23, PAPER, "center", outline=2))
    h.append(t(((d["moment"] + ". " if d["moment"] else "") + d["rules"]).strip(), 460, 110, 1000, 28, 21, YEL, "center", outline=2))
    for side, x, al in (("A", M, "left"), ("B", 1920 - M - NW, "right")):
        ls, s = d["name" + side], d["size" + side]; hh = round(s * .92); y = TOP - 8 - hh * len(ls)
        for l in ls: h.append(t(l, x, y, NW, hh, s, PAPER, al, "D", 7)); y += hh
        team = d[side.lower()]
        who = " and ".join(words(w["type"]) for w in team) + (f' from {team[0]["town"]}' if len(team) == 1 else "")
        mv = "Finishers: " + ", ".join(w["finisher"] for w in team) if len(team) > 1 else f'Finisher: {team[0]["finisher"]}.  Signature: {team[0]["signature"]}'
        tr = [words(q) for w in team for q in w["traits"]]
        h += [t(who, x, INFO, NW, 30, 23, PAPER, al), t(mv, x, INFO + 30, NW, 28, 20, SOFT, al), t(("Trait: " if len(tr) == 1 else "Traits: ") + ", ".join(tr), x, INFO + 58, NW, 28, 20, SOFT, al)]
    h += [t(d["between"], 700, INFO - 4, 520, 52, 20, PAPER, "center", wrap=True), t(f'The hype adds {d["hype"]:.1f} stars (2.0 at most)', 700, INFO + 48, 520, 26, 20, YEL, "center"), t("Chance to win, from 200 simulated matches", 700, ODDS - 28, 520, 26, 18, SOFT, "center")]
    pa = round(d["odds"] * 100); W = 1920 - 2 * M
    h.append(f'<div style="position:absolute;left:{M}px;top:{ODDS}px;width:{W}px;height:{OH}px;background:{B}"><div style="height:100%;width:{pa}%;box-sizing:border-box;background:{A};border-right:6px solid {PAPER}"></div></div>')
    h += [t(f"{pa}%", M + 16, ODDS, 200, OH, 42, PAPER, "left", "D", 4), t(f"{100-pa}%", 1920 - M - 216, ODDS, 200, OH, 42, PAPER, "right", "D", 4)]
    h.append(t("Your corner says: " + d["scouting"].replace("SCOUTING: ", ""), M, PT - 38, 1430, 32, 23, YEL))
    for i, p in enumerate(d["plans"]):
        on = p["on"]
        h.append(f'<div style="position:absolute;box-sizing:border-box;left:{M+i*(PW+PG)}px;top:{PT}px;width:{PW}px;height:{PH}px;border-radius:10px;border:3px solid {PAPER if on else "#75698a"};border-bottom-width:5px;background:{YEL if on else "#2e253d"}">' + t(p["name"].upper(), 14, 6, 250, 32, 30, INK if on else PAPER, font="D") + t(p["text"], 14, 40, PW - 34, 62, 17, INK if on else SOFT, wrap=True, extra="align-items:flex-start;") + "</div>")
    h.append(f'<div style="position:absolute;box-sizing:border-box;left:{1920-M-BW}px;top:{PT}px;width:{BW}px;height:{PH}px;border-radius:10px;border:4px solid {PAPER};border-bottom-width:6px;background:{RED}">' + t("RING THE BELL", 0, 0, BW - 8, PH - 10, 55, PAPER, "center", "D") + "</div>")
    css = f"@font-face{{font-family:D;src:url('{fonts}/Jersey10-Regular.ttf')}}@font-face{{font-family:O;src:url('{fonts}/Outfit-SemiBold.ttf')}}body{{margin:0;width:{VW}px;height:{VH}px;overflow:hidden;position:relative;background:#140e1c}}#stage{{position:absolute;left:{(VW-1920)/2}px;top:{(VH-1080)/2}px;width:1920px;height:1080px;transform:scale({min(VW/1920, VH/1080)})}}"
    (out / (n + ".html")).write_text(f"<meta charset=utf-8><style>{css}</style><div id=stage>" + "".join(h) + "</div>")
    subprocess.run([chrome, "--headless", "--no-sandbox", "--hide-scrollbars", "--allow-file-access-from-files", f"--window-size={VW},{VH}", f"--screenshot={png}", f"file://{out}/{n}.html"], check=True, stderr=subprocess.DEVNULL)

def film(n, d):
    """The whole reel over one screenshot per caption, at half size."""
    from PIL import Image
    base = {}
    for s in sorted(set(d["reel"])):
        page(n, d, s, f"{n}_reel/f{d['reel'].index(s):04d}.png", out / f"{n}_base{s}.png")
        base[s] = Image.open(out / f"{n}_base{s}.png").convert("RGB")
    ff = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "1920x1080", "-r", "20", "-i", "-",
        "-vf", "scale=960:-1:flags=area,split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle", str(out / (n + ".gif"))], stdin=subprocess.PIPE)
    for i, s in enumerate(d["reel"]):
        f = base[s].copy(); f.paste(Image.open(out / f"{n}_reel/f{i:04d}.png").convert("RGB"), (SX, SY)); ff.stdin.write(f.tobytes())
    ff.stdin.close(); ff.wait()

for f in sorted(out.glob("*_back.png")):
    n = f.name[:-9]; d = json.loads((out / (n + ".json")).read_text()); last = len(d["reel"]) - 1
    if len(set(d["reel"])) > 2: film(n, d)
    else: page(n, d, d["reel"][last], f"{n}_reel/f{last:04d}.png", out / f"{n}_mock.png")
