#!/usr/bin/env python3
"""Clanker Paladin Display v0.1 - original display typeface for Dark Paladin.

Every outline is generated procedurally from geometric primitives defined in
this file (polygons, offset strokes, sampled elliptical arcs). No existing
font is read, traced, converted or referenced.

Usage:  python3 build_font.py
"""
import math, os
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.t2CharStringPen import T2CharStringPen

HERE = os.path.dirname(os.path.abspath(__file__))

# ---------------------------------------------------------------- metrics
UPM = 1000
CAP = 700
XH = 480
ASC = 720
DSC = -210
OV = 12

S = 86      # capital stem
T = 64      # capital horizontal
LS = 74     # lowercase stem
LT = 56     # lowercase horizontal

SER = 30    # capital serif overhang
DEP = 62    # capital bracket depth
LSER = 24
LDEP = 50

CSB = 42    # capital sidebearing from serif tip
LSB0 = 40    # lowercase sidebearing

# ---------------------------------------------------------------- geometry
def area(p):
    a = 0.0
    for i in range(len(p)):
        x0, y0 = p[i]; x1, y1 = p[(i + 1) % len(p)]
        a += x0 * y1 - x1 * y0
    return a / 2

def dedupe(p):
    out = []
    for q in p:
        q = (round(q[0], 1), round(q[1], 1))
        if not out or abs(out[-1][0] - q[0]) > 1e-6 or abs(out[-1][1] - q[1]) > 1e-6:
            out.append(q)
    if len(out) > 1 and out[0] == out[-1]:
        out.pop()
    return out

def cw(p):
    p = dedupe(p)
    return p if area(p) < 0 else p[::-1]

def ccw(p):
    p = dedupe(p)
    return p if area(p) > 0 else p[::-1]

def rect(x0, y0, x1, y1):
    return [(x0, y0), (x0, y1), (x1, y1), (x1, y0)]

def arc(cx, cy, rx, ry, a0, a1, n=None):
    if n is None:
        n = max(4, int(abs(a1 - a0) / 5.0))
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
             cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]

def stroke(p0, p1, w, ext0=0.0, ext1=0.0, cut0=None, cut1=None):
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    L = math.hypot(dx, dy)
    ux, uy = dx / L, dy / L
    a = (p0[0] - ux * ext0, p0[1] - uy * ext0)
    b = (p1[0] + ux * ext1, p1[1] + uy * ext1)
    def side(c, sgn, cut):
        p = (c[0] - uy * w / 2 * sgn, c[1] + ux * w / 2 * sgn)
        if cut is None:
            return p
        kind, v = cut
        if kind == 'h':
            t = 0 if abs(uy) < 1e-9 else (v - p[1]) / uy
        else:
            t = 0 if abs(ux) < 1e-9 else (v - p[0]) / ux
        return (p[0] + ux * t, p[1] + uy * t)
    return [side(a, 1, cut0), side(b, 1, cut1), side(b, -1, cut1), side(a, -1, cut0)]

def mirror(p, axis):
    return [(2 * axis - x, y) for x, y in p]

def vstem(x, y0, y1, w=S, ser=SER, dep=DEP, tl=True, tr=True, bl=True, br=True):
    l, r = x - w / 2.0, x + w / 2.0
    P = []
    P += [(l - ser, y0)] if bl else [(l, y0)]
    if bl: P += [(l, y0 + dep)]
    if tl: P += [(l, y1 - dep), (l - ser, y1)]
    else:  P += [(l, y1)]
    if tr: P += [(r + ser, y1), (r, y1 - dep)]
    else:  P += [(r, y1)]
    if br: P += [(r, y0 + dep), (r + ser, y0)]
    else:  P += [(r, y0)]
    return P

def foot_wedge(p_end, p_other, w, base_y, ser=SER, dep=DEP, left=True, right=True):
    dx, dy = p_other[0] - p_end[0], p_other[1] - p_end[1]
    L = math.hypot(dx, dy)
    ux, uy = dx / L, dy / L
    nx, ny = -uy * w / 2, ux * w / 2
    xs = []
    for sgn in (1, -1):
        p = (p_end[0] + nx * sgn, p_end[1] + ny * sgn)
        t = (base_y - p[1]) / uy
        xs.append(p[0] + ux * t)
    xl, xr = min(xs), max(xs)
    up = 1 if p_other[1] > base_y else -1
    yi = base_y + up * dep
    return [(xl - ser if left else xl, base_y), (xl, yi), (xr, yi),
            (xr + ser if right else xr, base_y)]

def hcut_span(p_end, p_other, w, y):
    """x-range where a stroke centred on p_end->p_other, cut horizontally at y, meets y."""
    dx, dy = p_other[0] - p_end[0], p_other[1] - p_end[1]
    L = math.hypot(dx, dy)
    ux, uy = dx / L, dy / L
    nx, ny = -uy * w / 2, ux * w / 2
    xs = []
    for sgn in (1, -1):
        p = (p_end[0] + nx * sgn, p_end[1] + ny * sgn)
        t = (y - p[1]) / uy
        xs.append(p[0] + ux * t)
    return min(xs), max(xs)

# ---------------------------------------------------------------- store
GLYPHS = {}

def put(name, outers, holes=(), adv=600):
    GLYPHS[name] = dict(outers=[cw(o) for o in outers if len(dedupe(o)) >= 3],
                        holes=[ccw(h) for h in holes if len(dedupe(h)) >= 3],
                        adv=int(round(adv)))

def gbounds(g):
    xs = [x for c in g['outers'] + g['holes'] for x, y in c]
    ys = [y for c in g['outers'] + g['holes'] for x, y in c]
    if not xs:
        return 0, 0, 0, 0
    return min(xs), min(ys), max(xs), max(ys)

LIP = 22

def arm_down(l, end, yb, yt, drop=52):
    """horizontal arm from x=l to right end, chisel pointing down (top arms)."""
    return [(l, yb), (end - LIP, yb), (end - LIP, yb - drop), (end, yb - drop), (end, yt), (l, yt)]

def arm_up(l, end, yb, yt, rise=52):
    """horizontal arm, chisel pointing up (bottom arms)."""
    return [(l, yb), (end, yb), (end, yt + rise), (end - LIP, yt + rise), (end - LIP, yt), (l, yt)]

def mid_arm(l, me, yc, t):
    return [(l, yc - t / 2), (me, yc - t / 2), (me + 14, yc - t / 2 - 16), (me + 14, yc + t / 2 + 16),
            (me, yc + t / 2), (l, yc + t / 2)]

# ================================================================ CAPITALS
def cap_I():
    x = CSB + SER + S / 2
    put('I', [vstem(x, 0, CAP)], adv=x + S / 2 + SER + CSB)

def cap_H():
    x1 = CSB + SER + S / 2
    x2 = x1 + 336
    put('H', [vstem(x1, 0, CAP), vstem(x2, 0, CAP), rect(x1, 336 - T / 2, x2, 336 + T / 2)],
        adv=x2 + S / 2 + SER + CSB)

def cap_L():
    x = CSB + SER + S / 2
    l = x - S / 2
    end = x + 300
    foot = arm_up(l - SER, end, 0, T)
    put('L', [vstem(x, 0, CAP, bl=False, br=False), foot], adv=end + CSB + 4)

def cap_E():
    x = CSB + SER + S / 2
    l = x - S / 2
    end = x + 318
    put('E', [vstem(x, 0, CAP, tl=False, tr=False, bl=True, br=False),
              arm_down(l, end, CAP - T, CAP), arm_up(l, end, 0, T), mid_arm(l, end - 46, 340, T)],
        adv=end + CSB + 4)

def cap_F():
    x = CSB + SER + S / 2
    l = x - S / 2
    end = x + 306
    put('F', [vstem(x, 0, CAP, tl=False, tr=False), arm_down(l, end, CAP - T, CAP), mid_arm(l, end - 46, 330, T)],
        adv=end + CSB + 8)

