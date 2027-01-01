#!/usr/bin/env python3
"""Render previews and opening-card lettering exports from the generated TTF."""
import os
from PIL import Image, ImageDraw, ImageFont, features
from fontTools.ttLib import TTFont

HERE = os.path.dirname(os.path.abspath(__file__))
TTF = os.path.join(HERE, 'ClankerPaladinDisplay-Regular.ttf')
PREV = os.path.join(HERE, 'previews')
EXP = os.path.join(HERE, 'export')
os.makedirs(PREV, exist_ok=True); os.makedirs(EXP, exist_ok=True)

L1 = "The shadow of evil grows."
L2 = "Root out the dark priests and break them."
UPM = 1000
CAP = 700

_font = TTFont(TTF)
_cmap = _font.getBestCmap()
_hmtx = _font['hmtx']
_kern = {}
if 'kern' in _font:
    for t in _font['kern'].kernTables:
        _kern.update(t.kernTable)
_gname = {chr(k): v for k, v in _cmap.items()}

def kern(a, b):
    return _kern.get((_gname.get(a), _gname.get(b)), 0)

def text_width(text, size, tracking):
    s = size / UPM
    w = 0
    for i, ch in enumerate(text):
        w += _hmtx[_gname[ch]][0] * s
        if i < len(text) - 1:
            w += tracking + kern(ch, text[i + 1]) * s
    return w

def draw_tracked(draw, xy, text, font, size, tracking, fill):
    s = size / UPM
    x, y = xy
    for i, ch in enumerate(text):
        draw.text((x, y), ch, font=font, fill=fill, anchor='ls')
        x += _hmtx[_gname[ch]][0] * s
        if i < len(text) - 1:
            x += tracking + kern(ch, text[i + 1]) * s
    return x

def opening_card():
    W, H = 1920, 1080
    img = Image.new('RGB', (W, H), (0, 0, 0))
    d = ImageDraw.Draw(img)
    size = 92
    font = ImageFont.truetype(TTF, size)
    tracking = size * 0.11
    cap_px = CAP * size / UPM
    gap = cap_px * 1.15
    total = cap_px + gap + cap_px
    base1 = (H - total) / 2 + cap_px
    base2 = base1 + gap + cap_px
    for line, base in ((L1, base1), (L2, base2)):
        w = text_width(line, size, tracking)
        draw_tracked(d, ((W - w) / 2, base), line, font, size, tracking, (255, 255, 255))
    img.save(os.path.join(PREV, 'opening_card_1920x1080.png'))
    return size, tracking

def line_export(text, name, cap_px, pad=24, ss=4):
    """white text on transparent, supersampled ss x, tightly cropped with pad."""
    size = cap_px * UPM / CAP * ss
    tracking = size * 0.16
    font = ImageFont.truetype(TTF, size)
    w = text_width(text, size, tracking)
    cw, ch = int(w) + 200 * ss, int(size * 1.6)
    img = Image.new('RGBA', (cw, ch), (255, 255, 255, 0))
    d = ImageDraw.Draw(img)
    draw_tracked(d, (100 * ss, size * 1.2), text, font, size, tracking, (255, 255, 255, 255))
    bbox = img.getchannel('A').getbbox()
    img = img.crop(bbox)
    out_w = round(img.width / ss) + 2 * pad
    out_h = round(img.height / ss) + 2 * pad
    small = img.resize((round(img.width / ss), round(img.height / ss)), Image.LANCZOS)
    canvas = Image.new('RGBA', (out_w, out_h), (255, 255, 255, 0))
    canvas.paste(small, (pad, pad))
    # premultiplied-safe: every pixel, transparent ones included, carries white RGB
    canvas = Image.merge('RGBA', (Image.new('L', canvas.size, 255),) * 3 + (canvas.getchannel('A'),))
    canvas.save(os.path.join(EXP, name))
    return canvas.size

def specimen():
    W = 1920
    rows = [
        ('ABCDEFGHIJKLM', 150, 0),
        ('NOPQRSTUVWXYZ', 150, 0),
        ('abcdefghijklm', 150, 0),
        ('nopqrstuvwxyz', 150, 0),
        ('0123456789', 150, 0),
        ('. , \' " ! ? : ; - \u2013 \u2014 ( ) / &'.replace('\\u2013', '\u2013').replace('\\u2014', '\u2014'), 150, 0),
        (L1, 96, 10),
        (L2, 96, 10),
        ('AV VA AW WA AY YA AT TA LT LV LY To Ta Te Ty Wa We Yo FA PA r. T.', 84, 0),
        ('The quick... no: Dark Paladin \u2014 "Root out the dark priests" (Clanker Studios 2027)'.replace('\\u2014', '\u2014'), 72, 4),
    ]
    rows = [(r[0].encode().decode('unicode_escape') if '\\u' in r[0] else r[0], r[1], r[2]) for r in rows]
    H = 220 + sum(int(sz * 1.75) for _, sz, _ in rows) + 80
    img = Image.new('RGB', (W, H), (8, 8, 10))
    d = ImageDraw.Draw(img)
    title = ImageFont.truetype(TTF, 70)
    d.text((80, 120), 'Clanker Paladin Display', font=title, fill=(255, 255, 255), anchor='ls')
    y = 220
    for text, sz, tr in rows:
        while text_width(text, sz, tr) > W - 160 and sz > 20:
            sz -= 2
            tr = tr * 0.98
        font = ImageFont.truetype(TTF, sz)
        y += int(sz * 1.25)
        draw_tracked(d, (80, y), text, font, sz, tr, (240, 240, 240))
        y += int(sz * 0.5)
    img.save(os.path.join(PREV, 'glyph_specimen.png'))
    return img.size

if __name__ == '__main__':
    print('raqm', features.check('raqm'))
    print('card', opening_card())
    for mult, suffix in ((1, ''), (2, '@2x')):
        for text, nm in ((L1, 'opening_line_1'), (L2, 'opening_line_2')):
            print(nm + suffix, line_export(text, f'{nm}{suffix}.png', 96 * mult))
    print('specimen', specimen())
