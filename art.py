"""Draws the mod's pictures:  python -I art.py Resources/Ui preview.png

Every picture has the pixel size of the game picture it replaces, so the game's own stretching
borders keep working on it.
"""
import math
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter

out, preview = sys.argv[1], sys.argv[2]
K = 4  # supersampling

def rgb(h, a=255):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)

def squircle(size, box, radius, steps=24):
    """A mask with superellipse corners (exponent 4), softer than a quarter circle."""
    x0, y0, x1, y1 = box
    r = max(0, min(radius, (x1 - x0) / 2, (y1 - y0) / 2))
    pts = []
    for cx, cy, sx, sy, flip in ((x1 - r, y0 + r, 1, -1, True), (x1 - r, y1 - r, 1, 1, False),
                                 (x0 + r, y1 - r, -1, 1, True), (x0 + r, y0 + r, -1, -1, False)):
        for i in range(steps + 1):
            # stepping by angle keeps the points evenly spread round the corner
            a = (1 - i / steps if flip else i / steps) * math.pi / 2
            u, t = math.cos(a) ** 0.5 if a < math.pi / 2 else 0, math.sin(a) ** 0.5
            pts.append((cx + sx * r * u, cy + sy * r * t))
    mask = Image.new('L', size, 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    return mask

def gradient(size, stops):
    """Top to bottom only: sideways shading would smear when a sliced picture stretches."""
    w, h = size
    column = Image.new('RGBA', (1, h))
    for y in range(h):
        t = y / max(1, h - 1)
        for (p0, c0), (p1, c1) in zip(stops, stops[1:]):
            if p0 <= t <= p1:
                f = (t - p0) / max(1e-6, p1 - p0)
                column.putpixel((0, y), tuple(int(a + (b - a) * f) for a, b in zip(rgb(c0), rgb(c1))))
                break
    return column.resize((w, h))

GOLD = [(0, 'efd36a'), (0.45, 'b8901f'), (0.8, '8a6a12'), (1, '5e4408')]

def weave(size, step):
    """Fine diagonal cross-hatching laid over the gold."""
    img = Image.new('RGBA', size)
    d = ImageDraw.Draw(img)
    w, h = size
    for x in range(-h, w + h, step):
        d.line([(x, 0), (x + h, h)], fill=(255, 240, 170, 70), width=max(1, step // 4))
        d.line([(x, 0), (x - h, h)], fill=(60, 40, 0, 80), width=max(1, step // 4))
    return img

def framed(w, h, radius, face, rim, woven=False, rim_width=7, hollow=False, inset=0):
    """Dark outline, gold (or other) rim, dark inner line, graded face."""
    W, H = w * K, h * K
    img = Image.new('RGBA', (W, H))

    def layer(depth, fill):
        d = (inset + depth) * K
        mask = squircle((W, H), (d, d, W - 1 - d, H - 1 - d), (radius - depth) * K)
        img.paste(fill, (0, 0), mask)
        return mask

    layer(0, gradient((W, H), [(0, '05070b'), (1, '05070b')]))
    edge = gradient((W, H), rim)
    if woven:
        edge.alpha_composite(weave((W, H), 6 * K))
    layer(2, edge)
    layer(2 + rim_width, gradient((W, H), [(0, '0a0d13'), (1, '0a0d13')]))
    depth = 4 + rim_width
    if hollow:
        d = (inset + depth) * K
        hole = squircle((W, H), (d, d, W - 1 - d, H - 1 - d), (radius - depth) * K)
        img.putalpha(ImageChops.subtract(img.getchannel('A'), hole))
    else:
        layer(depth, gradient((W, H), face))
    return img

def save(img, name, w, h):
    img.resize((w, h), Image.LANCZOS).save(f'{out}/{name}.png')
    names.append(name)

names = []

BLACK = [(0, '1c2029'), (1, '07080b')]

def glow(img, colour, alpha, edge=20):
    """Colour rising from the bottom of the black face, so green still reads as go."""
    w, h = img.size
    light = Image.new('RGBA', img.size)
    ImageDraw.Draw(light).ellipse((w * 0.02, h * 0.45, w * 0.98, h * 1.45), fill=rgb(colour, alpha))
    light = light.filter(ImageFilter.GaussianBlur(h * 0.12))
    face = squircle(img.size, (edge * K, edge * K, w - edge * K, h - edge * K), 34 * K)
    light.putalpha(ImageChops.multiply(light.getchannel('A'), face))
    img.alpha_composite(light)

# sliced panels, same pixels as the game's
save(framed(90, 90, 34, BLACK, GOLD, rim_width=4), 'UiPanel', 90, 90)
save(framed(512, 512, 64, BLACK, GOLD, rim_width=10), 'UiPanelMain', 512, 512)
save(framed(88, 88, 34, BLACK, GOLD, rim_width=6, hollow=True), 'UiFrameThin', 88, 88)
save(framed(256, 226, 60, BLACK, GOLD, rim_width=7, inset=12), 'UiBanner', 256, 226)

# large panels, recessed boxes, highlighted boxes, the screen heading and square buttons
save(framed(256, 256, 46, BLACK, GOLD, rim_width=7), 'UiPanelBig', 256, 256)
DIM = [(0, '8a6a12'), (1, '4a3606')]
save(framed(256, 256, 44, [(0, '05060a'), (1, '12151c')], DIM, rim_width=3), 'UiInset', 256, 256)
chosen = framed(256, 256, 46, BLACK, GOLD, woven=True, rim_width=12)
glow(chosen, 'd8a520', 170)
save(chosen, 'UiSelected', 256, 256)
save(framed(346, 346, 60, BLACK, GOLD, rim_width=8, inset=12), 'UiHeading', 346, 346)
save(framed(128, 128, 46, BLACK, GOLD, woven=True, rim_width=7, inset=3), 'UiBtnSquare', 128, 128)

# buttons: black with a gold weave rim and their colour glowing from below
def button(name, colour):
    img = framed(562, 200, 62, BLACK, GOLD, woven=True, rim_width=13, inset=4)
    glow(img, colour, 210)
    save(img, name, 562, 200)

button('UiBtnGo', '4fae22')
button('UiBtnStop', 'c8321f')
button('UiBtnWarn', 'd8940c')

# tower cards: black and gold, the category only a glow behind the monkey's feet
def card(name, colour):
    img = framed(312, 368, 48, BLACK, GOLD, woven=True, rim_width=9, inset=3)
    glow(img, colour, 150)
    save(img, name, 312, 368)

card('UiCardPrimary', '2f8fe0')
card('UiCardMilitary', '4f9a34')
card('UiCardMagic', '8a4fd0')
card('UiCardSupport', 'c8861c')

# finer work for upgrades, paragons and bosses. Everything ornamental sits within `reach` of a
# corner, inside the stretching border, so it keeps its shape on a panel of any size.
VIOLET = ['f0d8ff', '9a4fe0', '4a1a80']
CRIMSON = ['ffd0c8', 'd8341f', '6e0f08']
AMBER = ['fff2b8', 'e0a514', '6e4a04']

def diamond(d, cx, cy, r, colours):
    """A cut gem in a gold setting."""
    cx, cy, r = cx * K, cy * K, r * K
    def shape(s):
        return [(cx, cy - s), (cx + s, cy), (cx, cy + s), (cx - s, cy)]
    d.polygon(shape(r * 1.5), fill=rgb('05070b'))
    d.polygon(shape(r * 1.3), fill=rgb('e8c65a'))
    d.polygon(shape(r * 0.95), fill=rgb(colours[1]))
    d.polygon([(cx, cy - r * 0.95), (cx - r * 0.95, cy), (cx, cy)], fill=rgb(colours[0]))
    d.polygon([(cx, cy + r * 0.95), (cx + r * 0.95, cy), (cx, cy)], fill=rgb(colours[2]))

def filigree(img, depth, reach, gem):
    """A second fine line round the face, corner brackets with studs, and a gem in each corner."""
    W, H = img.size
    w, h = W // K, H // K

    def line(inset, width, alpha):
        def mask(i):
            return squircle((W, H), (i * K, i * K, W - 1 - i * K, H - 1 - i * K), (reach * 0.55) * K)
        ring = ImageChops.subtract(mask(inset), mask(inset + width))
        layer = Image.new('RGBA', (W, H), rgb('d8b24a', alpha))
        layer.putalpha(ring.point(lambda v: v * alpha // 255))
        img.alpha_composite(layer)

    line(depth + 5, 2, 200)
    line(depth + 10, 1, 110)
    d = ImageDraw.Draw(img)
    a, b = depth + 15, reach - 4
    for fx, fy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        def at(x, y):
            return ((x if fx > 0 else w - x) * K, (y if fy > 0 else h - y) * K)
        for off, tone, width in ((0, 'efd36a', 3), (6, '8a6a12', 2)):
            d.line([at(a + off, b), at(a + off, a + off + 8), at(a + off + 8, a + off), at(b, a + off)],
                   fill=rgb(tone), width=width * K, joint='curve')
        for x, y in ((a + 1, b + 1), (b + 1, a + 1)):
            px, py = at(x, y)
            d.ellipse((px - 3 * K, py - 3 * K, px + 3 * K, py + 3 * K), fill=rgb('efd36a'))
        px, py = at(depth + 6, depth + 6)
        diamond(d, px / K, py / K, reach * 0.11, gem)

def rays(img, colour, alpha, count=24):
    """A sunburst behind the monkey."""
    W, H = img.size
    light = Image.new('RGBA', img.size)
    d = ImageDraw.Draw(light)
    cx, cy, far = W / 2, H * 0.55, max(W, H)
    for i in range(count):
        a, s = i * 2 * math.pi / count, math.pi / count * 0.45
        d.polygon([(cx, cy), (cx + far * math.cos(a - s), cy + far * math.sin(a - s)),
                   (cx + far * math.cos(a + s), cy + far * math.sin(a + s))], fill=rgb(colour, alpha))
    face = squircle(img.size, (W * 0.09, H * 0.09, W * 0.91, H * 0.91), W * 0.1)
    light.putalpha(ImageChops.multiply(light.getchannel('A'), face))
    img.alpha_composite(light)

def ornate(name, w, h, radius, reach, gem, rim=9, hollow=False, inset=0, glowing=None, burst=None, crest=False):
    img = framed(w, h, radius, BLACK, GOLD, woven=True, rim_width=rim, hollow=hollow, inset=inset)
    if burst:
        rays(img, burst, 46)
    if glowing:
        glow(img, glowing, 140, inset + 4 + rim)
    if not hollow:
        filigree(img, inset + 4 + rim, reach, gem)
    else:
        d = ImageDraw.Draw(img)
        for x in (inset + 9, w - inset - 9):
            for y in (inset + 9, h - inset - 9):
                diamond(d, x, y, 6, gem)
    if crest:
        d = ImageDraw.Draw(img)
        diamond(d, w / 2, inset + 4 + rim / 2, w * 0.035, gem)
        diamond(d, w / 2, h - inset - 4 - rim / 2, w * 0.022, gem)
    save(img, name, w, h)

ornate('UiOrnate', 256, 256, 46, 64, AMBER, rim=8)
ornate('UiBossPanel', 256, 256, 40, 64, CRIMSON, rim=10)
ornate('UiBossFrame', 128, 128, 34, 42, CRIMSON, rim=9, hollow=True)
ornate('UiUpgradeParagon', 400, 400, 70, 96, VIOLET, rim=13, inset=14, glowing='8a3fe0', burst='b070ff', crest=True)
ornate('UiUpgradeSkill', 400, 400, 45, 45, VIOLET, rim=5, inset=6, glowing='8a3fe0')
ornate('UiUpgradeTier5', 400, 400, 70, 96, CRIMSON, rim=13, inset=14, glowing='d8a520', burst='efd36a', crest=True)
ornate('UiUpgradeGrey', 400, 400, 70, 96, ['f0f0f0', '8a8f99', '3a3f48'], rim=11, inset=14)
ornate('UiCardParagon', 822, 976, 130, 180, VIOLET, rim=24, inset=8, glowing='8a3fe0', burst='b070ff', crest=True)
img = framed(564, 200, 62, BLACK, GOLD, woven=True, rim_width=13, inset=4)
glow(img, '8a3fe0', 220)
d = ImageDraw.Draw(img)
for x in (38, 526):
    diamond(d, x, 100, 15, VIOLET)
save(img, 'UiBtnParagon', 564, 200)

sheet = Image.new('RGBA', (1600, 1500), rgb('2e6c8c'))
x = y = 20
row = 0
for name in names:
    pic = Image.open(f'{out}/{name}.png')
    pic.thumbnail((360, 360))
    if x + pic.width > 1580:
        x, y, row = 20, y + row + 20, 0
    sheet.alpha_composite(pic, (x, y))
    x += pic.width + 20
    row = max(row, pic.height)
sheet.crop((0, 0, 1600, y + row + 20)).save(preview)