def cap_T():
    half = 220
    cx = CSB + half
    l, r = cx - half, cx + half
    bar = [(l, CAP), (r, CAP),
           (r, CAP - T - 54), (r - LIP, CAP - T - 54), (r - LIP, CAP - T),
           (l + LIP, CAP - T), (l + LIP, CAP - T - 54), (l, CAP - T - 54)]
    put('T', [vstem(cx, 0, CAP - T, tl=False, tr=False), bar], adv=cx + half + CSB)

def pointed_pair(apex, lb, rb, wl, wr, base_y, point_up=True):
    """Two diagonal strokes meeting at a sharp apex. Returns outline polygon."""
    # Build outer contour: left foot outer -> apex -> right foot outer -> back along inners.
    # Compute edges by offsetting.
    def edges(p_base, w):
        dx, dy = apex[0] - p_base[0], apex[1] - p_base[1]
        L = math.hypot(dx, dy)
        ux, uy = dx / L, dy / L
        nx, ny = -uy * w / 2, ux * w / 2
        return (nx, ny)
    return None

def cap_A():
    cx = 310
    spread = 236
    ay = CAP - 110
    apex = (cx, ay)
    lb = (cx - spread, 0)
    rb = (cx + spread, 0)
    thin, thick = 66, 92
    # outer contour of A as union; apex point: extend strokes and clip to a point
    left = stroke(lb, apex, thin, cut0=('h', 0), ext1=200)
    right = stroke(rb, apex, thick, cut0=('h', 0), ext1=200)
    # clip both to the apex by intersecting with lines? simpler: construct apex polygon
    # We'll instead draw the apex cap: compute where outer edges meet.
    def outer_line(p_base, w, side):
        # side -1 left edge, +1 right edge relative to direction base->apex
        dx, dy = apex[0] - p_base[0], apex[1] - p_base[1]
        L = math.hypot(dx, dy)
        ux, uy = dx / L, dy / L
        nx, ny = -uy * w / 2 * side, ux * w / 2 * side
        return (p_base[0] + nx, p_base[1] + ny), (ux, uy)
    # left stroke outer edge is its left side (side depending). Direction base->apex goes up-right for left leg.
    # left leg: outer is the left side. For direction up-right, left normal is (-uy, ux) which points up-left. side +1.
    (lp, ld) = outer_line(lb, thin, 1)
    (rp, rd) = outer_line(rb, thick, -1)
    # intersection of lp+t*ld and rp+s*rd
    det = ld[0] * (-rd[1]) - ld[1] * (-rd[0])
    # solve lp + t ld = rp + s rd
    a11, a12 = ld[0], -rd[0]
    a21, a22 = ld[1], -rd[1]
    bx, by = rp[0] - lp[0], rp[1] - lp[1]
    det = a11 * a22 - a12 * a21
    t = (bx * a22 - a12 * by) / det
    tip = (lp[0] + t * ld[0], lp[1] + t * ld[1])
    # rebuild strokes ending at tip height? Use polygon clipping by cutting strokes at lines through tip.
    # Simpler: cut each stroke with horizontal line at tip y, then add triangle from those cuts to tip.
    left = stroke(lb, apex, thin, cut0=('h', 0), cut1=('h', 650))
    right = stroke(rb, apex, thick, cut0=('h', 0), cut1=('h', 650))
    # apex piece: from left outer at cut, to tip, to right outer at cut, and inner notch
    ycut = 650
    lxl, lxr = hcut_span(apex, lb, thin, ycut)
    rxl, rxr = hcut_span(apex, rb, thick, ycut)
    # inner edges intersection (counter apex)
    (ilp, ild) = outer_line(lb, thin, -1)
    (irp, ird) = outer_line(rb, thick, 1)
    a11, a12 = ild[0], -ird[0]
    a21, a22 = ild[1], -ird[1]
    bx, by = irp[0] - ilp[0], irp[1] - ilp[1]
    det = a11 * a22 - a12 * a21
    t = (bx * a22 - a12 * by) / det
    notch = (ilp[0] + t * ild[0], ilp[1] + t * ild[1])
    cap_poly = [(lxl, ycut), tip, (rxr, ycut)]
    bar_y = 222
    # crossbar between inner edges
    bar = rect(cx - 170, bar_y, cx + 160, bar_y + 58)
    fl = foot_wedge(lb, apex, thin, 0, ser=26)
    fr = foot_wedge(rb, apex, thick, 0, ser=30)
    put('A', [left, right, cap_poly, bar, fl, fr], adv=2 * cx)


# ================================================================ ROUNDS
def ell_ring(cx, cy, rx, ry, w, wh=None, a0=0, a1=360):
    """elliptical ring; w = side thickness, wh = top/bottom thickness"""
    wh = w if wh is None else wh
    o = arc(cx, cy, rx, ry, a0, a1)
    i = arc(cx, cy, rx - w, ry - wh, a1, a0)
    return o + i

def cap_O():
    rx, ry = 262, CAP / 2 + OV
    cx = CSB + 8 + rx
    cy = CAP / 2
    o = arc(cx, cy, rx, ry, 0, 360, 96)
    h = arc(cx, cy, rx - S + 4, ry - T - 6, 360, 0, 96)
    put('O', [o], [h], adv=cx + rx + CSB + 8)

def cap_C():
    rx, ry = 250, CAP / 2 + OV
    cx = CSB + 8 + rx
    cy = CAP / 2
    a_top, a_bot = 62, 298
    o = arc(cx, cy, rx, ry, a_top, a_bot, 80)
    i = arc(cx, cy, rx - S + 4, ry - T - 6, a_bot, a_top, 80)
    # terminals: vertical cuts. Replace end segments by vertical line at terminal x.
    body = o + i
    # Make terminal cuts vertical: compute intersection of the arc ends with vertical lines
    # Simpler: cut ends with vertical lines through the outer end x minus a bit.
    def vcut_end(outer_pt, inner_pt, x):
        return (x, outer_pt[1]), (x, inner_pt[1])
    # top terminal
    ot, it = o[0], i[-1]
    ob, ib = o[-1], i[0]
    xt = max(ot[0], it[0]) - 6
    xb = max(ob[0], ib[0]) - 6
    body = [(xt, ot[1] + 10)] + o[1:-1] + [(xb, ob[1] - 10), (xb, ib[1] - 4)] + i[1:-1] + [(xt, it[1] + 4)]
    put('C', [body], adv=cx + rx + CSB - 10)

def cap_G():
    rx, ry = 250, CAP / 2 + OV
    cx = CSB + 8 + rx
    cy = CAP / 2
    a_top, a_bot = 62, 300
    o = arc(cx, cy, rx, ry, a_top, a_bot, 80)
    i = arc(cx, cy, rx - S + 4, ry - T - 6, a_bot, a_top, 80)
    ot, it = o[0], i[-1]
    ob, ib = o[-1], i[0]
    xt = max(ot[0], it[0]) - 6
    xb = max(ob[0], ib[0]) - 6
    body = [(xt, ot[1] + 10)] + o[1:-1] + [(xb, ob[1] - 10), (xb, ib[1] - 4)] + i[1:-1] + [(xt, it[1] + 4)]
    # spur: vertical bar at right, from baseline-ish up to middle, plus horizontal in
    sx = cx + rx - S / 2 + 2
    spur_top = 330
    spur = vstem(sx, 0, spur_top, w=S, ser=SER, dep=DEP, tl=False, tr=False, bl=True, br=True)
    bar = rect(cx + 40, spur_top - T, sx, spur_top)
    put('G', [body, spur, bar], adv=sx + S / 2 + SER + CSB)

def bowl(cx, cy, rx, ry, w, wh, a0=-90, a1=90):
    o = arc(cx, cy, rx, ry, a0, a1, 48)
    i = arc(cx, cy, rx - w, ry - wh, a1, a0, 48)
    return o + i

