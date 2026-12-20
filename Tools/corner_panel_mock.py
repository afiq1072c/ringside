# Headless mock of the in-match corner panel (Assets/Ringside/Scripts/Presentation/CornerPanel.cs) with the real
# colours, fonts, sizes and texts, drawn over a PixelPreview arena frame. Writes corner_panel.png (sheet: a full HUD
# frame plus three panel states at 1:1) and corner_panel_frame.png (the 1920x1080 frame).
# Usage: dotnet run --project Tools/PixelPreview -- <tmp> tag-only   (writes <tmp>/tier2.png)
#        python3 Tools/corner_panel_mock.py <repo> <tmp>/tier2.png <out dir>
import sys, math
from PIL import Image, ImageDraw, ImageFont
REPO, BG, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
F = REPO + "/Assets/Ringside/Resources/Ringside/Fonts/"
def font(n, s): return ImageFont.truetype(F + n, s)
BEBAS = lambda s: font("BebasNeue-Regular.ttf", s)
OUT_R = lambda s: font("Outfit-Regular.ttf", s)
OUT_S = lambda s: font("Outfit-SemiBold.ttf", s)
OUT_B = lambda s: font("Outfit-Bold.ttf", s)
def c(r, g, b, a=1.0): return (int(r*255), int(g*255), int(b*255), int(a*255))
INK = c(0.06, 0.05, 0.09); GOLD = c(1, 0.82, 0.18); PAPER = c(1, 0.97, 0.92); MUTED = c(0.65, 0.65, 0.72)
DIM = c(0.16, 0.15, 0.21); WHITE = (255, 255, 255, 255)
FIRE = c(0.18, 0.55, 0.30); FIN = c(0.80, 0.22, 0.18); BRACE = c(0.20, 0.42, 0.78); WORK = c(0.85, 0.48, 0.14)
TEAMA = c(0.95, 0.30, 0.25); TEAMB = c(0.25, 0.55, 0.98)
def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(4))

def rbox(d, xy, r, fill, outline=None, w=0):
    d.rounded_rectangle(xy, r, fill=fill, outline=outline, width=w)

def text(d, xy, s, f, fill, anchor="la", stroke=0, sfill=None):
    d.text(xy, s, font=f, fill=fill, anchor=anchor, stroke_width=stroke, stroke_fill=sfill)

def keycap(d, x, y, k, size=24):
    rbox(d, (x, y, x + size, y + size + 2), 5, PAPER, INK, 2)
    d.rectangle((x + 2, y + size - 2, x + size - 2, y + size), fill=INK)
    text(d, (x + size / 2, y + size / 2 - 1), k, OUT_B(15), INK, "mm")

def shout(d, x, y, label, key, col, charges, mx, status, enabled, hot=False, live=0.0, glow=1.0):
    w, h = 208, 54
    bg = col if enabled else lerp(col, DIM, 0.72)
    rbox(d, (x, y, x + w, y + h), 9, bg, INK, 3)
    fg = WHITE if enabled else c(1, 1, 1, 0.6)
    keycap(d, x + 6, y + 9, key)
    text(d, (x + 34, y + 21), label, BEBAS(23), fg, "lm")
    text(d, (x + 34, y + h - 4), status, OUT_S(13), c(1, 1, 1, 0.85) if enabled else c(1, 1, 1, 0.55), "ld")
    for i in range(mx):
        px = x + w - 7 - (mx - i) * 12 + 3
        rbox(d, (px, y + h - 6 - 9, px + 9, y + h - 6), 5, GOLD if i < charges else c(0, 0, 0, 0.35), INK, 2)
    if live > 0:
        d.rectangle((x + 3, y + h - 7, x + w - 3, y + h - 3), fill=c(0, 0, 0, 0.35))
        d.rectangle((x + 3, y + h - 7, x + 3 + (w - 6) * live, y + h - 3), fill=GOLD)
    if hot and enabled:
        a = 0.35 + 0.65 * glow
        rbox(d, (x + 3, y + 3, x + w - 3, y + h - 3), 6, None, c(1, 0.82, 0.18, a), 3)

