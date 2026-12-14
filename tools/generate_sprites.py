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
        for x, y in p:  # round joints as well as ends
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


# --- HUD masks: bells, drawn like the game's own masks -----------------------
# Those are just as slim and tall, with low eyes, a flat light left side, and a flat dark panel
# on the right that leaves a thin light edge.

DOME = mirror(path((0, 0.53),
                   ((0.10, 0.52), (0.22, 0.40), (0.30, 0.20)),
                   ((0.36, 0.05), (0.385, -0.10), (0.375, -0.24)),
                   ((0.37, -0.32), (0.36, -0.38), (0.35, -0.43)),
                   ((0.24, -0.49), (0.12, -0.51), (0, -0.51))))
LIP = mirror(path((0, -0.49),
                  ((0.13, -0.49), (0.25, -0.47), (0.355, -0.41)),
                  ((0.37, -0.46), (0.39, -0.50), (0.425, -0.545)),
                  ((0.30, -0.61), (0.15, -0.635), (0, -0.635))))
# Widest at the outer top, with a corner at the inner bottom.
EYE = path((0.10, -0.355),
           ((0.075, -0.25), (0.10, -0.12), (0.175, -0.105)),
           ((0.245, -0.09), (0.305, -0.13), (0.295, -0.20)),
           ((0.285, -0.28), (0.20, -0.345), (0.115, -0.365)),
           ((0.105, -0.367), (0.102, -0.362), (0.10, -0.355)))
RING_Y, RING, RING_HOLE = 0.645, 0.115, 0.055
LINE = 0.04  # thickness of the outline outside of each shape

# Light side, dark side, and glimmer for the bells that have one.
COPPER = ((164, 103, 74), (112, 66, 49), (218, 152, 114))
GOLD = ((232, 186, 98), (182, 127, 54), (255, 229, 160))
LIFEBLOOD = ((98, 187, 214), (55, 136, 184))
IRON = ((158, 160, 168), (104, 105, 114), (214, 216, 224))
MISSING = ((49, 31, 31), (70, 36, 47))
INK, NAVY = (5, 4, 6), (25, 62, 106)


def mask_bell(name, body=COPPER, trim=COPPER, ring=IRON, ink=INK, eyes=True, glimmer=0):
    """glimmer: 1-4 for the frames of a light that passes over the bell from left to right, like the
    one on the game's own masks: left rim, left side, inner part of the dark side, right rim."""
    c = Canvas(1.3, 1.7, 128)
    im = Image.new("RGBA", c.size, (0, 0, 0, 0))
    right = Image.new("L", c.size)
    ImageDraw.Draw(right).rectangle((c.size[0] // 2, 0, *c.size), fill=255)

    def paint(colour, mask):
        im.paste(Image.new("RGB", c.size, colour), (0, 0), mask)

    def between(left, right, blur=0.0):
        m = Image.new("L", c.size)
        ImageDraw.Draw(m).rectangle(((left + 0.65) * c.ppu, 0, (right + 0.65) * c.ppu, c.size[1]), fill=255)
        return m.filter(ImageFilter.GaussianBlur(blur * c.ppu)) if blur else m

    def lit(inside, rim):
        if glimmer == 2:
            return between(-1, 0.015, 0.015)
        if glimmer == 3:
            return between(-0.02, 0.12, 0.015)
        if rim is None:  # too thin for an inner edge, so light the tip
            return between(-1, -0.3) if glimmer == 1 else between(0.3, 1)
        within = inside.filter(ImageFilter.MinFilter(2 * round(rim * c.ppu) + 1))
        return ImageChops.multiply(ImageChops.invert(within), between(-1, 0) if glimmer == 1 else between(0, 1))

    def part(inside, outline, colours, edge, rim=0.06):
        light, dark = colours[:2]
        paint(ink, union(inside, outline))
        paint(light, inside)
        panel = inside.filter(ImageFilter.MinFilter(2 * round(edge * c.ppu) + 1)) if edge else inside
        paint(dark, ImageChops.multiply(panel, right))
        if glimmer:
            paint(colours[2], ImageChops.multiply(inside, lit(inside, rim)))

    def outline(shape):
        return c.stroke(shape, LINE * 2, closed=True)

    hole = c.disc(0, RING_Y, RING_HOLE)
    part(ImageChops.subtract(c.disc(0, RING_Y, RING), hole), c.disc(0, RING_Y, RING + LINE), ring, 0)
    im.putalpha(ImageChops.subtract(im.getchannel("A"), c.disc(0, RING_Y, RING_HOLE - 0.03)))
    part(c.fill(LIP), outline(LIP), trim, 0, rim=None)
    part(c.fill(DOME), outline(DOME), body, 0.03)
    if eyes:
        for side in (1, -1):
            paint(ink, c.fill([(x * side, y) for x, y in EYE]))
    c.down(im).save(f"{OUT}/{name}.png")


def mask_bells():
    for frame in range(5):
        suffix = f"_glimmer{frame}" if frame else ""
        mask_bell("mask_bell" + suffix, glimmer=frame)
        mask_bell("mask_bell_gold" + suffix, body=GOLD, trim=GOLD, glimmer=frame)
    mask_bell("mask_bell_blue", body=LIFEBLOOD, trim=LIFEBLOOD, ink=NAVY)
    mask_bell("mask_bell_blue_gold", body=LIFEBLOOD, trim=GOLD, ring=GOLD, ink=NAVY)
    mask_bell("mask_bell_empty", body=MISSING, trim=MISSING, ring=MISSING, eyes=False)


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
    mask_bells()
    flame()