def cap_D():
    x = CSB + SER + S / 2
    r = x + S / 2
    rx = 400
    top, bot = CAP, 0
    cy = CAP / 2
    ry = CAP / 2 + OV
    # bowl from stem
    cx = r - 10
    o = arc(cx, cy, rx, ry, -90, 90, 60)
    i = arc(cx, cy, rx - S + 2, ry - T - 4, 90, -90, 60)
    b = o + i
    put('D', [vstem(x, 0, CAP, tr=False, br=False), b], adv=cx + rx + CSB + 8)

def cap_P():
    x = CSB + SER + S / 2
    r = x + S / 2
    cx = r - 10
    top = CAP + OV
    bot = 300
    cy = (top + bot) / 2
    ry = (top - bot) / 2
    rx = 300
    b = bowl(cx, cy, rx, ry, S - 4, T + 2, -90, 90)
    put('P', [vstem(x, 0, CAP, tr=False), b], adv=cx + rx + CSB + 8)

def cap_B():
    x = CSB + SER + S / 2
    r = x + S / 2
    cx = r - 10
    # upper bowl
    top = CAP + 6
    waist = 352
    cy1 = (top + waist) / 2
    b1 = bowl(cx, cy1, 270, (top - waist) / 2, S - 6, T, -90, 90)
    bot = -6
    cy2 = (waist + bot) / 2
    b2 = bowl(cx, cy2, 310, (waist - bot) / 2, S - 4, T, -90, 90)
    put('B', [vstem(x, 0, CAP, tr=False, br=False), b1, b2], adv=cx + 310 + CSB + 8)

def cap_R():
    x = CSB + SER + S / 2
    r = x + S / 2
    cx = r - 10
    top = CAP + OV
    bot = 310
    cy = (top + bot) / 2
    ry = (top - bot) / 2
    rx = 296
    b = bowl(cx, cy, rx, ry, S - 4, T + 2, -90, 90)
    # leg from waist to bottom right
    leg_start = (cx + 120, bot + 30)
    leg_end = (cx + rx + 40, 0)
    leg = stroke(leg_start, leg_end, 84, cut1=('h', 0), ext0=20)
    fw = foot_wedge(leg_end, leg_start, 84, 0, ser=28, right=True, left=True)
    put('R', [vstem(x, 0, CAP, tr=False), b, leg, fw], adv=leg_end[0] + 90 + CSB)

def cap_U():
    x1 = CSB + SER + S / 2
    x2 = x1 + 340
    # bottom curve
    cx = (x1 + x2) / 2
    rx = (x2 - x1) / 2 + S / 2
    # stems down to where curve begins
    yj = 250
    left = vstem(x1, yj, CAP, bl=False, br=False)
    right = vstem(x2, yj, CAP, bl=False, br=False)
    # U bottom: outer arc from left to right through bottom, inner back
    ry = yj + OV
    o = arc(cx, yj, rx, ry, 180, 360, 48)
    i = arc(cx, yj, rx - S, ry - T - 4, 360, 180, 48)
    b = o + i
    put('U', [left, right, b], adv=x2 + S / 2 + SER + CSB)

def cap_J():
    x = CSB + 200
    # hook to the left
    stem_ = vstem(x, 150, CAP, bl=False, br=False)
    # hook: arc from bottom of stem curving left and up
    cx = x - 110
    cy = 150
    rx = 110 + S / 2
    ry = 150 + OV
    o = arc(cx, cy, rx, ry, 200, 360, 40)
    i = arc(cx, cy, rx - S, ry - T, 360, 200, 40)
    hook = o + i
    put('J', [vstem(x, 150, CAP, bl=False, br=False), hook], adv=x + S / 2 + SER + CSB)


# ================================================================ DIAGONALS
def line_isect(p, d, q, e):
    a11, a12 = d[0], -e[0]
    a21, a22 = d[1], -e[1]
    bx, by = q[0] - p[0], q[1] - p[1]
    det = a11 * a22 - a12 * a21
    t = (bx * a22 - a12 * by) / det
    return (p[0] + t * d[0], p[1] + t * d[1])

def offset_line(p0, p1, w, side):
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    L = math.hypot(dx, dy)
    ux, uy = dx / L, dy / L
    nx, ny = -uy * w / 2 * side, ux * w / 2 * side
    return (p0[0] + nx, p0[1] + ny), (ux, uy)

def flip_y(p, axis=CAP/2):
    return [(x, 2*axis-y) for x, y in p]

def cap_V():
    # mirror of A across the cap midline, then swap weights visually acceptable
    cap_A()
    a = GLYPHS['A']
    outs = [flip_y(c) for c in a['outers']]
    outs = [c for c in outs if not (len(c) == 4 and len(set(round(y) for x, y in c)) == 2 and len(set(round(x) for x, y in c)) == 2)]
    put('V', outs, adv=a['adv'])

def cap_W():
    # two narrowed copies of V, overlapping at the middle peak
    cap_V()
    v = GLYPHS['V']
    x0, _, x1, _ = gbounds(v)
    k = 0.70
    def narrow(c, dx):
        return [(x0 + (x - x0) * k + dx, y) for x, y in c]
    wdt = (x1 - x0) * k
    shift = wdt - 150
    outs = [narrow(c, 0) for c in v['outers']] + [narrow(c, shift) for c in v['outers']]
    right = x1 * 0 + (x1 - x0) * k + shift
    put('W', outs, adv=right + x0 + 0)

def cap_N():
    x1 = CSB + SER + S / 2
    x2 = x1 + 350
    left = vstem(x1, 0, CAP, br=False, tr=True)
    right = vstem(x2, 0, CAP, tl=True, bl=False)
    # diagonal from top of left stem to bottom of right stem, thick
    d = stroke((x1, CAP), (x2, 0), 92, cut0=('h', CAP), cut1=('h', 0))
    put('N', [left, right, d], adv=x2 + S / 2 + SER + CSB)

def cap_X():
    cx = 290
    spread = 220
    a = stroke((cx - spread, 0), (cx + spread, CAP), 60, cut0=('h', 0), cut1=('h', CAP))
    b = stroke((cx + spread, 0), (cx - spread, CAP), 92, cut0=('h', 0), cut1=('h', CAP))
    f1 = foot_wedge((cx - spread, 0), (cx + spread, CAP), 60, 0, ser=26)
    f2 = foot_wedge((cx + spread, 0), (cx - spread, CAP), 92, 0, ser=28)
    f3 = foot_wedge((cx + spread, CAP), (cx - spread, 0), 60, CAP, ser=26)
    f4 = foot_wedge((cx - spread, CAP), (cx + spread, 0), 92, CAP, ser=28)
    put('X', [a, b, f1, f2, f3, f4], adv=2 * cx)

def cap_Y():
    cx = 280
    spread = 210
    join = (cx, 300)
    l = stroke((cx - spread, CAP), join, 90, cut0=('h', CAP), ext1=40)
    r = stroke((cx + spread, CAP), join, 58, cut0=('h', CAP), ext1=40)
    st = vstem(cx, 0, 320, tl=False, tr=False)
    fl = foot_wedge((cx - spread, CAP), join, 90, CAP, ser=28)
    fr = foot_wedge((cx + spread, CAP), join, 58, CAP, ser=26)
    put('Y', [l, r, st, fl, fr], adv=2 * cx)

def cap_Z():
    x0 = CSB
    x1 = x0 + 440
    top = arm_down(x0, x1, CAP - T, CAP)
    # top bar left end should have upward? Z top left is flat vertical usually with small serif down
    bot = arm_up(x0, x1, 0, T)
    d = stroke((x1 - 10, CAP - T), (x0 + 10, T), 92, ext0=10, ext1=10)
    put('Z', [top, bot, d], adv=x1 + CSB)

def cap_K():
    x = CSB + SER + S / 2
    r = x + S / 2
    st = vstem(x, 0, CAP)
    arm_end = (x + 330, CAP)
    leg_end = (x + 360, 0)
    joint = (r - 10, 330)
    arm = stroke(joint, arm_end, 60, cut1=('h', CAP), ext0=30)
    leg = stroke((r - 20, 380), leg_end, 92, cut1=('h', 0), ext0=20)
    fa = foot_wedge(arm_end, joint, 60, CAP, ser=26)
    fl = foot_wedge(leg_end, joint, 92, 0, ser=28)
    put('K', [st, arm, leg, fa, fl], adv=leg_end[0] + 80 + CSB)