def panel(img, x0, y_bottom, st):
    d = ImageDraw.Draw(img, "RGBA")
    W, H = 440, 222
    x, y = x0, y_bottom - H
    rbox(d, (x, y, x + W, y + H), 12, c(0.05, 0.04, 0.08, 0.86), INK, 3)
    ix, iy = x + 11, y + 7
    text(d, (ix, iy), "YOUR CORNER", BEBAS(24), GOLD)
    text(d, (x + W - 11, iy + 8), "optional", OUT_R(14), MUTED, "ra")
    gy = iy + 30
    gx2 = ix + 418 - 208
    s = st["shouts"]
    shout(d, ix, gy, *s[0]); shout(d, gx2, gy, *s[1])
    shout(d, ix, gy + 58, *s[2]); shout(d, gx2, gy + 58, *s[3])
    sy = gy + 116 + 4
    # segmented stance toggle
    rbox(d, (ix, sy, ix + 3 * 124 + 4 + 4, sy + 36), 9, INK, INK, 2)
    names = ["AGGRESSIVE", "BALANCED", "DEFENSIVE"]
    for i, n in enumerate(names):
        bx = ix + 2 + i * 126
        on = n == st["stance"]
        en = st.get("stance_enabled", True)
        fill = GOLD if on else DIM
        r = 7
        d.rounded_rectangle((bx, sy + 2, bx + 124, sy + 34), r if i in (0, 2) else 0, fill=fill,
                            corners=(i == 0, i == 2, i == 2, i == 0))
        fg = INK if on else (c(1, 1, 1, 0.8) if en else c(1, 1, 1, 0.4))
        text(d, (bx + 62, sy + 18), n, BEBAS(21), fg, "mm")
    keycap(d, ix + 418 - 26, sy + 5, "T")
    text(d, (ix + 2, sy + 40), st["stance_line"], OUT_R(15), MUTED)
    return y

def bubble(img, x, y_bottom, line, sub):
    d = ImageDraw.Draw(img, "RGBA")
    f1, f2 = BEBAS(34), OUT_S(14)
    w = max(d.textlength(line, font=f1), d.textlength(sub, font=f2)) + 30
    h = 62
    y = y_bottom - h
    rbox(d, (x, y, x + w, y + h), 14, PAPER, INK, 3)
    # tail
    tx, ty = x + 35, y + h
    d.polygon([(tx - 11, ty - 2), (tx + 11, ty - 2), (tx, ty + 12)], fill=PAPER)
    d.line([(tx - 11, ty - 1), (tx, ty + 12), (tx + 11, ty - 1)], fill=INK, width=3)
    text(d, (x + 14, y + 4), line, f1, INK)
    text(d, (x + 14, y + 41), sub, f2, c(0.35, 0.32, 0.40))

def hud(img):
    d = ImageDraw.Draw(img, "RGBA")
    # top bars
    text(d, (24, 12), "KID FLASH", OUT_B(26), WHITE, stroke=2, sfill=INK)
    rbox(d, (24, 44, 544, 66), 6, c(0.1, 0.1, 0.14), INK, 3); d.rectangle((27, 47, 27 + 514 * 0.38, 63), fill=TEAMA)
    text(d, (1896, 12), "THE BRUISER", OUT_B(26), WHITE, "ra", stroke=2, sfill=INK)
    rbox(d, (1376, 44, 1896, 66), 6, c(0.1, 0.1, 0.14), INK, 3); d.rectangle((1893 - 514 * 0.71, 47, 1893, 63), fill=TEAMB)
    rbox(d, (880, 12, 1040, 104), 10, c(0.08, 0.07, 0.12, 0.92), INK, 3)
    text(d, (960, 18), "TIER 2", OUT_B(18), GOLD, "ma"); text(d, (960, 40), "04:12", OUT_B(32), WHITE, "ma")
    text(d, (960, 80), "CROWD", OUT_B(14), MUTED, "ma")
    # speed bar
    rbox(d, (822, 112, 1098, 156), 4, c(0.05, 0.04, 0.08, 0.78), INK, 3)
    for i, (t, hot) in enumerate([("1x", False), ("2x", False), ("3x", True)]):
        bx = 830 + i * 76
        rbox(d, (bx, 118, bx + 66, 150), 10, c(0.85, 0.25, 0.20) if hot else c(0.20, 0.18, 0.28), INK, 3)
        text(d, (bx + 33, 134), t, OUT_B(20), WHITE, "mm")
    rbox(d, (1060 - 30, 118, 1090, 150), 10, c(0.45, 0.18, 0.5), INK, 3); text(d, (1060, 134), "Skip", OUT_B(18), WHITE, "mm")
    # commentary feed
    rbox(d, (460, 1080 - 12 - 140, 1460, 1068), 10, c(0.05, 0.04, 0.08, 0.78), INK, 3)
    lines = ["The Bruiser grinds Kid Flash down with a hold.", "\"Fire up!\" A word from the corner, and Kid Flash is fired up!",
             "Kid Flash fights out of the hold!"]
    for i, l in enumerate(lines):
        text(d, (474, 1080 - 140 + i * 30), l, OUT_R(22), c(1, 1, 1, 0.45 + 0.27 * i))
    # floater under A's bar
    text(d, (30, 74), "+9 MOMENTUM", BEBAS(34), GOLD, stroke=3, sfill=INK)

