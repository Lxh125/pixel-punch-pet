#!/usr/bin/env python3
"""
PixelPunchPet Original Asset Generator (100% stdlib Python, zero external dependencies).
Generates 100% original pixel art for Nova & Swarm Bots:
  - assets/       : 22 runtime transparent PNG sprites + app.ico (embedded by build.ps1)
  - assets-pack/  : Organized modding reference pack & overview sprite sheets
"""
import math
import shutil
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ASSETS_DIR = ROOT / "assets"
PACK_DIR = ROOT / "assets-pack"

# Unified Arcade Palette (matches Cinema.cs frozen palette)
INK = (15, 19, 28, 255)          # #0F131C deep obsidian outline
GOLD_HI = (254, 243, 199, 255)   # #FEF3C7 specular gold
GOLD_LT = (253, 224, 71, 255)    # #FDE047 bright crown gold
GOLD = (245, 158, 11, 255)       # #F59E0B primary gold
GOLD_DK = (217, 119, 6, 255)     # #D97706 shaded gold
CORAL_LT = (251, 146, 60, 255)   # #FB923C warm orange highlight
CORAL = (217, 119, 87, 255)      # #D97757 terracotta coral
CORAL_DK = (154, 52, 18, 255)    # #9A3412 deep coral shadow
ORANGE = (234, 88, 12, 255)      # #EA580C rich arcade orange
VISOR = (15, 23, 42, 255)        # #0F172A screen base
VISOR_HI = (30, 41, 59, 255)     # #1E293B screen subtle sheen
VISOR_GL = (51, 65, 85, 255)     # #334155 glass highlight
CYAN_HI = (186, 230, 253, 255)   # #BAE6FD ice cyan highlight
CYAN = (56, 189, 248, 255)       # #38BDF8 glowing cyan eye
MINT = (52, 211, 153, 255)       # #34D399 happy mint accent
RED_HI = (251, 113, 133, 255)    # #FB7185 neon coral-red
RED = (239, 68, 68, 255)         # #EF4444 fury / scream red
BLUSH = (244, 114, 182, 195)     # soft cheek blush
BRUISE = (88, 28, 135, 230)      # cartoon black-eye ring
WHITE = (255, 251, 235, 255)     # #FFFBEB warm white
SLATE_LT = (241, 245, 249, 255)  # #F1F5F9 titanium white
SLATE_MD = (203, 213, 225, 255)  # #CBD5E1 titanium mid
SLATE_DK = (100, 116, 139, 255)  # #64748B titanium shade
SUIT_LT = (59, 108, 196, 255)    # tech jacket highlight
SUIT = (37, 68, 138, 255)        # tech jacket primary navy
SUIT_DK = (23, 37, 84, 255)      # tech jacket deep shade
BAND = (253, 230, 138, 255)      # band-aid cream
BAND_MD = (217, 179, 112, 255)   # band-aid pad