def cap_Q():
    rx, ry = 262, CAP / 2 + OV
    cx = CSB + 8 + rx
    cy = CAP / 2
    o = arc(cx, cy, rx, ry, 0, 360, 96)
    h = arc(cx, cy, rx - S + 4, ry - T - 6, 360, 0, 96)
    tail = stroke((cx + 60, 90), (cx + rx + 70, -120), 70, ext0=0, cut1=None)
    put('Q', [o, tail], [h], adv=cx + rx + 90 + CSB)

def cap_M():
    x1 = CSB + SER + S / 2
    x2 = x1 + 470
    cx = (x1 + x2) / 2
    left = vstem(x1, 0, CAP, tr=False)
    right = vstem(x2, 0, CAP, tl=False)
    wl, wr = 82, 62
    vy = 110
    lp, ld = offset_line((x1, CAP), (cx, vy), wl, -1)
    rp, rd = offset_line((x2, CAP), (cx, vy), wr, 1)
    tip = line_isect(lp, ld, rp, rd)
    ilp, ild = offset_line((x1, CAP), (cx, vy), wl, 1)
    irp, ird = offset_line((x2, CAP), (cx, vy), wr, -1)
    notch = line_isect(ilp, ild, irp, ird)
    ycut = notch[1] + 70
    dl = stroke((x1, CAP), (cx, vy), wl, cut0=('h', CAP), cut1=('h', ycut))
    dr = stroke((x2, CAP), (cx, vy), wr, cut0=('h', CAP), cut1=('h', ycut))
    lxl, lxr = hcut_span((x1, CAP), (cx, vy), wl, ycut)
    rxl, rxr = hcut_span((x2, CAP), (cx, vy), wr, ycut)
    vtx = [(lxl, ycut), tip, (rxr, ycut)]
    put('M', [left, right, dl, dr, vtx], adv=x2 + S / 2 + SER + CSB)

def centerline_stroke(pts, w):
    out = []
    for i in range(len(pts) - 1):
        out.append(stroke(pts[i], pts[i + 1], w))
    for p in pts[1:-1]:
        out.append(arc(p[0], p[1], w / 2, w / 2, 0, 360, 24))
    return out

def bez(p0, p1, p2, p3, n=24):
    out = []
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        out.append((u**3 * p0[0] + 3 * u*u*t * p1[0] + 3 * u*t*t * p2[0] + t**3 * p3[0],
                    u**3 * p0[1] + 3 * u*u*t * p1[1] + 3 * u*t*t * p2[1] + t**3 * p3[1]))
    return out

def s_shape(cx_shift=0, scale=1.0, ybase=0.0, w=78):
    top = bez((420, 585), (400, 760), (120, 760), (125, 520), 28)
    mid = bez((125, 520), (130, 330), (440, 400), (430, 190), 28)
    bot = bez((430, 190), (420, -60), (130, -50), (105, 120), 28)
    spine = top + mid[1:] + bot[1:]
    spine = [(cx_shift + x * scale, ybase + y * scale) for x, y in spine]
    parts = centerline_stroke(spine, w)
    t0 = spine[0]; t1 = spine[-1]
    k = scale
    term_top = [(t0[0] - 40*k, t0[1] - 10*k), (t0[0] + 40*k, t0[1] - 10*k), (t0[0] + 40*k, t0[1] + 70*k), (t0[0] + 16*k, t0[1] + 70*k), (t0[0] + 16*k, t0[1] + 30*k), (t0[0] - 40*k, t0[1] + 30*k)]
    term_bot = [(t1[0] - 40*k, t1[1] + 10*k), (t1[0] + 40*k, t1[1] + 10*k), (t1[0] + 40*k, t1[1] - 70*k), (t1[0] - 16*k, t1[1] - 70*k), (t1[0] - 16*k, t1[1] - 30*k), (t1[0] - 40*k, t1[1] - 30*k)]
    return parts + [term_top, term_bot]

def cap_S():
    put('S', s_shape(), adv=560)


# ================================================================ LOWERCASE
def lstem(x, y0, y1, tl=True, tr=True, bl=True, br=True):
    return vstem(x, y0, y1, w=LS, ser=LSER, dep=LDEP, tl=tl, tr=tr, bl=bl, br=br)

def shoulder(x1, x2, top, w=LS, drop=None):
    """arch from left stem x1 to right stem x2, crest at top. Returns outer polygon."""
    cx = (x1 + x2) / 2
    rx = (x2 - x1) / 2 + w / 2
    ry = 190
    cy = top - ry + OV / 2
    o = arc(cx, cy, rx, ry, 0, 180, 40)
    i = arc(cx, cy, rx - w, ry - LT - 10, 180, 0, 40)
    return o + i

def lc_n():
    x1 = LSB0 + LSER + LS / 2
    x2 = x1 + 270
    left = lstem(x1, 0, XH, tr=False)
    right = lstem(x2, 0, XH, tl=False, tr=True)
    sh = shoulder(x1, x2, XH)
    put('n', [left, right, sh], adv=x2 + LS / 2 + LSER + LSB0)

def lc_m():
    x1 = LSB0 + LSER + LS / 2
    x2 = x1 + 250
    x3 = x2 + 250
    left = lstem(x1, 0, XH, tr=False)
    mid = lstem(x2, 0, XH - 20, tl=False, tr=False)
    right = lstem(x3, 0, XH, tl=False)
    put('m', [left, mid, right, shoulder(x1, x2, XH), shoulder(x2, x3, XH)], adv=x3 + LS / 2 + LSER + LSB0)

def lc_h():
    x1 = LSB0 + LSER + LS / 2
    x2 = x1 + 270
    left = lstem(x1, 0, ASC, tr=True)
    right = lstem(x2, 0, XH, tl=False)
    put('h', [left, right, shoulder(x1, x2, XH)], adv=x2 + LS / 2 + LSER + LSB0)

def lc_u():
    x1 = LSB0 + LSER + LS / 2
    x2 = x1 + 270
    left = lstem(x1, 60, XH, bl=False, br=False, tr=False)
    right = lstem(x2, 0, XH, tl=False, tr=False)
    # bottom arch: mirror shoulder
    cx = (x1 + x2) / 2
    rx = (x2 - x1) / 2 + LS / 2
    ry = 190
    cy = ry - OV / 2
    o = arc(cx, cy, rx, ry, 180, 360, 40)
    i = arc(cx, cy, rx - LS, ry - LT - 10, 360, 180, 40)
    put('u', [left, right, o + i], adv=x2 + LS / 2 + LSER + LSB0)

def lc_l():
    x = LSB0 + LSER + LS / 2
    put('l', [lstem(x, 0, ASC)], adv=x + LS / 2 + LSER + LSB0)

def lc_i():
    x = LSB0 + LSER + LS / 2
    dot = arc(x, XH + 120, 46, 46, 0, 360, 32)
    # diamond dot for chiseled feel
    dot = [(x, XH + 70), (x + 44, XH + 118), (x, XH + 166), (x - 44, XH + 118)]
    put('i', [lstem(x, 0, XH), dot], adv=x + LS / 2 + LSER + LSB0)

def lc_j():
    x = LSB0 + 150
    st = lstem(x, 40, XH, bl=False, br=False)
    dot = [(x, XH + 70), (x + 44, XH + 118), (x, XH + 166), (x - 44, XH + 118)]
    cx = x - 80
    cy = 40
    rx = 80 + LS / 2
    ry = 40 - DSC - 10
    o = arc(cx, cy, rx, ry, 190, 360, 36)
    i = arc(cx, cy, rx - LS, ry - LT, 360, 190, 36)
    put('j', [st, dot, o + i], adv=x + LS / 2 + LSER + LSB0)