LIVE = dict(stance="DEFENSIVE", stance_line="Rest holds. Absorbs damage, less offense.  (locked 4)", stance_enabled=False, shouts=[
    ("FIRE UP!", "P", FIRE, 1, 2, "RALLYING", True, True, 0.6),
    ("GO FOR THE FINISH!", "F", FIN, 1, 1, "OPENS IN 0:42", False),
    ("WATCH THE COUNTER!", "C", BRACE, 1, 1, "WHEN THEY BUILD", False),
    ("WORK THE BACK!", "W", WORK, 1, 1, "WHEN ON TOP", False)])
READY = dict(stance="AGGRESSIVE", stance_line="More big moves. Hits harder, leaves openings.", shouts=[
    ("FIRE UP!", "P", FIRE, 0, 2, "USED", False),
    ("GO FOR THE FINISH!", "F", FIN, 1, 1, "READY NOW", True, True),
    ("WATCH THE COUNTER!", "C", BRACE, 1, 1, "THEY'RE BUILDING", True, True, 0.0, 0.4),
    ("WORK THE ARM!", "W", WORK, 0, 1, "USED", False)])
HEAT = dict(stance="BALANCED", stance_line="Let them wrestle their match.", shouts=[
    ("FIRE UP!", "P", FIRE, 2, 2, "+MOMENTUM", True),
    ("GO FOR THE FINISH!", "F", FIN, 1, 1, "OPENS IN 2:10", False),
    ("WATCH THE COUNTER!", "C", BRACE, 1, 1, "WHEN THEY BUILD", False),
    ("WORK THE ARM!", "W", WORK, 0, 1, "ON THE ARM", True, False, 0.55)])

bg = Image.open(BG).convert("RGBA").resize((1920, 1080), Image.NEAREST)
frame = bg.copy()
hud(frame)
top = panel(frame, 16, 1080 - 12, LIVE)
bubble(frame, 28, 1080 - 236 + 0, "FIRE UP! YOU GOT THIS!", "your corner to Kid Flash")
frame.convert("RGB").save(OUT + "/corner_panel_frame.png")

# Sheet: the frame (scaled) on top, three panel states at 1:1 below.
sheet = Image.new("RGBA", (1440, 810 + 300), c(0.07, 0.06, 0.10))
sheet.paste(frame.resize((1440, 810), Image.LANCZOS), (0, 0))
d = ImageDraw.Draw(sheet, "RGBA")
labels = [("HEAT: YOU'RE ON TOP", HEAT), ("WORKED OVER: FIRE UP! LANDED", LIVE), ("THE STRETCH: FINISH READY", READY)]
for i, (lab, st) in enumerate(labels):
    x = 20 + i * 474
    text(d, (x, 822), lab, BEBAS(26), GOLD)
    panel(sheet, x, 810 + 290, st)
sheet.convert("RGB").save(OUT + "/corner_panel.png")
print("ok")
