"""Crop Kling stills, downscale to 480x270 and snap to Ringside's pixel palette.
usage: python3 pixelate.py <raw_dir> <out_dir> <repo_dir> [single.png ...]
With file names, each is one full-frame scene named after the file."""
import glob, os, re, sys
from PIL import Image, ImageFilter

raw, out, repo = sys.argv[1:4]
W, H = 480, 270

# Game palette: every Rgba.Hex(...) used by the pixel painters.
hexes = set()
for f in glob.glob(os.path.join(repo, "Assets/Ringside/Scripts/Animation/**/*.cs"), recursive=True):
    hexes.update(re.findall(r"Hex\(0x([0-9A-Fa-f]{6})\)", open(f, encoding="utf-8").read()))
cols = sorted({tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for h in hexes})
# Add a neutral ramp + flesh tones so faces and smoke don't band badly.
cols += [(v, v, v) for v in range(0, 256, 32)] + [(240, 190, 150), (200, 140, 100), (150, 95, 65)]
cols = list(dict.fromkeys(cols))[:256]
print("palette colours:", len(cols))
pal_img = Image.new("P", (1, 1))
flat = [c for rgb in cols for c in rgb]
pal_img.putpalette(flat + flat[:3] * (256 - len(cols)))

def gutter(profile, lo, hi):
    """index of the darkest line between lo and hi (the panel border)."""
    seg = profile[lo:hi]
    return lo + min(range(len(seg)), key=seg.__getitem__)

def panels(img):
    g = img.convert("L")
    w, h = g.size
    colp = [sum(g.crop((x, 0, x + 1, h)).get_flattened_data()) for x in range(w)]
    rowp = [sum(g.crop((0, y, w, y + 1)).get_flattened_data()) for y in range(h)]
    cx, cy = gutter(colp, int(w * .4), int(w * .6)), gutter(rowp, int(h * .4), int(h * .6))
    m = max(6, w // 200)  # trim border lines
    return [img.crop(b) for b in ((m, m, cx - m, cy - m), (cx + m, m, w - m, cy - m),
                                  (m, cy + m, cx - m, h - m), (cx + m, cy + m, w - m, h - m))]

def fit(img):
    w, h = img.size
    if w / h > W / H:
        nw = int(h * W / H); img = img.crop(((w - nw) // 2, 0, (w + nw) // 2, h))
    else:
        nh = int(w * H / W); img = img.crop((0, (h - nh) // 2, w, (h + nh) // 2))
    return img.resize((W, H), Image.Resampling.BOX)

def pixel(img, name):
    small = fit(img.convert("RGB")).filter(ImageFilter.UnsharpMask(1, 60, 2))
    q = small.quantize(palette=pal_img, dither=Image.Dither.NONE).convert("RGB")
    q.save(os.path.join(out, name + ".png"))
    q.resize((W * 3, H * 3), Image.Resampling.NEAREST).save(os.path.join(out, "preview", name + "_x3.png"))

os.makedirs(os.path.join(out, "preview"), exist_ok=True)
jobs = {f: [os.path.splitext(os.path.basename(f))[0]] for f in sys.argv[4:]} or {
    "title.png": ["title_arena"],
    "grid_story.png": ["train_weights", "train_ropes", "train_sparring", "the_fall"],
    "grid_tiers.png": ["tier0_backyard", "tier1_indie_hall", "tier2_tv_studio", "tier3_stadium"],
    "grid_glory.png": ["intro_entrance", "title_win_raise", "title_win_kneel", "walk_to_curtain"],
}
for src, names in jobs.items():
    p = os.path.join(raw, src)
    if not os.path.exists(p):
        print("missing", src); continue
    img = Image.open(p)
    parts = [img] if len(names) == 1 else panels(img)
    for part, n in zip(parts, names):
        pixel(part, n); print("wrote", n, part.size)