def lc_o():
    rx, ry = 200, XH / 2 + OV
    cx = LSB0 + 6 + rx
    cy = XH / 2
    o = arc(cx, cy, rx, ry, 0, 360, 80)
    h = arc(cx, cy, rx - LS + 2, ry - LT - 6, 360, 0, 80)
    put('o', [o], [h], adv=cx + rx + LSB0 + 6)

def lc_c():
    rx, ry = 190, XH / 2 + OV
    cx = LSB0 + 6 + rx
    cy = XH / 2
    o = arc(cx, cy, rx, ry, 58, 302, 64)
    i = arc(cx, cy, rx - LS + 2, ry - LT - 6, 302, 58, 64)
    ot, it = o[0], i[-1]
    ob, ib = o[-1], i[0]
    xt = max(ot[0], it[0]) - 4
    xb = max(ob[0], ib[0]) - 4
    body = [(xt, ot[1] + 8)] + o[1:-1] + [(xb, ob[1] - 8), (xb, ib[1] - 2)] + i[1:-1] + [(xt, it[1] + 2)]
    put('c', [body], adv=cx + rx + LSB0 - 6)

def lc_e():
    rx, ry = 190, XH / 2 + OV
    cx = LSB0 + 6 + rx
    cy = XH / 2
    # e: ring with opening at lower right, plus crossbar
    o = arc(cx, cy, rx, ry, -20, 330, 80)
    i = arc(cx, cy, rx - LS + 2, ry - LT - 6, 330, -20, 80)
    body = o + i
    bar_y = cy + 20
    bar = rect(cx - rx + 10, bar_y - LT / 2, cx + rx - 6, bar_y + LT / 2)
    put('e', [body, bar], [ ], adv=cx + rx + LSB0)

def lc_d():
    rx, ry = 196, XH / 2 + OV
    cx = LSB0 + 6 + rx
    cy = XH / 2
    o = arc(cx, cy, rx, ry, 0, 360, 80)
    h = arc(cx, cy, rx - LS + 2, ry - LT - 6, 360, 0, 80)
    sx = cx + rx - LS / 2
    put('d', [o, lstem(sx, 0, ASC, bl=False, br=True, tl=True, tr=True)], [h], adv=sx + LS / 2 + LSER + LSB0)

def lc_b():
    x = LSB0 + LSER + LS / 2
    r = x + LS / 2
    rx, ry = 196, XH / 2 + OV
    cx = x - LS / 2 + rx - 4
    cy = XH / 2
    o = arc(cx, cy, rx, ry, 0, 360, 80)
    h = arc(cx, cy, rx - LS + 2, ry - LT - 6, 360, 0, 80)
    put('b', [lstem(x, 0, ASC, br=False, tr=False), o], [h], adv=cx + rx + LSB0 + 6)

def lc_p():
    x = LSB0 + LSER + LS / 2
    r = x + LS / 2
    rx, ry = 196, XH / 2 + OV
    cx = x - LS / 2 + rx - 4
    cy = XH / 2
    o = arc(cx, cy, rx, ry, 0, 360, 80)
    h = arc(cx, cy, rx - LS + 2, ry - LT - 6, 360, 0, 80)
    put('p', [lstem(x, DSC, XH, br=False, tr=False), o], [h], adv=cx + rx + LSB0 + 6)

def lc_q():
    rx, ry = 196, XH / 2 + OV
    cx = LSB0 + 6 + rx
    cy = XH / 2
    o = arc(cx, cy, rx, ry, 0, 360, 80)
    h = arc(cx, cy, rx - LS + 2, ry - LT - 6, 360, 0, 80)
    sx = cx + rx - LS / 2
    put('q', [o, lstem(sx, DSC, XH, bl=False, tl=False, tr=False)], [h], adv=sx + LS / 2 + LSER + LSB0)

def lc_r():
    x = LSB0 + LSER + LS / 2
    st = lstem(x, 0, XH, tr=False)
    # ear: short arch to the right ending in a chisel
    cx = x + 20
    cy = XH - 150
    o = arc(cx, cy, 150, 150, 20, 110, 24)
    i = arc(cx, cy, 150 - LS, 150 - LT - 6, 110, 20, 24)
    ear = o + i
    put('r', [st, ear], adv=x + 190 + LSB0)

def lc_t():
    x = LSB0 + LSER + LS / 2 + 20
    st = lstem(x, 0, XH + 150, tl=False, tr=False, bl=False, br=False)
    bar = rect(x - 90, XH - LT / 2, x + 100, XH + LT / 2)
    # foot: small curve to right
    foot = rect(x - LS / 2, 0, x + 110, LT)
    put('t', [st, bar, foot], adv=x + 120 + LSB0)

def lc_f():
    x = LSB0 + LSER + LS / 2 + 40
    st = lstem(x, 0, ASC - 60, tl=False, tr=False)
    # hook at top
    hook = arc(x + 70, ASC - 70, 80, 70, 80, 200, 24)
    bar = rect(x - 80, XH - LT / 2, x + 100, XH + LT / 2)
    put('f', [st, bar], adv=x + 110 + LSB0)

def lc_a():
    # double-storey a
    rx, ry = 170, XH / 2 + OV
    cx = LSB0 + 10 + rx
    # bowl
    bcy = 150
    o = arc(cx, bcy, rx, 160, 0, 360, 72)
    h = arc(cx, bcy, rx - LS + 6, 160 - LT, 360, 0, 72)
    sx = cx + rx - LS / 2 + 4
    st = lstem(sx, 0, XH, tl=False, bl=False)
    # upper hood
    hood = arc(cx - 10, XH - 60, rx - 10, 90, 20, 180, 30)
    put('a', [o, st, hood], [h], adv=sx + LS / 2 + LSER + LSB0)

def lc_s():
    put('s', s_shape(cx_shift=-20, scale=0.66, ybase=0, w=64), adv=400)

def small_from_cap(src, dst, scale, yscale=None):
    g = GLYPHS[src]
    ys = scale if yscale is None else yscale
    def f(c):
        return [(x * scale, y * ys) for x, y in c]
    put(dst, [f(c) for c in g['outers']], [f(c) for c in g['holes']], adv=g['adv'] * scale)

def lc_v():
    small_from_cap('V', 'v', 0.72, XH / CAP * 1.0)
def lc_w():
    small_from_cap('W', 'w', 0.72, XH / CAP)
def lc_x():
    small_from_cap('X', 'x', 0.74, XH / CAP)
def lc_y():
    small_from_cap('Y', 'y', 0.74, XH / CAP)
def lc_z():
    small_from_cap('Z', 'z', 0.74, XH / CAP)
def lc_k():
    pass

LOWER = [lc_n, lc_m, lc_h, lc_u, lc_l, lc_i, lc_j, lc_o, lc_c, lc_e, lc_d, lc_b, lc_p, lc_q, lc_r, lc_t, lc_f, lc_a, lc_s, lc_v, lc_w, lc_x, lc_y, lc_z]


def lc_e2():
    rx, ry = 190, XH / 2 + OV
    cx = LSB0 + 6 + rx
    cy = XH / 2
    # C-shaped body opening on the right, plus a crossbar that closes the eye
    o = arc(cx, cy, rx, ry, 32, 318, 72)
    i = arc(cx, cy, rx - LS + 2, ry - LT - 6, 318, 32, 72)
    ot, it = o[0], i[-1]
    ob, ib = o[-1], i[0]
    xt = max(ot[0], it[0]) - 4
    xb = max(ob[0], ib[0]) - 4
    body = [(xt, ot[1] + 8)] + o[1:-1] + [(xb, ob[1] - 8), (xb, ib[1] - 2)] + i[1:-1] + [(xt, it[1] + 2)]
    yb = cy + 10
    bar = rect(cx - rx + LS - 10, yb, cx + rx - 2, yb + LT)
    put('e', [body, bar], adv=cx + rx + LSB0)