class Canvas:
    """Minimal RGBA pixel buffer with crisp integer rasterization & PNG/ICO export."""

    def __init__(self, w, h, bg=(0, 0, 0, 0)):
        self.w = w
        self.h = h
        self.buf = bytearray(bytes(bg) * (w * h))

    def blend(self, x, y, c):
        if x < 0 or y < 0 or x >= self.w or y >= self.h:
            return
        sa = c[3]
        if sa == 0:
            return
        i = (y * self.w + x) * 4
        if sa == 255:
            self.buf[i] = c[0]
            self.buf[i + 1] = c[1]
            self.buf[i + 2] = c[2]
            self.buf[i + 3] = 255
            return
        da = self.buf[i + 3]
        inv = 255 - sa
        out_a = sa + (da * inv) // 255
        if out_a == 0:
            return
        self.buf[i] = (c[0] * sa + self.buf[i] * da * inv // 255) // out_a
        self.buf[i + 1] = (c[1] * sa + self.buf[i + 1] * da * inv // 255) // out_a
        self.buf[i + 2] = (c[2] * sa + self.buf[i + 2] * da * inv // 255) // out_a
        self.buf[i + 3] = out_a

    def px(self, x, y, c):
        self.blend(int(x), int(y), c)

    def rect(self, x0, y0, x1, y1, c):
        x0, x1 = max(0, int(x0)), min(self.w - 1, int(x1))
        y0, y1 = max(0, int(y0)), min(self.h - 1, int(y1))
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.blend(x, y, c)

    def ellipse(self, x0, y0, x1, y1, c):
        cx = (x0 + x1) * 0.5
        cy = (y0 + y1) * 0.5
        rx = max(0.5, (x1 - x0) * 0.5 + 0.35)
        ry = max(0.5, (y1 - y0) * 0.5 + 0.35)
        for y in range(max(0, int(math.floor(y0))), min(self.h, int(math.ceil(y1)) + 1)):
            dy = (y - cy) / ry
            dy2 = dy * dy
            if dy2 > 1.0:
                continue
            for x in range(max(0, int(math.floor(x0))), min(self.w, int(math.ceil(x1)) + 1)):
                dx = (x - cx) / rx
                if dx * dx + dy2 <= 1.0:
                    self.blend(x, y, c)

    def rounded_rect(self, x0, y0, x1, y1, r, fill, outline=None, width=1):
        for y in range(max(0, y0), min(self.h, y1 + 1)):
            for x in range(max(0, x0), min(self.w, x1 + 1)):
                dx = max(x0 + r - x, 0, x - (x1 - r))
                dy = max(y0 + r - y, 0, y - (y1 - r))
                dist = math.hypot(dx, dy)
                if dist <= r + 0.25:
                    if outline and (
                        x < x0 + width or x > x1 - width or y < y0 + width or y > y1 - width or dist > r - width + 0.25
                    ):
                        self.blend(x, y, outline)
                    elif fill:
                        self.blend(x, y, fill)

    def polygon(self, pts, c):
        ys = [p[1] for p in pts]
        min_y = max(0, int(math.floor(min(ys))))
        max_y = min(self.h - 1, int(math.ceil(max(ys))))
        n = len(pts)
        for y in range(min_y, max_y + 1):
            sy = y + 0.5
            xs = []
            for i in range(n):
                x1, y1 = pts[i]
                x2, y2 = pts[(i + 1) % n]
                if (y1 <= sy < y2) or (y2 <= sy < y1):
                    xs.append(x1 + (sy - y1) * (x2 - x1) / (y2 - y1))
            xs.sort()
            for i in range(0, len(xs) - 1, 2):
                sx0 = max(0, int(math.floor(xs[i])))
                sx1 = min(self.w - 1, int(math.ceil(xs[i + 1])))
                for x in range(sx0, sx1 + 1):
                    self.blend(x, y, c)

    def line(self, x0, y0, x1, y1, c, thick=1):
        steps = max(1, int(max(abs(x1 - x0), abs(y1 - y0)) * 2))
        rad = thick * 0.5
        for s in range(steps + 1):
            t = s / steps
            px_x = x0 + (x1 - x0) * t
            px_y = y0 + (y1 - y0) * t
            if thick <= 1:
                self.blend(int(round(px_x)), int(round(px_y)), c)
            else:
                for oy in range(-int(math.ceil(rad)), int(math.ceil(rad)) + 1):
                    for ox in range(-int(math.ceil(rad)), int(math.ceil(rad)) + 1):
                        if ox * ox + oy * oy <= rad * rad + 0.2:
                            self.blend(int(round(px_x + ox)), int(round(px_y + oy)), c)

    def resize_nn(self, new_w, new_h):
        out = Canvas(new_w, new_h)
        sb = self.buf
        db = out.buf
        sw, sh = self.w, self.h
        for y in range(new_h):
            sy = (y * sh) // new_h
            row_s = sy * sw * 4
            row_d = y * new_w * 4
            for x in range(new_w):
                sx = (x * sw) // new_w
                si = row_s + sx * 4
                di = row_d + x * 4
                db[di:di + 4] = sb[si:si + 4]
        return out

    def paste(self, src, dx, dy):
        for y in range(src.h):
            ty = dy + y
            if ty < 0 or ty >= self.h:
                continue
            for x in range(src.w):
                tx = dx + x
                if tx < 0 or tx >= self.w:
                    continue
                si = (y * src.w + x) * 4
                a = src.buf[si + 3]
                if a:
                    self.blend(tx, ty, (src.buf[si], src.buf[si + 1], src.buf[si + 2], a))

    def to_png_bytes(self):
        def chunk(tag, data):
            return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

        raw = bytearray()
        stride = self.w * 4
        for y in range(self.h):
            raw.append(0)
            raw.extend(self.buf[y * stride:(y + 1) * stride])
        ihdr = struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0)
        return (
            b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", ihdr)
            + chunk(b"IDAT", zlib.compress(bytes(raw), 9))
            + chunk(b"IEND", b"")
        )

    def save_png(self, path):
        Path(path).write_bytes(self.to_png_bytes())


def save_ico(base_canvas, path, sizes=(16, 32, 48, 64, 128, 256)):
    """Save multi-resolution PNG-encoded Windows .ico file."""
    blobs = []
    for sz in sizes:
        blobs.append((sz, base_canvas.resize_nn(sz, sz).to_png_bytes()))
    header = struct.pack("<HHH", 0, 1, len(blobs))
    offset = 6 + 16 * len(blobs)
    entries = bytearray()
    payload = bytearray()
    for sz, png in blobs:
        dim = 0 if sz >= 256 else sz
        entries.extend(struct.pack("<BBBBHHII", dim, dim, 0, 0, 1, 32, len(png), offset))
        payload.extend(png)
        offset += len(png)
    Path(path).write_bytes(header + bytes(entries) + bytes(payload))


# Tiny crisp 3x5 pixel bitmap font for sprite-sheet headers & labels
FONT_3X5 = {
    "A": ["010", "101", "111", "101", "101"], "B": ["110", "101", "110", "101", "110"],
    "C": ["011", "100", "100", "100", "011"], "D": ["110", "101", "101", "101", "110"],
    "E": ["111", "100", "110", "100", "111"], "F": ["111", "100", "110", "100", "100"],
    "G": ["011", "100", "101", "101", "011"], "H": ["101", "101", "111", "101", "101"],
    "I": ["111", "010", "010", "010", "111"], "J": ["001", "001", "001", "101", "010"],
    "K": ["101", "101", "110", "101", "101"], "L": ["100", "100", "100", "100", "111"],
    "M": ["101", "111", "111", "101", "101"], "N": ["110", "101", "101", "101", "101"],
    "O": ["010", "101", "101", "101", "010"], "P": ["110", "101", "110", "100", "100"],
    "Q": ["010", "101", "101", "111", "001"], "R": ["110", "101", "110", "101", "101"],
    "S": ["011", "100", "010", "001", "110"], "T": ["111", "010", "010", "010", "010"],
    "U": ["101", "101", "101", "101", "111"], "V": ["101", "101", "101", "101", "010"],
    "W": ["101", "101", "111", "111", "101"], "X": ["101", "101", "010", "101", "101"],
    "Y": ["101", "101", "010", "010", "010"], "Z": ["111", "001", "010", "100", "111"],
    "0": ["111", "101", "101", "101", "111"], "1": ["010", "110", "010", "010", "111"],
    "2": ["110", "001", "010", "100", "111"], "3": ["110", "001", "010", "001", "110"],
    "4": ["101", "101", "111", "001", "001"], "5": ["111", "100", "110", "001", "110"],
    "6": ["011", "100", "111", "101", "111"], "7": ["111", "001", "010", "010", "010"],
    "8": ["111", "101", "111", "101", "111"], "9": ["111", "101", "111", "001", "110"],
    "-": ["000", "000", "111", "000", "000"], ".": ["000", "000", "000", "000", "010"],
    "_": ["000", "000", "000", "000", "111"], ":": ["000", "010", "000", "010", "000"],
    "/": ["001", "001", "010", "100", "100"], "&": ["010", "101", "010", "101", "011"],
    "(": ["010", "100", "100", "100", "010"], ")": ["010", "001", "001", "001", "010"],
    " ": ["000", "000", "000", "000", "000"],
}


def draw_text(canvas, x, y, text, color, scale=2):
    cx = x
    for ch in text.upper():
        glyph = FONT_3X5.get(ch, FONT_3X5[" "])
        for ry, row in enumerate(glyph):
            for rx, bit in enumerate(row):
                if bit == "1":
                    canvas.rect(cx + rx * scale, y + ry * scale, cx + (rx + 1) * scale - 1, y + (ry + 1) * scale - 1, color)
        cx += 4 * scale


def draw_suit(c, fawning=False):
    """Draw Nova's original navy tech-jacket torso (y=34..51) with V-collar covering neck."""
    c.rect(9, 34, 34, 48, INK)
    # Shoulder pads (terracotta + gold)
    c.rect(5, 35, 11, 44, INK)
    c.rect(6, 36, 10, 42, CORAL)
    c.rect(6, 36, 10, 38, GOLD)
    c.rect(32, 35, 38, 44, INK)
    c.rect(33, 36, 37, 42, CORAL)
    c.rect(33, 36, 37, 38, GOLD)

    # Jacket body shading
    c.rect(11, 35, 32, 46, SUIT)
    c.rect(11, 35, 15, 45, SUIT_LT)
    c.rect(28, 36, 32, 46, SUIT_DK)
    # Crisp collar & inner glowing V lapel
    c.rect(12, 34, 31, 35, INK)
    c.rect(13, 35, 30, 36, CYAN_HI)
    c.rect(16, 36, 27, 37, CYAN)
    c.rect(19, 37, 24, 39, WHITE)
    # Chest glowing core badge
    c.rect(18, 40, 25, 45, INK)
    c.rect(19, 41, 24, 44, SUIT_DK)
    c.rect(20, 41, 23, 43, CYAN)
    c.px(20, 41, WHITE)
    # Belt trim
    c.rect(11, 46, 32, 47, INK)
    c.rect(14, 46, 29, 46, GOLD)
    # Sturdy boots
    c.rect(10, 47, 19, 51, INK)
    c.rect(12, 48, 17, 50, SLATE_DK)
    c.rect(12, 48, 17, 48, SLATE_MD)
    c.rect(24, 47, 33, 51, INK)
    c.rect(26, 48, 31, 50, SLATE_DK)
    c.rect(26, 48, 31, 48, SLATE_MD)

    if fawning:
        for hx in (12, 25):
            c.rect(hx, 40, hx + 6, 45, INK)
            c.rect(hx + 1, 41, hx + 5, 44, GOLD_LT)
            c.rect(hx + 1, 43, hx + 5, 44, CORAL_LT)


def draw_crown(c, dx=0, dy=0, tilt=0):
    """Draw Nova's iconic 3-peak golden pixel crown cleanly in y=1..13."""
    crown_ink = [
        (8 + dx, 13 + dy),
        (5 + dx, 4 + dy + tilt),
        (7 + dx, 4 + dy + tilt),
        (15 + dx, 9 + dy),
        (21 + dx, 1 + dy),
        (22 + dx, 1 + dy),
        (28 + dx, 9 + dy),
        (36 + dx, 4 + dy - tilt),
        (38 + dx, 4 + dy - tilt),
        (35 + dx, 13 + dy),
    ]
    c.polygon(crown_ink, INK)

    crown_fill = [
        (10 + dx, 12 + dy),
        (8 + dx, 6 + dy + tilt),
        (15 + dx, 10 + dy),
        (21 + dx, 3 + dy),
        (22 + dx, 3 + dy),
        (28 + dx, 10 + dy),
        (35 + dx, 6 + dy - tilt),
        (33 + dx, 12 + dy),
    ]
    c.polygon(crown_fill, GOLD)

    # Crown bright highlights & center cyan jewel
    c.rect(11 + dx, 11 + dy, 32 + dx, 12 + dy, GOLD_DK)
    c.rect(13 + dx, 10 + dy, 28 + dx, 11 + dy, GOLD_LT)
    c.rect(20 + dx, 5 + dy, 22 + dx, 8 + dy, GOLD_LT)
    c.px(21 + dx, 4 + dy, GOLD_HI)
    c.rect(20 + dx, 10 + dy, 23 + dx, 12 + dy, INK)
    c.rect(21 + dx, 10 + dy, 22 + dx, 11 + dy, CYAN)
    c.px(21 + dx, 10 + dy, WHITE)


def draw_nova_head(mode="happy", with_suit=False):
    """Render Nova's head (and optional suit) on 44x52 logical pixel canvas."""
    c = Canvas(44, 52)
    dx = 0
    dy = 0
    squish_x = 0
    squish_y = 0
    crown_tilt = 0

    if mode == "impact-r":
        dx = 2
        squish_x = -2
        crown_tilt = 1
    elif mode == "impact-l":
        dx = -2
        squish_x = -2
        crown_tilt = -1
    elif mode == "impact-up":
        dy = 3
        squish_y = -2
    elif mode == "blackeye":
        crown_tilt = 1

    # Neck connector (tucks cleanly behind rig-suit.png collar at y=34..38)
    c.rect(18 + dx, 33 + dy, 25 + dx, 38 + dy, INK)
    c.rect(19 + dx, 33 + dy, 24 + dx, 37 + dy, SLATE_DK)

    # Rounded Helmet Shell (y=11..35)
    x0 = 4 + dx - squish_x
    x1 = 39 + dx + squish_x
    y0 = 11 + dy - squish_y
    y1 = 35 + dy

    # Side ear pods (solidly attached to helmet shell)
    c.rect(x0 - 2, 19 + dy, x0 + 2, 27 + dy, INK)
    c.rect(x0 - 1, 20 + dy, x0 + 1, 26 + dy, CORAL)
    c.rect(x0 - 1, 20 + dy, x0, 22 + dy, GOLD_LT)
    c.rect(x1 - 2, 19 + dy, x1 + 2, 27 + dy, INK)
    c.rect(x1 - 1, 20 + dy, x1 + 1, 26 + dy, CORAL)
    c.rect(x1, 20 + dy, x1 + 1, 22 + dy, GOLD_LT)

    # Helmet outer ink + layered warm gold-to-coral shading
    c.ellipse(x0, y0, x1, y1, INK)
    c.ellipse(x0 + 2, y0 + 2, x1 - 2, y1 - 2, CORAL_DK)
    c.ellipse(x0 + 2, y0 + 2, x1 - 2, y1 - 3, CORAL)
    c.ellipse(x0 + 2, y0 + 2, x1 - 2, y1 - 5, GOLD)
    c.ellipse(x0 + 4, y0 + 2, x1 - 4, y0 + 10, GOLD_LT)

    # Glossy Obsidian Visor (x=8..35, y=16..30)
    vx0 = x0 + 4
    vx1 = x1 - 4
    vy0 = 16 + dy - (squish_y // 2)
    vy1 = 30 + dy
    c.rect(vx0 + 2, vy0 - 1, vx1 - 2, vy1 + 1, INK)
    c.rect(vx0, vy0 + 1, vx1, vy1 - 1, INK)
    c.rect(vx0 + 1, vy0, vx1 - 1, vy1, VISOR)
    c.rect(vx0 + 2, vy0 + 1, vx0 + 7, vy0 + 2, VISOR_HI)
    c.rect(vx0 + 3, vy0 + 1, vx0 + 5, vy0 + 1, VISOR_GL)
    c.rect(17 + dx, y1 - 3, 26 + dx, y1 - 3, GOLD_HI)

    # Golden Crown cleanly above y=13
    draw_crown(c, dx=dx, dy=dy - squish_y, tilt=crown_tilt)

    # Expressive face on visor
    lx = 15 + dx
    rx = 28 + dx
    ey = 21 + dy

    if mode == "happy":
        for ex in (lx, rx):
            c.rect(ex - 2, ey + 1, ex - 1, ey + 2, CYAN)
            c.rect(ex - 1, ey - 1, ex + 1, ey, CYAN_HI)
            c.rect(ex + 1, ey + 1, ex + 2, ey + 2, CYAN)
        c.rect(lx - 4, ey + 4, lx - 2, ey + 5, BLUSH)
        c.rect(rx + 2, ey + 4, rx + 4, ey + 5, BLUSH)
        c.rect(19 + dx, ey + 5, 24 + dx, ey + 6, WHITE)
        c.px(18 + dx, ey + 4, WHITE)
        c.px(25 + dx, ey + 4, WHITE)

    elif mode == "fawning":
        for ex in (lx, rx):
            c.rect(ex - 2, ey - 2, ex + 2, ey + 2, CYAN)
            c.rect(ex - 1, ey - 1, ex + 1, ey + 1, CYAN_HI)
            c.rect(ex - 2, ey - 2, ex - 1, ey - 1, WHITE)
            c.px(ex + 1, ey + 1, WHITE)
        c.rect(lx - 4, ey + 4, lx - 2, ey + 5, BLUSH)
        c.rect(rx + 2, ey + 4, rx + 4, ey + 5, BLUSH)
        c.rect(19 + dx, ey + 5, 24 + dx, ey + 6, WHITE)
        c.rect(rx + 4, ey - 4, rx + 5, ey - 2, CYAN)
        c.px(rx + 4, ey - 4, WHITE)

    elif mode == "laughing":
        for ex in (lx, rx):
            c.rect(ex - 2, ey, ex - 1, ey + 1, CYAN)
            c.rect(ex - 1, ey - 2, ex + 1, ey - 1, CYAN_HI)
            c.rect(ex + 1, ey, ex + 2, ey + 1, CYAN)
        c.rect(lx - 4, ey + 3, lx - 2, ey + 4, BLUSH)
        c.rect(rx + 2, ey + 3, rx + 4, ey + 4, BLUSH)
        c.rect(18 + dx, ey + 3, 25 + dx, ey + 7, RED_HI)
        c.rect(19 + dx, ey + 3, 24 + dx, ey + 4, WHITE)

    elif mode == "surprised":
        for ex in (lx, rx):
            c.rect(ex - 2, ey - 2, ex + 1, ey + 2, CYAN)
            c.rect(ex - 1, ey - 1, ex, ey + 1, WHITE)
        c.rect(20 + dx, ey + 4, 23 + dx, ey + 7, RED_HI)
        c.rect(21 + dx, ey + 5, 22 + dx, ey + 6, CORAL_DK)

    elif mode == "hysterical":
        for ex in (lx, rx):
            c.rect(ex - 3, ey - 2, ex + 2, ey + 2, WHITE)
            c.rect(ex - 1, ey - 1, ex, ey + 1, INK)
            c.px(ex - 2, ey - 2, CYAN_HI)
        c.rect(17 + dx, ey + 3, 26 + dx, ey + 8, RED)
        c.rect(18 + dx, ey + 3, 25 + dx, ey + 4, WHITE)
        c.rect(19 + dx, ey + 6, 24 + dx, ey + 8, RED_HI)
        c.rect(2, 17 + dy, 3, 20 + dy, CYAN_HI)
        c.rect(40, 17 + dy, 41, 20 + dy, CYAN_HI)

    elif mode == "furious":
        c.rect(lx - 3, ey - 2, lx, ey - 1, RED)
        c.rect(lx - 2, ey - 1, lx + 2, ey + 1, RED_HI)
        c.rect(lx, ey, lx + 2, ey + 1, GOLD_LT)
        c.rect(rx, ey - 2, rx + 3, ey - 1, RED)
        c.rect(rx - 2, ey - 1, rx + 2, ey + 1, RED_HI)
        c.rect(rx - 2, ey, rx, ey + 1, GOLD_LT)
        c.rect(17 + dx, ey + 4, 26 + dx, ey + 7, WHITE)
        for tx in (19, 21, 23):
            c.rect(tx + dx, ey + 4, tx + dx, ey + 7, INK)
        c.rect(31 + dx, 14 + dy, 34 + dx, 15 + dy, RED)
        c.rect(32 + dx, 13 + dy, 33 + dx, 16 + dy, RED_HI)

    elif mode == "confused":
        c.rect(lx - 2, ey - 2, lx + 1, ey + 2, CYAN)
        c.px(lx - 1, ey - 1, WHITE)
        c.rect(rx - 2, ey, rx + 2, ey + 1, CYAN)
        c.rect(rx - 2, ey - 2, rx + 2, ey - 2, GOLD_LT)
        c.rect(18 + dx, ey + 5, 22 + dx, ey + 6, WHITE)
        c.rect(22 + dx, ey + 4, 25 + dx, ey + 5, WHITE)

    elif mode == "blackeye":
        c.ellipse(lx - 4, ey - 3, lx + 4, ey + 4, BRUISE)
        for ex in (lx, rx):
            for k in range(-2, 3):
                c.px(ex + k, ey + k, WHITE)
                c.px(ex + k, ey - k, WHITE)
        c.rect(18 + dx, ey + 5, 20 + dx, ey + 6, WHITE)
        c.rect(21 + dx, ey + 6, 22 + dx, ey + 7, WHITE)
        c.rect(23 + dx, ey + 5, 25 + dx, ey + 6, WHITE)
        c.rect(27 + dx, 14 + dy, 33 + dx, 17 + dy, INK)
        c.rect(28 + dx, 15 + dy, 32 + dx, 16 + dy, BAND)
        c.px(30 + dx, 15 + dy, BAND_MD)
        c.px(30 + dx, 16 + dy, BAND_MD)

    elif mode in ("impact-r", "impact-l", "impact-up"):
        c.rect(lx - 2, ey - 2, lx, ey - 1, WHITE)
        c.rect(lx, ey, lx + 1, ey, GOLD_LT)
        c.rect(lx - 2, ey + 1, lx, ey + 2, WHITE)
        c.rect(rx, ey - 2, rx + 2, ey - 1, WHITE)
        c.rect(rx - 1, ey, rx, ey, GOLD_LT)
        c.rect(rx, ey + 1, rx + 2, ey + 2, WHITE)
        c.rect(18 + dx, ey + 4, 25 + dx, ey + 6, RED_HI)
        c.rect(19 + dx, ey + 4, 24 + dx, ey + 5, WHITE)
        if mode == "impact-up":
            c.rect(lx - 4, ey + 3, lx - 1, ey + 5, RED_HI)
            c.rect(rx + 1, ey + 3, rx + 4, ey + 5, RED_HI)

    if with_suit:
        draw_suit(c, fawning=(mode == "fawning"))

    return c


def draw_rig_suit():
    c = Canvas(44, 52)
    draw_suit(c, fawning=False)
    return c


def draw_swarm_bot(variant="fighter"):
    """Original Titanium + Terracotta Swarm Bot (matches QueueSlap aesthetic)."""
    c = Canvas(44, 44)
    c.rect(21, 1, 22, 5, INK)
    c.rect(20, 0, 23, 3, INK)
    c.rect(21, 1, 22, 2, MINT if variant == "happy" else CORAL_LT)

    if variant == "kicker":
        c.rect(10, 32, 18, 40, INK)
        c.rect(11, 33, 17, 39, SLATE_DK)
        c.rect(24, 29, 41, 38, INK)
        c.rect(25, 30, 36, 36, SLATE_LT)
        c.rect(35, 30, 40, 37, CORAL_LT)
        c.rect(38, 28, 43, 31, GOLD_LT)
        c.rect(39, 32, 43, 36, CORAL)
        c.rect(41, 33, 43, 34, WHITE)
    else:
        ly = 33 if variant != "happy" else 31
        for lx in (11, 25):
            c.rect(lx, ly, lx + 7, ly + 9, INK)
            c.rect(lx + 1, ly + 1, lx + 6, ly + 5, SLATE_DK)
            c.rect(lx + 1, ly + 6, lx + 6, ly + 8, SLATE_LT)

    c.rect(10, 21, 33, 35, INK)
    c.rect(12, 23, 31, 33, SLATE_LT)
    c.rect(12, 30, 31, 33, SLATE_MD)
    c.rect(17, 25, 26, 31, INK)
    c.rect(18, 26, 25, 30, VISOR)
    c.rect(19, 27, 24, 29, CYAN if variant != "kicker" else GOLD_LT)

    if variant == "happy":
        for ax in (3, 33):
            c.rect(ax, 13, ax + 7, 26, INK)
            c.rect(ax + 1, 14, ax + 6, 24, CORAL)
            c.rect(ax + 1, 14, ax + 6, 17, GOLD_LT)
    else:
        for ax in (4, 33):
            c.rect(ax, 22, ax + 6, 31, INK)
            c.rect(ax + 1, 23, ax + 5, 29, CORAL)
            c.rect(ax + 1, 23, ax + 5, 25, CORAL_LT)

    c.rect(6, 5, 37, 22, INK)
    c.rect(8, 7, 35, 20, SLATE_LT)
    c.rect(14, 6, 29, 8, CORAL)
    c.rect(10, 10, 33, 19, INK)
    c.rect(11, 11, 32, 18, VISOR)
    c.rect(12, 11, 15, 12, VISOR_GL)

    if variant == "happy":
        for ex in (16, 27):
            c.rect(ex - 2, 15, ex - 1, 16, MINT)
            c.rect(ex - 1, 13, ex + 1, 14, CYAN_HI)
            c.rect(ex + 1, 15, ex + 2, 16, MINT)
    elif variant == "kicker":
        c.rect(14, 13, 19, 15, GOLD_LT)
        c.rect(16, 15, 19, 16, CORAL_LT)
        c.rect(24, 13, 29, 15, GOLD_LT)
        c.rect(24, 15, 27, 16, CORAL_LT)
    else:
        c.rect(8, 8, 35, 9, CORAL)
        c.rect(18, 8, 25, 9, GOLD_HI)
        for ex in (15, 26):
            c.rect(ex, 12, ex + 2, 16, CYAN)
            c.px(ex, 12, WHITE)

    return c


def draw_glove():
    c = Canvas(44, 44)
    c.rect(11, 31, 32, 42, INK)
    c.rect(13, 33, 30, 40, SLATE_LT)
    c.rect(13, 36, 30, 38, SLATE_MD)
    c.rect(13, 39, 30, 40, SUIT)

    c.ellipse(4, 3, 41, 35, INK)
    c.ellipse(6, 5, 39, 33, CORAL_DK)
    c.ellipse(6, 5, 38, 31, ORANGE)
    c.ellipse(8, 6, 35, 27, CORAL_LT)
    c.rect(13, 9, 23, 12, GOLD_HI)
    c.rect(11, 11, 15, 14, GOLD_LT)

    c.ellipse(2, 18, 17, 33, INK)
    c.ellipse(4, 20, 15, 31, ORANGE)
    c.ellipse(5, 21, 13, 27, CORAL_LT)
    return c


def draw_hitspark():
    c = Canvas(44, 44)
    cx, cy = 22.0, 22.0

    def star_poly(outer_r, inner_r, points=8, rot_deg=0.0):
        pts = []
        for i in range(points * 2):
            ang = math.radians(rot_deg + i * 180.0 / points)
            r = outer_r if i % 2 == 0 else inner_r
            pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
        return pts

    c.polygon(star_poly(21, 8, 8, 0), CORAL_DK)
    c.polygon(star_poly(19, 7, 8, 0), (249, 115, 22, 255))
    c.polygon(star_poly(15, 6, 8, 22.5), GOLD_LT)
    c.polygon(star_poly(10, 4.5, 8, 0), WHITE)
    c.ellipse(18, 18, 26, 26, WHITE)
    return c


def draw_star_icon():
    c = Canvas(44, 44)
    cx, cy = 22, 22
    for i in range(12):
        ang = math.radians(i * 30.0)
        r = 18 if i % 2 == 0 else 15
        c.line(cx, cy, cx + r * math.cos(ang), cy + r * math.sin(ang), CORAL, thick=3)
    c.ellipse(16, 16, 28, 28, CORAL_LT)
    c.ellipse(19, 19, 25, 25, GOLD_HI)
    return c


def draw_app_icon():
    c = Canvas(64, 64)
    c.rounded_rect(2, 2, 61, 61, 13, INK, outline=CORAL, width=3)
    c.rounded_rect(6, 6, 57, 57, 10, (24, 33, 56, 255))
    c.ellipse(10, 10, 53, 53, (35, 49, 82, 255))
    face = draw_nova_head("happy", with_suit=True)
    # Place 44x52 sprite centered inside 64x64 badge
    c.paste(face, 10, 6)
    return c


def build_overview_sheet(entries, title, out_path, cols=5, cell_w=172, cell_h=204):
    rows = (len(entries) + cols - 1) // cols
    pad = 20
    header_h = 54
    w = cols * cell_w + pad * 2
    h = header_h + rows * cell_h + pad * 2
    sheet = Canvas(w, h, bg=INK)
    sheet.rect(0, 0, w - 1, header_h - 5, (24, 29, 44, 255))
    sheet.rect(0, header_h - 4, w - 1, header_h - 3, CORAL)
    draw_text(sheet, pad, 17, title, GOLD_HI, scale=3)

    for idx, (label, sprite_canvas) in enumerate(entries):
        r, col = divmod(idx, cols)
        x0 = pad + col * cell_w
        y0 = header_h + pad + r * cell_h
        sheet.rounded_rect(x0 + 6, y0 + 6, x0 + cell_w - 6, y0 + cell_h - 6, 10, (22, 27, 40, 255), outline=VISOR_GL, width=1)
        # Fit sprite cleanly at 3x logical scale
        tw = sprite_canvas.w * 3
        th = sprite_canvas.h * 3
        if tw > cell_w - 28 or th > cell_h - 44:
            tw = sprite_canvas.w * 2
            th = sprite_canvas.h * 2
        scaled = sprite_canvas.resize_nn(tw, th)
        sheet.paste(scaled, x0 + (cell_w - tw) // 2, y0 + 14 + (cell_h - 44 - th) // 2)
        lbl_w = len(label) * 8
        draw_text(sheet, x0 + (cell_w - lbl_w) // 2, y0 + cell_h - 24, label, SLATE_MD, scale=2)

    sheet.save_png(out_path)


def main():
    ASSETS_DIR.mkdir(parents=True, exist_ok=True)
    for old in list(ASSETS_DIR.glob("*.png")) + list(ASSETS_DIR.glob("*.ico")):
        old.unlink()

    generated = {}

    # 1. Full idle expressions (with suit) -> 176x208
    idle_modes = ("fawning", "happy", "laughing", "confused")
    for mode in idle_modes:
        sp = draw_nova_head(mode, with_suit=True)
        name = f"expr-{mode}.png"
        sp.resize_nn(176, 208).save_png(ASSETS_DIR / name)
        generated[name] = sp

    # 2. Fixed torso/suit layer -> 176x208
    suit_sp = draw_rig_suit()
    suit_sp.resize_nn(176, 208).save_png(ASSETS_DIR / "rig-suit.png")
    generated["rig-suit.png"] = suit_sp

    # 3. Separated head expressions & impact frames -> 176x208
    head_modes = (
        "happy", "fawning", "furious", "surprised",
        "hysterical", "blackeye", "confused",
        "impact-r", "impact-l", "impact-up",
    )
    for mode in head_modes:
        sp = draw_nova_head(mode, with_suit=False)
        name = f"head-{mode}.png"
        sp.resize_nn(176, 208).save_png(ASSETS_DIR / name)
        generated[name] = sp

    # 4. Swarm Bots, Boxing Glove, FX -> 176x176
    props = {
        "bot-fighter.png": draw_swarm_bot("fighter"),
        "bot-happy.png": draw_swarm_bot("happy"),
        "bot-kicker.png": draw_swarm_bot("kicker"),
        "glove-orange.png": draw_glove(),
        "fx-hitspark.png": draw_hitspark(),
        "fx-star.png": draw_star_icon(),
    }
    for name, sp in props.items():
        sp.resize_nn(176, 176).save_png(ASSETS_DIR / name)
        generated[name] = sp

    # 5. App Icon (PNG + multi-size ICO)
    icon_sp = draw_app_icon()
    icon_sp.resize_nn(256, 256).save_png(ASSETS_DIR / "app-icon.png")
    save_ico(icon_sp, ASSETS_DIR / "app.ico")
    generated["app-icon.png"] = icon_sp

    # 6. Rebuild clean, 100% original modding asset pack
    if PACK_DIR.exists():
        shutil.rmtree(PACK_DIR)
    (PACK_DIR / "01_overview_sheets").mkdir(parents=True, exist_ok=True)
    (PACK_DIR / "02_idle_expressions").mkdir(parents=True, exist_ok=True)
    (PACK_DIR / "03_combat_heads").mkdir(parents=True, exist_ok=True)
    (PACK_DIR / "04_props_and_fx").mkdir(parents=True, exist_ok=True)

    idle_files = [f"expr-{m}.png" for m in idle_modes]
    head_files = [f"head-{m}.png" for m in head_modes]
    prop_files = [
        "rig-suit.png", "glove-orange.png", "fx-hitspark.png", "fx-star.png",
        "bot-fighter.png", "bot-happy.png", "bot-kicker.png", "app-icon.png", "app.ico",
    ]
    for f in idle_files:
        shutil.copy2(ASSETS_DIR / f, PACK_DIR / "02_idle_expressions" / f)
    for f in head_files:
        shutil.copy2(ASSETS_DIR / f, PACK_DIR / "03_combat_heads" / f)
    for f in prop_files:
        shutil.copy2(ASSETS_DIR / f, PACK_DIR / "04_props_and_fx" / f)

    build_overview_sheet(
        [(f.replace(".png", ""), generated[f]) for f in idle_files + head_files],
        "PIXELPUNCHPET NOVA EXPRESSIONS",
        PACK_DIR / "01_overview_sheets" / "01_nova_expressions_sheet.png",
        cols=5,
    )
    build_overview_sheet(
        [(f.replace(".png", ""), generated[f]) for f in prop_files if f.endswith(".png")],
        "PIXELPUNCHPET BOTS GLOVE & FX",
        PACK_DIR / "01_overview_sheets" / "02_props_and_fx_sheet.png",
        cols=4,
    )

    print(f"Generated {len(list(ASSETS_DIR.glob('*')))} runtime assets and clean assets-pack/.")


if __name__ == "__main__":
    main()
