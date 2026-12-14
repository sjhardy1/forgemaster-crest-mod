"""Draws the mod's placeholder art into Assets/ (needs Pillow).

The PNGs are embedded in the DLL at build time, so custom art can simply
overwrite them: keep the file names, and keep the aspect ratio of the masks.
"""
import os

from PIL import Image, ImageChops, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets")
SS = 4  # supersampling


def bezier(p0, p1, p2, p3, n=24):
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        yield tuple(u**3 * a + 3 * u * u * t * b + 3 * u * t * t * c + t**3 * d
                    for a, b, c, d in zip(p0, p1, p2, p3))


def path(start, *segments):
    pts, cur = [start], start
    for c1, c2, end in segments:
        pts += list(bezier(cur, c1, c2, end))[1:]
        cur = end
    return pts


def mirror(half):
    return half + [(-x, y) for x, y in reversed(half)]


class Canvas:
    """Drawing surface in world units, y up, origin at the centre."""

    def __init__(self, w, h, ppu):
        self.ppu, self.size = ppu * SS, (round(w * ppu) * SS, round(h * ppu) * SS)

    def px(self, pts):
        w, h = self.size
        return [(w / 2 + x * self.ppu, h / 2 - y * self.ppu) for x, y in pts]

    def fill(self, pts):
        m = Image.new("L", self.size)
        ImageDraw.Draw(m).polygon(self.px(pts), fill=255)
        return m

    def stroke(self, pts, width, closed=False):
        m = Image.new("L", self.size)
        p = self.px(pts + pts[:1] if closed else pts)
        r = width * self.ppu / 2
        d = ImageDraw.Draw(m)
        d.line(p, fill=255, width=max(1, round(r * 2)), joint="curve")
        for x, y in (p[0], p[-1]):
            d.ellipse((x - r, y - r, x + r, y + r), fill=255)
        return m

    def disc(self, x, y, rx, ry=None):
        ry = ry or rx
        m = Image.new("L", self.size)
        (cx, cy), = self.px([(x, y)])
        ImageDraw.Draw(m).ellipse((cx - rx * self.ppu, cy - ry * self.ppu,
                                   cx + rx * self.ppu, cy + ry * self.ppu), fill=255)
        return m

    def down(self, im):
        return im.resize((self.size[0] // SS, self.size[1] // SS), Image.LANCZOS)


def white(mask):
    im = Image.new("RGBA", mask.size, (255, 255, 255, 0))
    im.putalpha(mask)
    return im


def union(*masks):
    out = masks[0]
    for m in masks[1:]:
        out = ImageChops.lighter(out, m)
    return out


def scale(mask, k):
    return mask.point(lambda v: round(v * k))


# --- Crest emblem: cleaned up from the concept art --------------------------

CONCEPT = "crest_example.png"
CONCEPT_PPU = 126  # pixels of concept art per unit in the game
SKILL_Y = -0.8     # height of the big circle, which holds the skill slot

# Pixel positions in the concept art: the centre of the big circle in the silhouette (on the
# left) and in the outline without icons (on the right).
FILL_CIRCLE = (624, 876)
LINE_CIRCLE = (2293, 887)

# Slot markers to erase from the outline, relative to the big circle.
MARKERS = [(0, -422), (-197, -162), (201, -166), (-154, 153), (158, 154), (0, 245)]


def concept(circle, threshold, level):
    """Cuts one drawing out, as a 6x7 unit mask with the crest's origin in the middle."""
    im = Image.open(f"{OUT}/{CONCEPT}").convert("L")
    w, h = 6 * CONCEPT_PPU, 7 * CONCEPT_PPU
    left, top = round(circle[0] - w / 2), round(circle[1] - h / 2 + SKILL_Y * CONCEPT_PPU)
    mask = im.crop((left, top, left + w, top + h))
    # Removes compression noise from the background.
    mask = mask.point(lambda v: max(0, min(255, round((v - threshold) * 255 / (level - threshold)))))
    # The neighbouring drawing.
    centre = (circle[0] - left, circle[1] - top)
    ImageDraw.Draw(mask).rectangle((0, 0, centre[0] - 305, h), fill=0)
    ImageDraw.Draw(mask).rectangle((centre[0] + 305, 0, w, h), fill=0)
    return mask, centre


def erase(mask, centre, radius):
    x, y = centre
    ImageDraw.Draw(mask).ellipse((x - radius, y - radius, x + radius, y + radius), fill=0)


def at_ppu(mask, ppu, width=6, height=7):
    """Resizes a 6x7 unit mask, optionally adding a margin around it."""
    out = Image.new("L", (round(width * ppu), round(height * ppu)))
    small = mask.resize((round(6 * ppu), round(7 * ppu)), Image.LANCZOS)
    out.paste(small, ((out.width - small.width) // 2, (out.height - small.height) // 2))
    return out


def crest():
    line, (cx, cy) = concept(LINE_CIRCLE, 40, 250)
    erase(line, (cx, cy), 85)
    for x, y in MARKERS:
        erase(line, (cx + x, cy + y), 27)
    white(at_ppu(line, 100)).save(f"{OUT}/crest_line.png")

    fill, centre = concept(FILL_CIRCLE, 30, 112)
    erase(fill, centre, 85)
    for x, y in MARKERS:
        erase(fill, (centre[0] + x, centre[1] + y), 38)
    white(at_ppu(fill, 42)).save(f"{OUT}/crest_fill.png")

    ppu = 32
    solid = at_ppu(fill, ppu, 7.6, 8.6)
    halo = scale(solid.filter(ImageFilter.GaussianBlur(0.3 * ppu)), 0.8)
    white(union(solid, halo)).save(f"{OUT}/crest_glow.png")


# --- HUD masks: steel shields with a mask's eyes ----------------------------

SHIELD = mirror(path((0, 0.70),
                     ((0.18, 0.64), (0.34, 0.60), (0.50, 0.66)),
                     ((0.58, 0.25), (0.55, -0.30), (0, -0.74))))[:-1]


def gradient(size, stops):
    col = Image.new("RGB", (1, size[1]))
    for y in range(size[1]):
        t = y / (size[1] - 1)
        for (a, ca), (b, cb) in zip(stops, stops[1:]):
            if a <= t <= b:
                k = (t - a) / (b - a)
                col.putpixel((0, y), tuple(round(p + (q - p) * k) for p, q in zip(ca, cb)))
                break
    return col.resize(size)


def mask_shield(full, name):
    c = Canvas(1.3, 1.7, 128)
    outer = c.fill(SHIELD)
    inner = c.fill([(x * 0.89, y * 0.89) for x, y in SHIELD])
    plate = c.fill([(x * 0.72, y * 0.72 - 0.005) for x, y in SHIELD])
    right = Image.new("L", c.size)
    ImageDraw.Draw(right).rectangle((c.size[0] // 2, 0, *c.size), fill=255)
    im = Image.new("RGBA", c.size, (0, 0, 0, 0))
    ink = (10, 11, 18)
    im.paste(Image.new("RGB", c.size, ink), (0, 0), outer)
    if full:
        rim = gradient(c.size, [(0, (236, 242, 250)), (.45, (150, 162, 182)), (1, (74, 82, 104))])
        face = gradient(c.size, [(0, (128, 140, 162)), (.38, (214, 222, 234)), (.46, (246, 250, 255)),
                                 (.54, (170, 181, 201)), (1, (92, 101, 124))])
        im.paste(rim, (0, 0), inner)
        im.paste(Image.new("RGB", c.size, (44, 49, 66)), (0, 0),
                 c.fill([(x * 0.76, y * 0.76 - 0.005) for x, y in SHIELD]))
        im.paste(face, (0, 0), plate)
        im.paste(Image.new("RGB", c.size, (30, 35, 55)), (0, 0), scale(ImageChops.multiply(plate, right), 0.28))
        for s in (1, -1):
            im.paste(Image.new("RGB", c.size, ink), (0, 0), c.disc(s * 0.175, 0.0, 0.085, 0.15))
            im.paste(Image.new("RGB", c.size, (250, 252, 255)), (0, 0), c.disc(s * 0.40, 0.50, 0.03))
    else:
        im.paste(Image.new("RGB", c.size, (70, 77, 96)), (0, 0), inner)
        im.paste(Image.new("RGB", c.size, (20, 22, 32)), (0, 0),
                 c.fill([(x * 0.80, y * 0.80 - 0.005) for x, y in SHIELD]))
    c.down(im).save(f"{OUT}/{name}.png")


# --- Soft flame lick used by the particles ----------------------------------

def flame():
    c = Canvas(1, 1, 64)
    lick = mirror(path((0, 0.42), ((0.06, 0.2), (0.27, 0.05), (0.25, -0.15)),
                       ((0.23, -0.34), (0.1, -0.38), (0, -0.38))))
    m = union(c.fill(lick).filter(ImageFilter.GaussianBlur(0.045 * c.ppu)),
              scale(c.fill(lick).filter(ImageFilter.GaussianBlur(0.11 * c.ppu)), 0.7))
    c.down(white(m)).save(f"{OUT}/flame.png")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    crest()
    mask_shield(True, "mask_shield")
    mask_shield(False, "mask_shield_empty")
    flame()