def lc_r2():
    x = LSB0 + LSER + LS / 2
    st = lstem(x, 0, XH, tr=False)
    # ear: curve leaving the stem near top, going right and slightly down, ending in a chisel
    p0 = (x, XH - 120)
    p1 = (x + 60, XH + 10)
    p2 = (x + 150, XH + 6)
    p3 = (x + 175, XH - 70)
    spine = bez(p0, p1, p2, p3, 24)
    parts = centerline_stroke(spine, LS - 6)
    tip = spine[-1]
    chisel = rect(tip[0] - 30, tip[1] - 34, tip[0] + 30, tip[1] + 10)
    put('r', [st] + parts + [chisel], adv=tip[0] + 40 + LSB0)

def lc_t2():
    x = LSB0 + LSER + LS / 2 + 30
    # stem with a curved foot to the right
    st = lstem(x, 70, XH + 160, tl=False, tr=False, bl=False, br=False)
    bar = rect(x - LS / 2 - 60, XH - LT / 2, x + LS / 2 + 80, XH + LT / 2)
    spine = bez((x, 110), (x, 10), (x + 40, -4), (x + 120, 40), 20)
    foot = centerline_stroke(spine, LS - 4)
    base = rect(x - LS / 2, 60, x + LS / 2, 120)
    put('t', [st, bar, base] + foot, adv=x + 130 + LSB0)

def lc_f2():
    x = LSB0 + LSER + LS / 2 + 50
    st = lstem(x, 0, ASC - 110, tl=False, tr=False)
    spine = bez((x, ASC - 130), (x, ASC + 10), (x + 60, ASC + 16), (x + 130, ASC - 50), 24)
    hook = centerline_stroke(spine, LS - 6)
    bar = rect(x - LS / 2 - 60, XH - LT / 2, x + LS / 2 + 80, XH + LT / 2)
    put('f', [st, bar] + hook, adv=x + 120 + LSB0)

def lc_g():
    # single storey? use double storey: bowl + ear + lower loop
    rx, ry = 170, XH / 2 + 4
    cx = LSB0 + 10 + rx
    cy = XH / 2
    o = arc(cx, cy, rx, ry, 0, 360, 72)
    h = arc(cx, cy, rx - LS + 6, ry - LT - 4, 360, 0, 72)
    sx = cx + rx - LS / 2 + 2
    st = lstem(sx, -60, XH, tl=False, tr=False, bl=False, br=False)
    # lower loop
    lcy = -110
    lo = arc(cx - 6, lcy, rx + 6, 100, 180, 360, 40)
    li = arc(cx - 6, lcy, rx + 6 - LS + 8, 100 - LT, 360, 180, 40)
    put('g', [o, st, lo + li], [h], adv=sx + LS / 2 + LSER + LSB0)

def lc_k():
    x = LSB0 + LSER + LS / 2
    r = x + LS / 2
    st = lstem(x, 0, ASC)
    joint = (r - 6, 230)
    arm_end = (x + 250, XH)
    leg_end = (x + 280, 0)
    arm = stroke(joint, arm_end, 50, cut1=('h', XH), ext0=20)
    leg = stroke((r - 16, 270), leg_end, 78, cut1=('h', 0), ext0=20)
    fa = foot_wedge(arm_end, joint, 50, XH, ser=22, dep=LDEP)
    fl = foot_wedge(leg_end, joint, 78, 0, ser=22, dep=LDEP)
    put('k', [st, arm, leg, fa, fl], adv=leg_end[0] + 70 + LSB0)

def lc_y2():
    # small v plus tail
    small_from_cap('V', 'y', 0.72, XH / CAP)
    g = GLYPHS['y']
    # tail from bottom point down-left
    tail = stroke((300, 40), (150, DSC + 10), 62, ext0=10, cut1=None)
    hook = stroke((150, DSC + 10), (60, DSC + 70), 56, ext0=10)
    put('y', g['outers'] + [tail, hook], adv=g['adv'])


# ================================================================ FIGURES
def fig_0():
    rx, ry = 210, CAP / 2 + OV
    cx = CSB + 10 + rx
    cy = CAP / 2
    o = arc(cx, cy, rx, ry, 0, 360, 96)
    h = arc(cx, cy, rx - S + 10, ry - T - 4, 360, 0, 96)
    put('zero', [o], [h], adv=cx + rx + CSB + 10)

def fig_1():
    x = CSB + 150
    st = vstem(x, 0, CAP, tl=False, tr=False)
    flag = stroke((x - 20, CAP - 150), (x, CAP), 70, cut1=('h', CAP), ext0=0)
    base = rect(x - S / 2 - SER - 40, 0, x + S / 2 + SER + 40, T)
    put('one', [st, flag, base], adv=x + S / 2 + SER + 40 + CSB)

def fig_2():
    # top bowl, diagonal down to baseline, base bar
    cx = 250
    top = bez((90, 520), (90, 760), (440, 760), (430, 540), 30)
    diag = bez((430, 540), (420, 380), (200, 250), (110, T), 30)
    spine = top + diag[1:]
    parts = centerline_stroke(spine, 80)
    base = arm_up(80, 470, 0, T)
    # terminal at start: chisel
    t0 = spine[0]
    term = rect(t0[0] - 40, t0[1] - 60, t0[0] + 40, t0[1] + 10)
    put('two', parts + [base, term], adv=520)

def fig_3():
    cx = 250
    up = bez((100, 560), (120, 760), (430, 760), (410, 520), 30)
    mid1 = bez((410, 520), (400, 380), (300, 350), (220, 350), 20)
    mid2 = bez((220, 350), (330, 350), (450, 320), (440, 180), 24)
    bot = bez((440, 180), (430, -60), (120, -60), (90, 130), 30)
    spine = up + mid1[1:] + mid2[1:] + bot[1:]
    parts = centerline_stroke(spine, 78)
    t0 = spine[0]; t1 = spine[-1]
    term0 = rect(t0[0] - 40, t0[1] - 60, t0[0] + 40, t0[1] + 10)
    term1 = rect(t1[0] - 40, t1[1] - 10, t1[0] + 40, t1[1] + 60)
    put('three', parts + [term0, term1], adv=530)

def fig_4():
    xr = 360
    st = vstem(xr, 0, CAP, tl=False, tr=False)
    diag = stroke((xr + 10, CAP), (70, 190), 70, cut0=('h', CAP), cut1=('h', 190))
    bar = rect(50, 190, 500, 190 + T)
    put('four', [st, diag, bar], adv=540)

def fig_5():
    x = 120
    top = arm_down(x, 440, CAP - T, CAP)
    st = rect(x, 330, x + S, CAP - T)
    # bowl
    cx, cy = 270, 200
    rx, ry = 200, 212
    o = arc(cx, cy, rx, ry, 120, 360 + 60, 70)
    i = arc(cx, cy, rx - S + 6, ry - T - 4, 360 + 60, 120, 70)
    bowl_ = o + i
    join = rect(x, 330, cx, 330 + T)
    put('five', [top, st, bowl_, join], adv=520)

def fig_6():
    cx, cy = 270, 210
    rx, ry = 200, 222
    o = arc(cx, cy, rx, ry, 0, 360, 80)
    h = arc(cx, cy, rx - S + 6, ry - T - 4, 360, 0, 80)
    spine = bez((cx - rx + 20, cy + 40), (cx - rx + 10, 560), (cx + 40, CAP + 10), (cx + 170, CAP - 10), 30)
    parts = centerline_stroke(spine, 78)
    put('six', [o] + parts, [h], adv=520)

def fig_7():
    top = arm_down(60, 470, CAP - T, CAP)
    diag = stroke((450, CAP - T), (190, 0), 84, cut0=('h', CAP - T), cut1=('h', 0))
    put('seven', [top, diag], adv=520)

def fig_8():
    cx = 260
    uy, ly = 520, 190
    uo = arc(cx, uy, 170, 192, 0, 360, 72)
    uh = arc(cx, uy, 170 - S + 10, 192 - T, 360, 0, 72)
    lo = arc(cx, ly, 200, 202, 0, 360, 80)
    lh = arc(cx, ly, 200 - S + 8, 202 - T, 360, 0, 80)
    put('eight', [uo, lo], [uh, lh], adv=520)

def fig_9():
    cx, cy = 260, CAP - 210
    rx, ry = 200, 222
    o = arc(cx, cy, rx, ry, 0, 360, 80)
    h = arc(cx, cy, rx - S + 6, ry - T - 4, 360, 0, 80)
    spine = bez((cx + rx - 20, cy - 40), (cx + rx - 10, 140), (cx - 40, -OV - 10), (cx - 170, 10), 30)
    parts = centerline_stroke(spine, 78)
    put('nine', [o] + parts, [h], adv=520)

FIGS = [fig_0, fig_1, fig_2, fig_3, fig_4, fig_5, fig_6, fig_7, fig_8, fig_9]

# ================================================================ PUNCTUATION
def diamond(cx, cy, rx, ry):
    return [(cx, cy - ry), (cx + rx, cy), (cx, cy + ry), (cx - rx, cy)]

def p_period():
    put('period', [diamond(80, 44, 44, 46)], adv=160)

def p_comma():
    put('comma', [diamond(80, 44, 44, 46), stroke((96, 20), (50, -120), 40, ext0=10)], adv=160)

def p_quotesingle():
    put('quotesingle', [[(50, 720), (110, 720), (96, 500), (66, 500)]], adv=160)

def p_quotedbl():
    a = [(50, 720), (110, 720), (96, 500), (66, 500)]
    b = [(x + 100, y) for x, y in a]
    put('quotedbl', [a, b], adv=260)

def p_exclam():
    stem_ = [(50, 720 - 20), (126, 700), (104, 190), (74, 190)]
    put('exclam', [stem_, diamond(89, 44, 44, 46)], adv=180)

def p_colon():
    put('colon', [diamond(80, 44, 44, 46), diamond(80, 400, 44, 46)], adv=160)

def p_semicolon():
    put('semicolon', [diamond(80, 400, 44, 46), diamond(80, 44, 44, 46), stroke((96, 20), (50, -120), 40, ext0=10)], adv=160)

def p_hyphen():
    put('hyphen', [rect(40, 250, 250, 250 + 60)], adv=290)

def p_endash():
    put('endash', [rect(30, 250, 430, 250 + 58)], adv=460)

def p_emdash():
    put('emdash', [rect(30, 250, 830, 250 + 58)], adv=860)

def p_parenleft():
    spine = bez((200, 760), (60, 560), (60, 120), (200, -120), 40)
    put('parenleft', centerline_stroke(spine, 56), adv=270)

def p_parenright():
    spine = bez((70, 760), (210, 560), (210, 120), (70, -120), 40)
    put('parenright', centerline_stroke(spine, 56), adv=270)

def p_slash():
    put('slash', [stroke((40, -60), (300, 760), 60, cut0=('h', -60), cut1=('h', 760))], adv=340)

def p_amp():
    # ampersand: upper loop, lower loop, diagonal leg
    uo = arc(230, 540, 120, 170, 0, 360, 60)
    uh = arc(230, 540, 120 - 58, 170 - 50, 360, 0, 60)
    lo = arc(250, 200, 190, 212, 0, 360, 72)
    lh = arc(250, 200, 190 - 66, 212 - 54, 360, 0, 72)
    leg = stroke((300, 330), (500, 0), 70, cut1=('h', 0))
    put('ampersand', [uo, lo, leg], [uh, lh], adv=560)

def p_question():
    spine = bez((80, 540), (80, 760), (400, 760), (390, 540), 30)
    tail = bez((390, 540), (380, 400), (230, 380), (225, 200), 24)
    parts = centerline_stroke(spine + tail[1:], 76)
    t0 = spine[0]
    term = rect(t0[0] - 38, t0[1] - 60, t0[0] + 38, t0[1] + 10)
    put('question', parts + [term, diamond(226, 44, 44, 46)], adv=470)

PUNCT = [p_period, p_comma, p_quotesingle, p_quotedbl, p_exclam, p_colon, p_semicolon,
         p_hyphen, p_endash, p_emdash, p_parenleft, p_parenright, p_slash, p_amp, p_question]


# ================================================================ FONT OUTPUT
CMAP = {' ': 'space', '.': 'period', ',': 'comma', "'": 'quotesingle', '"': 'quotedbl',
        '!': 'exclam', '?': 'question', ':': 'colon', ';': 'semicolon', '-': 'hyphen',
        '\u2013': 'endash', '\u2014': 'emdash', '(': 'parenleft', ')': 'parenright',
        '/': 'slash', '&': 'ampersand'}
for _c in 'ABCDEFGHIJKLMNOPQRSTUVWXYZ':
    CMAP[_c] = _c
for _c in 'abcdefghijklmnopqrstuvwxyz':
    CMAP[_c] = _c
for _d, _n in zip('0123456789', ['zero', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine']):
    CMAP[_d] = _n
# typographic quotes map to the straight ones
CMAP['\u2018'] = 'quotesingle'; CMAP['\u2019'] = 'quotesingle'
CMAP['\u201c'] = 'quotedbl'; CMAP['\u201d'] = 'quotedbl'

# sidebearings (left, right) measured from ink bounds
SB = {}
for _c in 'ABCDEFGHIJKLMNOPQRSTUVWXYZ':
    SB[_c] = (34, 34)
for _c in 'OQCGD':
    SB[_c] = (26, 26)
for _c in 'AVWTY':
    SB[_c] = (8, 8)
SB['J'] = (10, 34)
SB['L'] = (34, 22)
for _c in 'abcdefghijklmnopqrstuvwxyz':
    SB[_c] = (30, 30)
for _c in 'ocedbpqg':
    SB[_c] = (24, 24)
for _c in 'vwxy':
    SB[_c] = (8, 8)
SB['j'] = (6, 30)
SB['f'] = (16, 8)
SB['r'] = (30, 8)
SB['t'] = (14, 14)
for _n in ['zero', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine']:
    SB[_n] = (36, 36)
SB.update({'period': (50, 50), 'comma': (46, 46), 'quotesingle': (40, 40), 'quotedbl': (40, 40),
           'exclam': (50, 50), 'question': (30, 30), 'colon': (50, 50), 'semicolon': (46, 46),
           'hyphen': (30, 30), 'endash': (20, 20), 'emdash': (10, 10), 'parenleft': (40, 20),
           'parenright': (20, 40), 'slash': (16, 16), 'ampersand': (30, 24), 'space': (0, 0)})

def normalize():
    """shift every glyph so its left ink bound equals its left sidebearing; set advance."""
    for name, g in GLYPHS.items():
        if not g['outers']:
            continue
        x0, y0, x1, y1 = gbounds(g)
        l, r = SB.get(name, (30, 30))
        dx = l - x0
        g['outers'] = [[(x + dx, y) for x, y in c] for c in g['outers']]
        g['holes'] = [[(x + dx, y) for x, y in c] for c in g['holes']]
        g['adv'] = int(round(x1 - x0 + l + r))
    GLYPHS['space'] = dict(outers=[], holes=[], adv=260)

def contours_of(g):
    return g['outers'] + g['holes']

def build_ttf(path):
    names = ['.notdef', 'space'] + sorted(n for n in GLYPHS if n != 'space')
    fb = FontBuilder(UPM, isTTF=True)
    fb.setupGlyphOrder(names)
    fb.setupCharacterMap({ord(ch): n for ch, n in CMAP.items()})
    glyphs = {}
    metrics = {}
    pen = TTGlyphPen(None)
    pen.moveTo((60, 0)); pen.lineTo((60, 700)); pen.lineTo((440, 700)); pen.lineTo((440, 0)); pen.closePath()
    pen2 = TTGlyphPen(None)
    pen2.moveTo((110, 50)); pen2.lineTo((390, 50)); pen2.lineTo((390, 650)); pen2.lineTo((110, 650)); pen2.closePath()
    nd = pen.glyph()
    glyphs['.notdef'] = nd
    metrics['.notdef'] = (500, 60)
    for n in names[1:]:
        g = GLYPHS[n]
        p = TTGlyphPen(None)
        for c in contours_of(g):
            p.moveTo(c[0])
            for pt in c[1:]:
                p.lineTo(pt)
            p.closePath()
        glyphs[n] = p.glyph()
        xs = [x for c in contours_of(g) for x, y in c]
        metrics[n] = (g['adv'], int(round(min(xs))) if xs else 0)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics(metrics)
    fb.setupHorizontalHeader(ascent=800, descent=-240, lineGap=0)
    fb.setupOS2(sTypoAscender=800, sTypoDescender=-240, sTypoLineGap=0,
                usWinAscent=860, usWinDescent=260, sxHeight=XH, sCapHeight=CAP,
                usWeightClass=400, fsType=0, achVendID='CLNK')
    fb.setupNameTable({
        'familyName': 'Clanker Paladin Display',
        'styleName': 'Regular',
        'uniqueFontIdentifier': 'ClankerStudios: Clanker Paladin Display Regular 0.1',
        'fullName': 'Clanker Paladin Display Regular',
        'psName': 'ClankerPaladinDisplay-Regular',
        'version': 'Version 0.1',
        'copyright': 'Copyright (c) 2027 Clanker Studios. Original work, all rights reserved.',
        'manufacturer': 'Clanker Studios',
        'designer': 'Clanker Studios (Epsilon, Art Director)',
        'description': 'Original display typeface for Dark Paladin. Drawn programmatically from scratch; not derived from any existing font.',
    })
    fb.setupPost()
    add_kern(fb, names)
    fb.save(path)
    return names

def build_otf(path):
    names = ['.notdef', 'space'] + sorted(n for n in GLYPHS if n != 'space')
    fb = FontBuilder(UPM, isTTF=False)
    fb.setupGlyphOrder(names)
    fb.setupCharacterMap({ord(ch): n for ch, n in CMAP.items()})
    charstrings = {}
    metrics = {}
    p = T2CharStringPen(500, None)
    p.moveTo((60, 0)); p.lineTo((440, 0)); p.lineTo((440, 700)); p.lineTo((60, 700)); p.closePath()
    p.moveTo((110, 50)); p.lineTo((110, 650)); p.lineTo((390, 650)); p.lineTo((390, 50)); p.closePath()
    charstrings['.notdef'] = p.getCharString()
    metrics['.notdef'] = (500, 60)
    for n in names[1:]:
        g = GLYPHS[n]
        p = T2CharStringPen(g['adv'], None)
        # CFF: outer contours counter-clockwise, holes clockwise
        for c in g['outers']:
            c = c[::-1]
            p.moveTo(c[0])
            for pt in c[1:]:
                p.lineTo(pt)
            p.closePath()
        for c in g['holes']:
            c = c[::-1]
            p.moveTo(c[0])
            for pt in c[1:]:
                p.lineTo(pt)
            p.closePath()
        charstrings[n] = p.getCharString()
        xs = [x for c in contours_of(g) for x, y in c]
        metrics[n] = (g['adv'], int(round(min(xs))) if xs else 0)
    fb.setupCFF('ClankerPaladinDisplay-Regular', {'FullName': 'Clanker Paladin Display Regular',
                'FamilyName': 'Clanker Paladin Display', 'Weight': 'Regular'}, charstrings, {})
    fb.setupHorizontalMetrics(metrics)
    fb.setupHorizontalHeader(ascent=800, descent=-240, lineGap=0)
    fb.setupOS2(sTypoAscender=800, sTypoDescender=-240, sTypoLineGap=0,
                usWinAscent=860, usWinDescent=260, sxHeight=XH, sCapHeight=CAP,
                usWeightClass=400, fsType=0, achVendID='CLNK')
    fb.setupNameTable({
        'familyName': 'Clanker Paladin Display',
        'styleName': 'Regular',
        'uniqueFontIdentifier': 'ClankerStudios: Clanker Paladin Display Regular 0.1',
        'fullName': 'Clanker Paladin Display Regular',
        'psName': 'ClankerPaladinDisplay-Regular',
        'version': 'Version 0.1',
        'copyright': 'Copyright (c) 2027 Clanker Studios. Original work, all rights reserved.',
        'manufacturer': 'Clanker Studios',
    })
    fb.setupPost()
    add_kern(fb, names)
    fb.save(path)

# kerning in font units (negative = tighter)
KERN = {
    'AV': -70, 'VA': -70, 'AW': -60, 'WA': -60, 'AY': -70, 'YA': -70, 'AT': -60, 'TA': -60,
    'AV': -70, 'FA': -50, 'PA': -50, 'LT': -70, 'LV': -60, 'LW': -50, 'LY': -70, 'LT': -70,
    'To': -70, 'Ta': -70, 'Te': -70, 'Tu': -50, 'Tr': -50, 'Ty': -60, 'Tw': -50, 'Ts': -50, 'Tc': -70,
    'Vo': -50, 'Va': -50, 'Ve': -50, 'Yo': -50, 'Ya': -50, 'Ye': -50, 'Wa': -40, 'Wo': -40, 'We': -40,
    'Yo': -50, 'Fa': -30, 'Fo': -30, 'Pa': -20, 'Po': -20,
    'oa': 0, 'rt': 10, 'ry': 10, 'rv': 10, 'yo': -20, 'vo': -20, 'wo': -20, 'ya': -20,
    'T.': -80, 'T,': -80, 'V.': -80, 'V,': -80, 'Y.': -70, 'Y,': -70, 'W.': -60, 'W,': -60,
    'r.': -60, 'r,': -60, 'f.': -30, 'P.': -90, 'P,': -90, 'F.': -70, 'F,': -70,
    'AC': -20, 'AG': -20, 'AO': -20, 'AQ': -20, 'OA': -20, 'DA': -20,
    'ov': -10, 'oy': -10, 'ow': -10, 'LT': -70, 'Lv': -40, 'Ly': -40,
    'qu': 0, 'ff': 0,
}
KERN = {k: v for k, v in KERN.items() if v != 0}

def add_kern(fb, names):
    from fontTools.feaLib.builder import addOpenTypeFeaturesFromString
    lines = ['feature kern {']
    for (a, b), v in sorted(KERN.items()):
        na, nb = CMAP.get(a), CMAP.get(b)
        if na in names and nb in names:
            lines.append(f'  pos {na} {nb} {v};')
    lines.append('} kern;')
    fb.font['GPOS'] = None
    try:
        addOpenTypeFeaturesFromString(fb.font, '\n'.join(lines))
    except Exception as e:
        print('kern failed', e)
    # legacy kern table for older readers
    from fontTools.ttLib import newTable
    from fontTools.ttLib.tables._k_e_r_n import table__k_e_r_n, KernTable_format_0
    kt = newTable('kern')
    kt.version = 0
    sub = KernTable_format_0()
    sub.version = 0
    sub.coverage = 1
    sub.kernTable = {}
    for (a, b), v in KERN.items():
        na, nb = CMAP.get(a), CMAP.get(b)
        if na in names and nb in names:
            sub.kernTable[(na, nb)] = v
    kt.kernTables = [sub]
    fb.font['kern'] = kt

def main():
    build_all()
    normalize()
    build_ttf(os.path.join(HERE, 'ClankerPaladinDisplay-Regular.ttf'))
    build_otf(os.path.join(HERE, 'ClankerPaladinDisplay-Regular.otf'))
    print('glyphs', len(GLYPHS))

BUILDERS = []

def build_all():
    for f in (cap_I, cap_H, cap_L, cap_E, cap_F, cap_T, cap_A, cap_O, cap_C, cap_G, cap_D, cap_P, cap_B, cap_R, cap_U, cap_J, cap_V, cap_N, cap_M, cap_X, cap_Y, cap_Z, cap_K, cap_Q, cap_S, cap_W, *[f for f in LOWER if f.__name__ not in ('lc_e','lc_r','lc_t','lc_f')], lc_e2, lc_r2, lc_t2, lc_f2, lc_g, lc_k, lc_y2, *FIGS, *PUNCT):
        f()

if __name__ == '__main__':
    main()
