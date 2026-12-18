from __future__ import annotations

import math
from pathlib import Path
from PIL import Image, ImageDraw, ImageEnhance, ImageFont


ROOT = Path(__file__).resolve().parents[1]
ART_DIR = ROOT / "Assets" / "Resources" / "Art"
DOCS_DIR = ROOT / "Docs"

ART_DIR.mkdir(parents=True, exist_ok=True)
DOCS_DIR.mkdir(parents=True, exist_ok=True)

PALETTE = {
    "ink": "#071225",
    "navy": "#101d3f",
    "blue": "#19365b",
    "blue_hi": "#2b6b76",
    "teal": "#3d9f93",
    "teal_hi": "#8bd8c7",
    "bone": "#f0dfbd",
    "bone_hi": "#fff5dc",
    "bone_shadow": "#bfae91",
    "copper": "#b96c43",
    "brass": "#d69a4d",
    "gold": "#f0bd58",
    "gold_hi": "#ffe293",
    "crimson": "#8f2f45",
    "red": "#cf4d55",
    "red_hi": "#f27a73",
    "verdigris": "#4c8a73",
    "moss": "#2f6958",
    "ember": "#de5c37",
    "white": "#ffffff",
}


def rgba(value: str, alpha: int = 255) -> tuple[int, int, int, int]:
    value = value.lstrip("#")
    return int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16), alpha


P = {key: rgba(value) for key, value in PALETTE.items()}


def new_sprite(width: int, height: int) -> tuple[Image.Image, ImageDraw.ImageDraw]:
    image = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image)


def poly(draw: ImageDraw.ImageDraw, points: list[tuple[int, int]], fill, outline=None, width: int = 1) -> None:
    draw.polygon(points, fill=fill)
    if outline:
        draw.line(points + [points[0]], fill=outline, width=width, joint="curve")


def rect(draw: ImageDraw.ImageDraw, box, fill, outline=None, width: int = 1) -> None:
    draw.rectangle(box, fill=fill, outline=outline, width=width)


def line(draw: ImageDraw.ImageDraw, points, fill, width: int = 1) -> None:
    draw.line(points, fill=fill, width=width)


def save(image: Image.Image, name: str) -> None:
    image.save(ART_DIR / f"{name}.png")


def _is_ink(px: tuple) -> bool:
    return px[3] > 0 and abs(px[0] - 7) <= 8 and abs(px[1] - 18) <= 8 and abs(px[2] - 37) <= 10


def selective_outline(image: Image.Image, strength: float = 0.55) -> Image.Image:
    """Tint outline pixels toward a darkened version of the adjacent fill (selective outlining)."""
    src = image.copy()
    sp = src.load()
    dp = image.load()
    w, h = image.size
    for y in range(h):
        for x in range(w):
            c = sp[x, y]
            if not _is_ink(c):
                continue
            r = g = b = n = 0
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h:
                    nc = sp[nx, ny]
                    if nc[3] > 200 and not _is_ink(nc):
                        r += nc[0]
                        g += nc[1]
                        b += nc[2]
                        n += 1
            if n == 0:
                continue
            tr, tg, tb = r / n * 0.42, g / n * 0.42, b / n * 0.42
            dp[x, y] = (
                int(c[0] * (1 - strength) + tr * strength),
                int(c[1] * (1 - strength) + tg * strength),
                int(c[2] * (1 - strength) + tb * strength),
                c[3],
            )
    return image


def rim_light(image: Image.Image, up_strength: float = 0.30, down_strength: float = 0.24) -> Image.Image:
    """Bake a top-left warm key / bottom-right cool shadow onto shape edges (sprites are unlit)."""
    src = image.copy()
    sp = src.load()
    dp = image.load()
    w, h = image.size
    warm = (255, 238, 196)
    cool = (9, 20, 44)
    for y in range(h):
        for x in range(w):
            c = sp[x, y]
            if c[3] < 200 or _is_ink(c):
                continue
            lit = False
            shaded = False
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if nx < 0 or ny < 0 or nx >= w or ny >= h:
                    edge = True
                else:
                    nc = sp[nx, ny]
                    edge = nc[3] < 128 or _is_ink(nc)
                if not edge:
                    continue
                if dy < 0 or dx < 0:
                    lit = True
                else:
                    shaded = True
            if lit:
                dp[x, y] = (
                    int(c[0] + (warm[0] - c[0]) * up_strength),
                    int(c[1] + (warm[1] - c[1]) * up_strength),
                    int(c[2] + (warm[2] - c[2]) * up_strength),
                    c[3],
                )
            elif shaded:
                dp[x, y] = (
                    int(c[0] + (cool[0] - c[0]) * down_strength),
                    int(c[1] + (cool[1] - c[1]) * down_strength),
                    int(c[2] + (cool[2] - c[2]) * down_strength),
                    c[3],
                )
    return image


def grade(image: Image.Image) -> Image.Image:
    r, g, b, a = image.split()
    rgb = Image.merge("RGB", (r, g, b))
    rgb = ImageEnhance.Color(rgb).enhance(1.07)
    rgb = ImageEnhance.Contrast(rgb).enhance(1.05)
    r, g, b = rgb.split()
    return Image.merge("RGBA", (r, g, b, a))


def polish(image: Image.Image) -> Image.Image:
    """Non-mutating art pass: selective outline, directional rim light, gentle grade."""
    return grade(rim_light(selective_outline(image.copy())))


def make_shadow_blob() -> Image.Image:
    w, h = 96, 40
    image = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = image.load()
    cx, cy = (w - 1) / 2, (h - 1) / 2
    for y in range(h):
        for x in range(w):
            d = ((x - cx) / (w * 0.47)) ** 2 + ((y - cy) / (h * 0.44)) ** 2
            if d < 1.0:
                px[x, y] = (5, 11, 26, int(165 * (1.0 - d) ** 1.7))
    return image


def _gradient(w: int, h: int, top: str, bottom: str) -> tuple[Image.Image, ImageDraw.ImageDraw]:
    image = Image.new("RGBA", (w, h), (0, 0, 0, 255))
    d = ImageDraw.Draw(image)
    tr, tg, tb, _ = rgba(top)
    br, bg, bb, _ = rgba(bottom)
    for y in range(h):
        t = y / (h - 1)
        d.line([(0, y), (w, y)], fill=(int(tr + (br - tr) * t), int(tg + (bg - tg) * t), int(tb + (bb - tb) * t), 255))
    return image, d


def make_backdrop_archive() -> Image.Image:
    w, h = 384, 216
    image, d = _gradient(w, h, "#0A1836", "#153462")
    # Tall bookshelf silhouettes left and right.
    for bx in (10, 62, 268, 320):
        rect(d, (bx, 40, bx + 44, 200), (8, 18, 40, 255))
        for row in range(6):
            y = 48 + row * 26
            rect(d, (bx + 3, y, bx + 41, y + 3), (20, 40, 72, 255))
            for b in range(5):
                rect(d, (bx + 5 + b * 8, y + 5, bx + 9 + b * 8, y + 20), (14 + b * 3, 30 + b * 4, 60 + b * 5, 255))
    # Central arched window with warm glow.
    d.ellipse((150, 30, 234, 114), fill=(38, 62, 104, 255))
    rect(d, (150, 72, 234, 150), (38, 62, 104, 255))
    d.ellipse((162, 42, 222, 102), fill=(70, 100, 150, 255))
    rect(d, (162, 72, 222, 138), (70, 100, 150, 255))
    d.ellipse((176, 56, 208, 88), fill=(214, 178, 110, 255))
    rect(d, (188, 42, 196, 138), (24, 44, 80, 255))
    # Hanging pages.
    for (px, py) in ((120, 60), (250, 84), (140, 120)):
        rect(d, (px, py, px + 12, py + 16), (214, 200, 168, 255))
    rect(d, (0, 196, w, 216), (10, 22, 46, 255))
    return image


def make_backdrop_garden() -> Image.Image:
    w, h = 384, 216
    image, d = _gradient(w, h, "#062028", "#0F403C")
    # Sunken arches.
    for ax in (30, 150, 270):
        d.ellipse((ax, 40, ax + 84, 124), outline=(28, 74, 70, 255), width=6)
        rect(d, (ax, 82, ax + 84, 168), (6, 26, 30, 255))
        d.ellipse((ax + 10, 50, ax + 74, 114), fill=(10, 40, 42, 255))
    # Waterline band.
    rect(d, (0, 150, w, 168), (24, 92, 86, 255))
    rect(d, (0, 150, w, 153), (90, 190, 170, 255))
    for x in range(0, w, 24):
        rect(d, (x, 158, x + 12, 160), (60, 150, 136, 255))
    # Hanging vines.
    for vx in (60, 130, 210, 300):
        line(d, [(vx, 0), (vx + 4, 40), (vx - 2, 78)], (36, 96, 74, 255), 3)
        for ly in (24, 48, 66):
            d.ellipse((vx - 6, ly, vx + 6, ly + 8), fill=(46, 120, 92, 255))
    rect(d, (0, 196, w, 216), (6, 24, 28, 255))
    return image


def make_backdrop_forge() -> Image.Image:
    w, h = 384, 216
    image, d = _gradient(w, h, "#1C0A14", "#3A1420")
    # Furnace chimneys.
    for cx in (40, 300):
        rect(d, (cx, 30, cx + 40, 190), (26, 10, 18, 255))
        rect(d, (cx - 6, 26, cx + 46, 40), (40, 16, 24, 255))
        rect(d, (cx + 8, 60, cx + 32, 90), (90, 34, 26, 255))
    # Central furnace mouth with ember glow.
    rect(d, (140, 90, 244, 190), (30, 12, 20, 255))
    d.ellipse((150, 110, 234, 194), fill=(120, 40, 26, 255))
    d.ellipse((164, 128, 220, 184), fill=(222, 92, 55, 255))
    d.ellipse((178, 142, 206, 170), fill=(255, 190, 110, 255))
    # Pipes.
    line(d, [(0, 60), (140, 60), (140, 90)], (52, 22, 30, 255), 6)
    line(d, [(384, 74), (244, 74), (244, 90)], (52, 22, 30, 255), 6)
    # Ember sparks.
    for (sx, sy) in ((120, 120), (260, 110), (180, 96), (210, 104)):
        rect(d, (sx, sy, sx + 3, sy + 3), (255, 150, 80, 255))
    rect(d, (0, 196, w, 216), (20, 8, 14, 255))
    return image


def make_backdrop_belfry() -> Image.Image:
    w, h = 384, 216
    image, d = _gradient(w, h, "#0A1430", "#1C2E58")
    # Clock tower silhouette.
    rect(d, (150, 20, 234, 200), (12, 22, 46, 255))
    poly(d, [(140, 24), (192, 2), (244, 24)], (16, 28, 56, 255))
    # Big clock face.
    d.ellipse((158, 44, 226, 112), outline=(214, 168, 90, 255), width=4)
    d.ellipse((166, 52, 218, 104), fill=(20, 34, 64, 255))
    line(d, [(192, 78), (192, 58)], (230, 190, 120, 255), 3)
    line(d, [(192, 78), (206, 84)], (230, 190, 120, 255), 3)
    # Bell below.
    poly(d, [(176, 130), (208, 130), (216, 168), (168, 168)], (150, 110, 60, 255))
    rect(d, (186, 168, 198, 178), (214, 168, 90, 255))
    # Side windows.
    for wx in (60, 300):
        rect(d, (wx, 70, wx + 24, 120), (24, 40, 74, 255))
        rect(d, (wx + 4, 76, wx + 20, 114), (60, 88, 140, 255))
    rect(d, (0, 196, w, 216), (8, 16, 36, 255))
    return image


def make_backdrop_title() -> Image.Image:
    w, h = 384, 216
    image, d = _gradient(w, h, "#0B1633", "#20345E")
    px = image.load()
    # Star field in the upper night sky.
    for i in range(70):
        x = (i * 53) % w
        y = (i * 31) % 96
        px[x, y] = (230, 220, 190, 60 + (i % 3) * 40)
    # Moonlit arched window on the left.
    d.ellipse((52, 26, 116, 90), fill=(28, 46, 84, 255))
    rect(d, (52, 58, 116, 150), (28, 46, 84, 255))
    d.ellipse((64, 38, 104, 78), fill=(240, 223, 189, 255))
    d.ellipse((70, 44, 98, 72), fill=(255, 245, 220, 255))
    line(d, [(84, 26), (84, 150)], (12, 22, 46, 255), 3)
    line(d, [(52, 92), (116, 92)], (12, 22, 46, 255), 3)
    d.arc((52, 26, 116, 90), 180, 360, fill=(158, 100, 64, 255), width=3)
    line(d, [(52, 58), (52, 150)], (158, 100, 64, 255), 3)
    line(d, [(116, 58), (116, 150)], (158, 100, 64, 255), 3)
    # Clock-tower silhouette on the right (the 3D great clock sits in front of it).
    rect(d, (232, 16, 312, 200), (12, 22, 46, 255))
    poly(d, [(222, 20), (272, 0), (322, 20)], (16, 28, 56, 255))
    rect(d, (240, 24, 246, 196), (18, 32, 62, 255))
    rect(d, (298, 24, 304, 196), (18, 32, 62, 255))
    # Hanging chains and small bells across the top.
    for cx, cy in ((150, 44), (182, 64), (210, 34)):
        line(d, [(cx, 0), (cx, cy)], (90, 70, 44, 255), 2)
        poly(d, [(cx - 7, cy), (cx + 7, cy), (cx + 10, cy + 16), (cx - 10, cy + 16)], (120, 88, 50, 255))
        rect(d, (cx - 2, cy + 16, cx + 2, cy + 22), (214, 168, 90, 255))
    # Warm side windows.
    for wx in (140, 336):
        rect(d, (wx, 84, wx + 24, 132), (24, 40, 74, 255))
        rect(d, (wx + 4, 90, wx + 20, 126), (96, 120, 168, 255))
    # Distant roofline and parapet.
    poly(d, [(0, 176), (40, 160), (86, 176), (130, 158), (176, 176), (220, 162), (268, 176), (320, 160), (384, 176), (384, 216), (0, 216)], (10, 18, 40, 255))
    rect(d, (0, 196, w, 216), (8, 16, 36, 255))
    for x in range(0, w, 16):
        rect(d, (x, 190, x + 8, 196), (10, 18, 40, 255))
    return image


def make_card_back() -> Image.Image:
    image, d = new_sprite(40, 56)
    rect(d, (0, 0, 39, 55), P["ink"])
    rect(d, (2, 2, 37, 53), P["copper"])
    rect(d, (4, 4, 35, 51), P["navy"])
    rect(d, (6, 6, 33, 49), P["blue"])
    # Corner pips.
    for cx, cy in ((8, 8), (31, 8), (8, 47), (31, 47)):
        rect(d, (cx - 1, cy - 1, cx + 1, cy + 1), P["gold"])
    # Central clock emblem.
    d.ellipse((12, 18, 27, 33), outline=P["gold"], width=2)
    d.ellipse((15, 21, 24, 30), fill=P["navy"])
    line(d, [(19, 25), (19, 22)], P["gold_hi"], 1)
    line(d, [(19, 25), (22, 27)], P["gold_hi"], 1)
    # Top and bottom gems.
    poly(d, [(19, 8), (23, 12), (19, 16), (15, 12)], P["teal_hi"])
    poly(d, [(19, 39), (23, 43), (19, 47), (15, 43)], P["crimson"])
    # Diagonal hatch.
    for i in range(4):
        line(d, [(7 + i * 3, 49), (13 + i * 3, 43)], P["blue_hi"], 1)
    return image


def make_glow_blob() -> Image.Image:
    w, h = 96, 96
    image = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = image.load()
    cx, cy = (w - 1) / 2, (h - 1) / 2
    for y in range(h):
        for x in range(w):
            d = ((x - cx) / (w * 0.5)) ** 2 + ((y - cy) / (h * 0.5)) ** 2
            if d < 1.0:
                px[x, y] = (255, 226, 147, int(200 * (1.0 - d) ** 2.2))
    return image


def make_status_icons() -> dict:
    def canvas():
        return new_sprite(24, 24)

    icons = {}
    img, d = canvas()
    poly(d, [(12, 3), (20, 11), (15, 11), (15, 20), (9, 20), (9, 11), (4, 11)], P["gold"], P["ink"])
    rect(d, (10, 12, 14, 18), P["gold_hi"])
    icons["status_strength"] = img

    img, d = canvas()
    poly(d, [(12, 21), (4, 13), (9, 13), (9, 4), (15, 4), (15, 13), (20, 13)], (150, 100, 200, 255), P["ink"])
    line(d, [(6, 6), (10, 9)], (200, 160, 240, 255), 1)
    icons["status_weak"] = img

    img, d = canvas()
    d.ellipse((4, 4, 20, 20), outline=P["red"], width=2)
    d.ellipse((9, 9, 15, 15), fill=P["red"])
    line(d, [(12, 2), (12, 8)], P["red_hi"], 2)
    line(d, [(12, 16), (12, 22)], P["red_hi"], 2)
    line(d, [(2, 12), (8, 12)], P["red_hi"], 2)
    line(d, [(16, 12), (22, 12)], P["red_hi"], 2)
    icons["status_vulnerable"] = img

    img, d = canvas()
    poly(d, [(12, 2), (20, 6), (20, 13), (12, 22), (4, 13), (4, 6)], P["teal"], P["ink"])
    line(d, [(12, 5), (12, 18)], P["teal_hi"], 2)
    icons["status_block"] = img

    img, d = canvas()
    rect(d, (10, 4, 14, 20), P["teal_hi"])
    rect(d, (4, 10, 20, 14), P["teal_hi"])
    poly(d, [(16, 4), (21, 4), (21, 9)], P["moss"])
    icons["status_regen"] = img

    img, d = canvas()
    poly(d, [(4, 20), (8, 8), (11, 20)], P["ember"], P["ink"])
    poly(d, [(10, 20), (14, 4), (18, 20)], P["ember"], P["ink"])
    poly(d, [(16, 20), (19, 10), (22, 20)], P["ember"], P["ink"])
    icons["status_thorns"] = img
    return icons


def make_ui_icons() -> dict:
    icons = {}
    img, d = new_sprite(24, 24)
    for y in (5, 11, 17):
        rect(d, (4, y, 20, y + 2), P["bone"])
    icons["ui_menu"] = img

    img, d = new_sprite(24, 24)
    rect(d, (4, 8, 20, 20), P["copper"], P["ink"])
    rect(d, (3, 5, 21, 8), P["brass"], P["ink"])
    rect(d, (10, 12, 14, 16), P["teal_hi"])
    icons["ui_deck"] = img

    img, d = new_sprite(24, 24)
    rect(d, (6, 4, 18, 16), P["blue"], P["teal_hi"])
    rect(d, (4, 7, 16, 19), P["blue"], P["teal"])
    rect(d, (8, 10, 14, 13), P["teal_hi"])
    icons["ui_draw"] = img

    img, d = new_sprite(24, 24)
    poly(d, [(4, 18), (8, 6), (12, 18)], P["copper"], P["ink"])
    poly(d, [(10, 18), (14, 4), (18, 18)], P["brass"], P["ink"])
    poly(d, [(16, 18), (20, 8), (22, 18)], P["copper"], P["ink"])
    icons["ui_discard"] = img

    img, d = new_sprite(24, 24)
    poly(d, [(12, 2), (17, 9), (15, 9), (19, 16), (12, 22), (5, 16), (9, 9), (7, 9)], P["ember"], P["ink"])
    poly(d, [(12, 9), (15, 14), (12, 18), (9, 14)], P["gold_hi"])
    icons["ui_exhaust"] = img
    return icons


def make_card_art(key: str) -> Image.Image:
    image, d = new_sprite(70, 70)
    if key == "ink_blade":
        poly(d, [(14, 56), (50, 12), (56, 18), (22, 60)], P["bone_hi"], P["ink"], 2)
        line(d, [(20, 52), (48, 18)], P["blue_hi"], 2)
        poly(d, [(12, 58), (20, 62), (14, 66)], P["ink"])
        rect(d, (10, 62, 14, 66), P["navy"])
    elif key == "bell_shield":
        poly(d, [(35, 8), (54, 18), (54, 42), (35, 60), (16, 42), (16, 18)], P["teal"], P["ink"], 2)
        poly(d, [(35, 14), (48, 21), (48, 40), (35, 52), (22, 40), (22, 21)], P["blue"])
        line(d, [(35, 14), (35, 52)], P["teal_hi"], 2)
        rect(d, (30, 30, 40, 36), P["copper"])
    elif key == "echo_slash":
        d.arc((10, 10, 60, 60), 200, 340, fill=P["gold"], width=3)
        d.arc((18, 18, 52, 52), 200, 340, fill=P["gold_hi"], width=2)
        poly(d, [(16, 54), (52, 16), (56, 22), (22, 58)], P["bone_hi"], P["ink"])
    elif key == "dampen":
        poly(d, [(24, 14), (46, 14), (52, 44), (18, 44)], P["gold"], P["ink"], 2)
        rect(d, (30, 44, 40, 52), P["brass"])
        line(d, [(14, 12), (56, 56)], P["red"], 4)
        line(d, [(8, 30), (14, 30)], P["blue_hi"], 2)
        line(d, [(56, 30), (62, 30)], P["blue_hi"], 2)
    elif key == "page_turn":
        rect(d, (10, 20, 34, 54), P["bone"], P["ink"])
        rect(d, (36, 20, 60, 54), P["bone_shadow"], P["ink"])
        poly(d, [(36, 20), (58, 12), (60, 46), (36, 54)], P["bone_hi"], P["ink"])
        line(d, [(16, 28), (30, 28)], P["navy"], 1)
        line(d, [(16, 34), (30, 34)], P["navy"], 1)
    elif key == "arc_blade":
        for i, ang in enumerate((-30, 0, 30)):
            poly(d, [(35, 60), (35 + ang // 2 - 4, 14), (35 + ang // 2 + 4, 14)], P["bone_hi"] if i == 1 else P["teal_hi"], P["ink"])
        rect(d, (28, 56, 42, 64), P["copper"], P["ink"])
    elif key == "copper_impact":
        for i in range(8):
            a = i * math.pi / 4
            x2 = 35 + int(math.cos(a) * 26)
            y2 = 35 + int(math.sin(a) * 26)
            line(d, [(35, 35), (x2, y2)], P["gold"], 3)
        d.ellipse((24, 24, 46, 46), fill=P["copper"], outline=P["ink"])
        rect(d, (30, 10, 40, 26), P["brass"], P["ink"])
    elif key == "rebind_bell":
        poly(d, [(24, 12), (46, 12), (52, 46), (18, 46)], P["gold"], P["ink"], 2)
        rect(d, (18, 30, 52, 38), P["copper"], P["ink"])
        line(d, [(40, 14), (34, 30)], P["red"], 2)
        rect(d, (30, 46, 40, 56), P["brass"])
    elif key == "resonance_surge":
        d.ellipse((10, 18, 44, 52), outline=P["teal"], width=3)
        d.ellipse((26, 18, 60, 52), outline=P["gold"], width=3)
        poly(d, [(35, 26), (40, 34), (35, 42), (30, 34)], P["gold_hi"])
    elif key == "old_engraving":
        rect(d, (14, 14, 56, 56), P["copper"], P["ink"], 2)
        rect(d, (20, 20, 50, 50), P["brass"])
        for y in (26, 34, 42):
            line(d, [(24, y), (46, y)], P["ink"], 2)
        poly(d, [(46, 10), (54, 18), (48, 24)], P["bone_hi"], P["ink"])
    elif key == "memory_shard":
        poly(d, [(35, 8), (54, 34), (40, 62), (20, 40)], P["bone_hi"], P["ink"], 2)
        poly(d, [(35, 8), (40, 34), (20, 40)], P["teal_hi"])
        line(d, [(40, 34), (40, 62)], P["blue_hi"], 2)
    elif key == "forgotten_tide":
        poly(d, [(6, 40), (20, 28), (34, 40), (48, 28), (64, 40), (64, 56), (6, 56)], P["teal"], P["ink"])
        for i, x in enumerate((16, 30, 44, 56)):
            rect(d, (x, 16 - i * 2, x + 3, 19 - i * 2), (139, 216, 199, 200 - i * 40))
    elif key == "tongue_strike":
        rect(d, (30, 8, 40, 34), P["copper"], P["ink"])
        rect(d, (18, 30, 52, 42), P["brass"], P["ink"])
        poly(d, [(20, 46), (34, 50), (34, 62), (20, 58)], P["teal"], P["ink"])
    elif key == "warden_pin":
        rect(d, (16, 24, 54, 52), P["bone"], P["ink"])
        rect(d, (32, 8, 38, 44), P["gold"], P["ink"])
        d.ellipse((28, 6, 42, 16), fill=P["gold_hi"], outline=P["ink"])
        poly(d, [(32, 44), (38, 44), (35, 56)], P["gold"])
    elif key == "primordial_echo":
        poly(d, [(26, 16), (44, 16), (50, 44), (20, 44)], P["gold"], P["ink"], 2)
        rect(d, (30, 44, 40, 52), P["brass"])
        for r in (24, 30):
            d.arc((35 - r, 30 - r, 35 + r, 30 + r), 200, 340, fill=P["gold_hi"], width=2)
    elif key == "clockwork_heart":
        d.ellipse((16, 16, 54, 54), outline=P["gold"], width=4)
        for i in range(8):
            a = i * math.pi / 4
            rect(d, (35 + int(math.cos(a) * 20) - 2, 35 + int(math.sin(a) * 20) - 2, 35 + int(math.cos(a) * 20) + 2, 35 + int(math.sin(a) * 20) + 2), P["brass"])
        poly(d, [(35, 44), (26, 34), (30, 26), (35, 30), (40, 26), (44, 34)], P["crimson"], P["ink"])
    elif key == "silent_rewind":
        line(d, [(8, 48), (62, 48)], P["teal"], 3)
        poly(d, [(40, 16), (20, 30), (40, 44)], P["teal_hi"], P["ink"])
        rect(d, (40, 26, 58, 34), P["teal_hi"], P["ink"])
        line(d, [(12, 56), (58, 56)], P["blue_hi"], 2)
    elif key == "clock_riposte":
        line(d, [(35, 8), (35, 40)], P["brass"], 3)
        d.ellipse((26, 38, 44, 56), fill=P["copper"], outline=P["ink"])
        poly(d, [(52, 20), (60, 30), (52, 40)], P["gold"], P["ink"])
        line(d, [(20, 30), (52, 30)], P["gold"], 2)
    elif key == "cracked_echo":
        poly(d, [(26, 14), (44, 14), (50, 44), (20, 44)], P["gold"], P["ink"], 2)
        line(d, [(38, 14), (32, 28), (40, 36), (34, 44)], P["red"], 2)
        d.arc((8, 20, 30, 44), 120, 240, fill=P["gold_hi"], width=2)
        d.arc((40, 20, 62, 44), 300, 60, fill=P["gold_hi"], width=2)
    elif key == "suppression":
        poly(d, [(26, 30), (44, 30), (50, 56), (20, 56)], P["gold"], P["ink"], 2)
        rect(d, (14, 12, 56, 22), P["copper"], P["ink"])
        poly(d, [(30, 22), (40, 22), (35, 30)], P["copper"])
        line(d, [(35, 6), (35, 12)], P["red"], 3)
    elif key == "ink_chain":
        for i, y in enumerate((12, 30, 48)):
            d.ellipse((24, y, 46, y + 16), outline=P["blue_hi"] if i % 2 else P["navy"], width=4)
        line(d, [(35, 8), (35, 62)], P["ink"], 1)
    elif key == "pale_fog":
        poly(d, [(24, 34), (46, 34), (50, 60), (20, 60)], P["navy"], P["ink"])
        for i, y in enumerate((20, 32, 44)):
            rect(d, (8 + i * 4, y, 62 - i * 4, y + 6), (240, 223, 189, 150 - i * 30))
    elif key == "copper_battery":
        rect(d, (22, 18, 48, 58), P["copper"], P["ink"], 2)
        rect(d, (30, 10, 40, 18), P["brass"], P["ink"])
        rect(d, (28, 26, 42, 50), P["navy"])
        poly(d, [(36, 26), (30, 40), (35, 40), (32, 50), (42, 36), (36, 36)], P["gold_hi"])
    elif key == "ash_echo":
        poly(d, [(14, 56), (24, 44), (35, 52), (46, 42), (56, 56)], (120, 120, 130, 255), P["ink"])
        d.arc((20, 12, 50, 42), 200, 340, fill=P["ember"], width=3)
        rect(d, (30, 48, 34, 52), P["ember"])
        rect(d, (42, 46, 45, 50), P["gold"])
    elif key == "red_ink_cut":
        rect(d, (16, 12, 54, 58), P["bone"], P["ink"])
        line(d, [(22, 22), (48, 22)], P["navy"], 1)
        line(d, [(22, 30), (48, 30)], P["navy"], 1)
        poly(d, [(10, 50), (58, 16), (62, 24), (14, 58)], P["red"], P["ink"])
        rect(d, (56, 12, 64, 20), P["crimson"])
    elif key == "forge_heart":
        rect(d, (16, 24, 54, 58), P["crimson"], P["ink"], 2)
        rect(d, (24, 34, 46, 52), P["ink"])
        poly(d, [(35, 48), (28, 40), (32, 32), (35, 36), (38, 32), (42, 40)], P["ember"])
        poly(d, [(35, 12), (40, 20), (35, 24), (30, 20)], P["gold_hi"])
    elif key == "garden_bloom":
        for i in range(6):
            a = i * math.pi / 3
            d.ellipse((35 + int(math.cos(a) * 14) - 8, 32 + int(math.sin(a) * 14) - 8, 35 + int(math.cos(a) * 14) + 8, 32 + int(math.sin(a) * 14) + 8), fill=P["teal"], outline=P["ink"])
        d.ellipse((28, 25, 42, 39), fill=P["crimson"], outline=P["ink"])
        line(d, [(35, 40), (35, 62)], P["moss"], 3)
        poly(d, [(35, 50), (26, 46), (35, 54)], P["moss"])
    elif key == "memory_knot":
        d.ellipse((14, 20, 40, 46), outline=P["copper"], width=5)
        d.ellipse((30, 24, 56, 50), outline=P["brass"], width=5)
        line(d, [(20, 44), (12, 60)], P["copper"], 4)
        line(d, [(50, 48), (58, 62)], P["brass"], 4)
    elif key == "bell_breaker":
        poly(d, [(24, 34), (44, 34), (50, 58), (18, 58)], P["gold"], P["ink"], 2)
        line(d, [(34, 34), (30, 46), (38, 52)], P["red"], 2)
        rect(d, (40, 8, 48, 30), P["copper"], P["ink"])
        rect(d, (32, 6, 56, 16), P["brass"], P["ink"])
        poly(d, [(52, 40), (58, 44), (52, 48)], P["gold_hi"])
        poly(d, [(14, 40), (8, 44), (14, 48)], P["gold_hi"])
    else:
        d.ellipse((18, 18, 52, 52), outline=P["gold"], width=3)
    return image


CARD_ART_KEYS = [
    "ink_blade", "bell_shield", "echo_slash", "dampen", "page_turn", "arc_blade",
    "copper_impact", "rebind_bell", "resonance_surge", "old_engraving", "memory_shard",
    "forgotten_tide", "tongue_strike", "warden_pin", "primordial_echo", "clockwork_heart",
    "silent_rewind", "clock_riposte", "cracked_echo", "suppression", "ink_chain",
    "pale_fog", "copper_battery", "ash_echo", "red_ink_cut", "forge_heart",
    "garden_bloom", "memory_knot", "bell_breaker",
]


def make_hero() -> Image.Image:
    image, d = new_sprite(48, 60)
    # Bookmark scarf trailing behind the body.
    poly(d, [(17, 28), (6, 26), (2, 31), (11, 33), (4, 38), (18, 35)], P["red"], P["ink"])
    line(d, [(14, 30), (6, 29)], P["red_hi"], 2)
    # Boots.
    rect(d, (14, 50, 21, 58), P["navy"], P["ink"], 2)
    rect(d, (28, 50, 36, 58), P["navy"], P["ink"], 2)
    rect(d, (12, 55, 21, 59), P["ink"])
    rect(d, (28, 55, 39, 59), P["ink"])
    # Long coat.
    poly(d, [(17, 29), (32, 28), (38, 50), (32, 55), (14, 54), (11, 46)], P["blue"], P["ink"], 2)
    poly(d, [(25, 30), (32, 29), (37, 49), (32, 52)], P["navy"])
    line(d, [(16, 34), (14, 49), (21, 54)], P["blue_hi"], 2)
    line(d, [(33, 34), (35, 47)], P["teal"], 2)
    rect(d, (20, 38, 28, 41), P["copper"], P["ink"])
    rect(d, (22, 39, 26, 40), P["gold_hi"])
    # Card box at hip, the hero's defining prop.
    poly(d, [(28, 39), (37, 37), (40, 48), (31, 51)], P["copper"], P["ink"], 2)
    rect(d, (31, 41, 36, 46), P["ink"], P["brass"])
    rect(d, (33, 42, 35, 45), P["teal_hi"])
    rect(d, (30, 38, 36, 40), P["gold"])
    # Arms and fan of memory cards.
    poly(d, [(13, 32), (9, 41), (14, 44), (19, 35)], P["blue"], P["ink"], 1)
    poly(d, [(34, 32), (40, 37), (42, 44), (37, 43), (32, 36)], P["blue_hi"], P["ink"], 1)
    poly(d, [(40, 36), (46, 31), (47, 26), (42, 30)], P["bone"], P["ink"])
    poly(d, [(42, 39), (48, 34), (50, 29), (44, 34)], P["gold"], P["ink"])
    poly(d, [(38, 34), (43, 28), (45, 24), (40, 29)], P["crimson"], P["ink"])
    # Head and paper mask.
    poly(d, [(15, 18), (24, 12), (35, 18), (37, 28), (30, 34), (18, 32), (13, 25)], P["bone"], P["ink"], 2)
    poly(d, [(18, 19), (25, 15), (33, 19), (29, 23), (20, 23)], P["bone_hi"])
    rect(d, (18, 24, 23, 27), P["ink"])
    rect(d, (28, 24, 34, 27), P["ink"])
    rect(d, (22, 25, 24, 26), P["teal_hi"])
    rect(d, (29, 25, 31, 26), P["teal_hi"])
    line(d, [(24, 30), (29, 30)], P["crimson"], 2)
    # Origami bell-hat.
    poly(d, [(7, 18), (23, 4), (40, 17), (31, 15), (23, 19), (16, 15)], P["crimson"], P["ink"], 2)
    poly(d, [(12, 16), (23, 8), (34, 15), (25, 14)], P["red_hi"])
    rect(d, (23, 3, 25, 10), P["gold"], P["ink"])
    rect(d, (24, 4, 25, 8), P["gold_hi"])
    # Raised highlights.
    rect(d, (12, 21, 13, 22), P["bone_hi"])
    rect(d, (37, 44, 38, 46), P["gold_hi"])
    return image


def make_ink_crawler() -> Image.Image:
    image, d = new_sprite(60, 48)
    # Tail splashes.
    poly(d, [(8, 35), (1, 31), (4, 40), (12, 42)], P["ink"])
    poly(d, [(50, 34), (58, 27), (57, 39), (48, 43)], P["ink"])
    # Main ink body.
    d.ellipse((5, 17, 56, 44), fill=P["navy"], outline=P["ink"], width=3)
    d.ellipse((11, 12, 47, 39), fill=P["blue"], outline=P["ink"], width=2)
    # Ink drip crown.
    poly(d, [(15, 17), (20, 7), (25, 15), (31, 4), (36, 15), (43, 9), (45, 20)], P["navy"], P["ink"], 2)
    line(d, [(18, 20), (24, 16), (32, 19), (40, 15)], P["blue_hi"], 2)
    # Eyes.
    rect(d, (18, 23, 23, 28), P["ink"])
    rect(d, (37, 23, 42, 28), P["ink"])
    rect(d, (21, 24, 23, 26), P["red_hi"])
    rect(d, (37, 24, 39, 26), P["red_hi"])
    # Paper teeth.
    for x in range(18, 43, 5):
        poly(d, [(x, 33), (x + 3, 39), (x + 6, 33)], P["bone"])
    line(d, [(17, 32), (43, 32)], P["ink"], 2)
    # Highlights and bubbles.
    rect(d, (13, 32, 15, 34), P["teal"])
    rect(d, (47, 31, 49, 34), P["teal_hi"])
    rect(d, (10, 27, 12, 29), P["blue_hi"])
    return image


def make_page_worm() -> Image.Image:
    image, d = new_sprite(64, 58)
    # Segmented curled body.
    segments = [
        (40, 33, 19, 20, P["verdigris"]),
        (27, 31, 19, 21, P["teal"]),
        (15, 26, 19, 22, P["blue"]),
        (21, 13, 22, 21, P["bone_shadow"]),
        (36, 10, 22, 22, P["bone"]),
    ]
    for x, y, w, h, color in segments:
        d.ellipse((x, y, x + w, y + h), fill=color, outline=P["ink"], width=2)
    # Paper scale lines.
    for x, y in [(19, 31), (30, 36), (43, 38)]:
        line(d, [(x, y), (x + 8, y - 4), (x + 12, y + 2)], P["ink"], 1)
    line(d, [(29, 16), (36, 13), (44, 17)], P["bone_hi"], 2)
    # Head curled to the left.
    d.ellipse((6, 8, 31, 33), fill=P["crimson"], outline=P["ink"], width=3)
    d.ellipse((11, 12, 28, 29), fill=P["ink"], outline=P["bone_shadow"], width=2)
    d.ellipse((15, 16, 24, 25), fill=P["red"], outline=P["ink"], width=1)
    # Mandibles made from torn page corners.
    poly(d, [(7, 11), (1, 6), (5, 18)], P["bone"], P["ink"])
    poly(d, [(9, 29), (2, 36), (13, 34)], P["bone"], P["ink"])
    rect(d, (17, 15, 19, 17), P["gold_hi"])
    # Loose book page.
    poly(d, [(45, 8), (60, 5), (58, 18), (48, 20)], P["bone"], P["ink"])
    line(d, [(50, 10), (56, 9)], P["copper"], 1)
    line(d, [(50, 14), (57, 12)], P["copper"], 1)
    return image


def make_pollen_moth() -> Image.Image:
    image, d = new_sprite(68, 58)
    # Left wings.
    poly(d, [(31, 26), (8, 8), (3, 22), (15, 35), (29, 34)], P["verdigris"], P["ink"], 2)
    poly(d, [(31, 33), (13, 37), (8, 49), (23, 48), (31, 39)], P["moss"], P["ink"], 2)
    # Right wings.
    poly(d, [(37, 26), (59, 7), (65, 21), (53, 35), (39, 34)], P["teal"], P["ink"], 2)
    poly(d, [(37, 33), (55, 37), (61, 49), (45, 48), (37, 39)], P["verdigris"], P["ink"], 2)
    # Wing veining.
    line(d, [(28, 27), (12, 14), (8, 21)], P["copper"], 2)
    line(d, [(27, 32), (16, 39), (13, 45)], P["gold"], 1)
    line(d, [(40, 27), (56, 13), (60, 21)], P["copper"], 2)
    line(d, [(41, 32), (52, 39), (56, 45)], P["gold"], 1)
    # Pollen spots.
    for x, y in [(10, 20), (17, 27), (22, 42), (58, 20), (50, 27), (47, 42)]:
        rect(d, (x, y, x + 2, y + 2), P["gold_hi"])
    # Body and antennae.
    d.ellipse((28, 18, 40, 46), fill=P["bone"], outline=P["ink"], width=2)
    line(d, [(31, 19), (25, 7)], P["gold"], 2)
    line(d, [(37, 19), (44, 6)], P["gold"], 2)
    rect(d, (26, 5, 28, 8), P["gold_hi"])
    rect(d, (43, 4, 45, 7), P["gold_hi"])
    rect(d, (31, 24, 37, 28), P["ink"])
    rect(d, (32, 25, 34, 26), P["red_hi"])
    rect(d, (35, 25, 37, 26), P["red_hi"])
    line(d, [(31, 34), (37, 37), (32, 40)], P["copper"], 1)
    return image


def make_slag_gear() -> Image.Image:
    image, d = new_sprite(66, 66)
    # Furnace legs.
    rect(d, (17, 50, 27, 63), P["ink"], P["crimson"], 2)
    rect(d, (39, 50, 49, 63), P["ink"], P["crimson"], 2)
    # Heavy body.
    poly(d, [(13, 27), (20, 17), (46, 17), (54, 27), (50, 53), (16, 53)], P["navy"], P["ink"], 3)
    # Molten chest furnace.
    d.ellipse((20, 27, 46, 51), fill=P["ink"], outline=P["copper"], width=3)
    d.ellipse((25, 32, 41, 46), fill=P["crimson"], outline=P["red"], width=2)
    poly(d, [(28, 43), (32, 29), (34, 37), (38, 33), (36, 44), (31, 47)], P["ember"], P["gold_hi"])
    rect(d, (30, 39, 36, 44), P["gold_hi"])
    # Gear shoulders.
    for cx, cy in [(14, 22), (52, 22)]:
        d.ellipse((cx - 9, cy - 9, cx + 9, cy + 9), fill=P["copper"], outline=P["ink"], width=2)
        d.ellipse((cx - 4, cy - 4, cx + 4, cy + 4), fill=P["ink"], outline=P["brass"])
        for dx, dy in [(-12, 0), (12, 0), (0, -12), (0, 12)]:
            rect(d, (cx + dx - 2, cy + dy - 2, cx + dx + 2, cy + dy + 2), P["copper"], P["ink"])
    # Head with slit visor.
    poly(d, [(20, 8), (32, 3), (45, 8), (47, 19), (39, 25), (26, 25), (18, 19)], P["copper"], P["ink"], 2)
    rect(d, (23, 13, 42, 18), P["ink"])
    rect(d, (25, 15, 30, 17), P["ember"])
    rect(d, (34, 15, 40, 17), P["gold_hi"])
    # Rivets and smoke pipes.
    for x, y in [(18, 31), (47, 31), (20, 47), (46, 47)]:
        rect(d, (x, y, x + 2, y + 2), P["gold"])
    rect(d, (43, 3, 48, 10), P["navy"], P["ink"], 2)
    rect(d, (45, 0, 47, 4), P["bone_shadow"])
    return image


def make_blank_haunt() -> Image.Image:
    image, d = new_sprite(64, 68)
    poly(
        d,
        [(11, 40), (16, 33), (22, 43), (28, 34), (35, 44), (42, 35), (49, 43), (54, 36), (55, 58), (47, 66), (39, 58), (31, 68), (22, 59), (14, 65)],
        P["bone_shadow"],
        P["ink"],
        2,
    )
    poly(
        d,
        [(15, 30), (19, 12), (34, 4), (50, 14), (54, 32), (48, 52), (38, 46), (28, 54), (19, 46)],
        P["bone"],
        P["ink"],
        3,
    )
    poly(d, [(20, 17), (34, 9), (46, 17), (43, 25), (24, 25)], P["bone_hi"])
    d.ellipse((19, 23, 30, 35), fill=P["ink"])
    d.ellipse((36, 22, 47, 34), fill=P["ink"])
    rect(d, (23, 27, 26, 30), P["teal_hi"])
    rect(d, (40, 26, 43, 29), P["teal_hi"])
    poly(d, [(27, 39), (34, 44), (41, 38)], P["ink"])
    for y in [17, 22, 28, 34, 40]:
        line(d, [(13, y + 2), (20, y)], P["copper"], 1)
        line(d, [(46, y), (55, y + 2)], P["copper"], 1)
    poly(d, [(1, 18), (12, 13), (16, 24), (5, 29)], P["bone"], P["ink"], 1)
    poly(d, [(51, 6), (62, 9), (59, 20), (49, 17)], P["bone_shadow"], P["ink"], 1)
    rect(d, (32, 28, 35, 34), P["crimson"], P["ink"])
    return image


def make_mirror_newt() -> Image.Image:
    image, d = new_sprite(68, 46)
    line(d, [(48, 29), (58, 26), (61, 19)], P["ink"], 8)
    line(d, [(48, 29), (58, 26), (61, 19)], P["verdigris"], 4)
    d.ellipse((53, 8, 67, 25), fill=P["blue_hi"], outline=P["ink"], width=2)
    d.ellipse((56, 11, 64, 22), fill=P["teal_hi"], outline=P["brass"], width=1)
    line(d, [(59, 12), (61, 21)], P["bone_hi"], 1)
    for x, y in [(16, 31), (30, 32), (43, 29)]:
        line(d, [(x, y), (x - 3, y + 10), (x + 2, y + 11)], P["ink"], 5)
        line(d, [(x + 9, y), (x + 12, y + 10), (x + 17, y + 10)], P["ink"], 5)
    d.ellipse((8, 16, 53, 37), fill=P["verdigris"], outline=P["ink"], width=3)
    d.ellipse((13, 13, 34, 27), fill=P["teal"], outline=P["ink"], width=2)
    poly(d, [(8, 20), (15, 20), (16, 12), (22, 19), (30, 13), (28, 21), (10, 26)], P["copper"], P["ink"], 2)
    d.ellipse((3, 18, 22, 32), fill=P["blue_hi"], outline=P["ink"], width=2)
    rect(d, (7, 21, 10, 24), P["gold_hi"])
    rect(d, (15, 20, 18, 23), P["gold_hi"])
    line(d, [(6, 28), (16, 29)], P["ink"], 2)
    for x, y in [(24, 22), (33, 25), (42, 21), (29, 19)]:
        rect(d, (x, y, x + 3, y + 3), P["teal_hi"])
    line(d, [(24, 34), (45, 31)], P["gold"], 2)
    return image


def make_ember_hound() -> Image.Image:
    image, d = new_sprite(72, 54)
    line(d, [(51, 28), (62, 21), (67, 10), (63, 7)], P["ink"], 7)
    line(d, [(51, 28), (62, 21), (67, 10), (63, 7)], P["ember"], 3)
    for x in [17, 28, 43, 52]:
        poly(d, [(x, 33), (x + 7, 33), (x + 5, 49), (x - 1, 49)], P["navy"], P["ink"], 2)
        rect(d, (x - 2, 46, x + 7, 51), P["ink"])
    poly(d, [(13, 20), (49, 15), (59, 28), (52, 40), (21, 40), (10, 31)], P["crimson"], P["ink"], 3)
    poly(d, [(22, 23), (49, 20), (52, 34), (24, 36)], P["ink"], P["copper"], 2)
    for x in [27, 34, 41, 47]:
        line(d, [(x, 25), (x - 2, 33)], P["ember"], 2)
    poly(d, [(5, 21), (14, 13), (27, 16), (31, 29), (24, 39), (9, 36)], P["copper"], P["ink"], 3)
    poly(d, [(15, 10), (17, 1), (24, 10)], P["crimson"], P["ink"], 2)
    poly(d, [(22, 11), (29, 3), (31, 15)], P["crimson"], P["ink"], 2)
    rect(d, (10, 21, 17, 25), P["ink"])
    rect(d, (20, 20, 26, 24), P["ink"])
    rect(d, (12, 22, 15, 24), P["gold_hi"])
    rect(d, (21, 21, 24, 23), P["gold_hi"])
    poly(d, [(8, 32), (25, 30), (28, 37), (11, 39)], P["ember"], P["ink"], 1)
    for x in [12, 17, 22, 25]:
        poly(d, [(x, 30), (x + 2, 36), (x + 5, 30)], P["gold_hi"])
    line(d, [(24, 17), (29, 30)], P["gold"], 3)
    for x, y in [(53, 13), (58, 10), (61, 15)]:
        rect(d, (x, y, x + 2, y + 4), P["gold_hi"])
    return image


def make_pendulum_acolyte() -> Image.Image:
    image, d = new_sprite(78, 86)
    poly(d, [(28, 27), (44, 24), (53, 35), (58, 79), (47, 84), (36, 78), (25, 84), (16, 77)], P["navy"], P["ink"], 3)
    poly(d, [(38, 27), (45, 25), (52, 36), (56, 78), (46, 82)], P["blue"])
    line(d, [(28, 35), (23, 75)], P["gold"], 2)
    line(d, [(29, 35), (26, 75)], P["copper"], 2)
    poly(d, [(21, 30), (31, 24), (40, 31), (34, 45), (25, 42)], P["crimson"], P["ink"], 2)
    poly(d, [(40, 27), (50, 31), (55, 42), (46, 43), (40, 35)], P["blue_hi"], P["ink"], 2)
    poly(d, [(34, 33), (42, 32), (46, 57), (39, 63), (31, 56)], P["copper"], P["ink"], 2)
    rect(d, (36, 39, 41, 47), P["ink"], P["gold"])
    rect(d, (38, 41, 40, 46), P["gold_hi"])
    poly(d, [(26, 14), (39, 7), (51, 15), (49, 28), (39, 34), (28, 28)], P["bone"], P["ink"], 3)
    poly(d, [(30, 15), (39, 11), (46, 16), (43, 20), (33, 20)], P["bone_hi"])
    rect(d, (31, 21, 36, 24), P["ink"])
    rect(d, (42, 21, 48, 24), P["ink"])
    rect(d, (33, 22, 35, 24), P["teal_hi"])
    rect(d, (43, 22, 45, 24), P["teal_hi"])
    line(d, [(36, 29), (42, 29)], P["crimson"], 2)
    poly(d, [(24, 14), (39, 2), (54, 14), (45, 13), (39, 16), (32, 13)], P["copper"], P["ink"], 2)
    rect(d, (38, 0, 40, 7), P["gold"], P["ink"])
    line(d, [(57, 28), (62, 63), (68, 77)], P["ink"], 6)
    line(d, [(57, 28), (62, 63), (68, 77)], P["gold"], 2)
    d.ellipse((62, 67, 75, 80), fill=P["crimson"], outline=P["ink"], width=2)
    d.ellipse((66, 70, 71, 75), fill=P["gold_hi"])
    for x, y in [(9, 18), (64, 10), (9, 53)]:
        rect(d, (x, y, x + 2, y + 7), P["gold_hi"], P["ink"])
    return image


def make_hero_hd() -> Image.Image:
    """High-density redesign of the protagonist: clean clusters, no dither noise."""
    image, d = new_sprite(96, 120)

    # Long crimson echo-cape, flowing to the left.
    poly(d, [(34, 56), (23, 48), (8, 49), (18, 59), (5, 67), (17, 74), (8, 84), (33, 76), (45, 68)], P["crimson"], P["ink"], 3)
    poly(d, [(31, 57), (17, 52), (11, 54), (22, 61), (12, 67), (29, 65)], P["red"])
    line(d, [(27, 56), (15, 53), (11, 54)], P["red_hi"], 2)

    # Tuning staff behind the body.
    line(d, [(76, 98), (85, 29)], P["ink"], 7)
    line(d, [(76, 98), (85, 29)], P["brass"], 3)
    d.ellipse((76, 15, 94, 34), outline=P["ink"], width=4)
    d.ellipse((79, 18, 91, 31), outline=P["gold"], width=2)
    rect(d, (84, 10, 87, 20), P["gold_hi"], P["ink"])

    # Boots and split coat tails.
    rect(d, (27, 99, 39, 117), P["navy"], P["ink"], 3)
    rect(d, (54, 98, 68, 117), P["navy"], P["ink"], 3)
    rect(d, (25, 110, 39, 117), P["ink"])
    rect(d, (54, 110, 72, 117), P["ink"])
    rect(d, (29, 102, 33, 108), P["blue_hi"])
    rect(d, (58, 101, 62, 107), P["blue_hi"])

    # Main long coat.
    poly(d, [(34, 54), (59, 52), (72, 83), (68, 103), (52, 97), (47, 105), (29, 100), (23, 92), (27, 75)], P["blue"], P["ink"], 4)
    poly(d, [(52, 54), (59, 53), (71, 83), (67, 100), (52, 95)], P["navy"])
    poly(d, [(26, 90), (30, 99), (46, 103), (45, 98), (29, 94)], P["copper"], P["ink"], 2)
    poly(d, [(53, 93), (67, 98), (68, 93), (54, 88)], P["copper"], P["ink"], 2)
    line(d, [(34, 60), (29, 86), (35, 95)], P["teal"], 3)
    line(d, [(59, 59), (64, 79), (63, 88)], P["blue_hi"], 2)

    # Bone lapels, teal cravat and brass buttons.
    poly(d, [(38, 55), (47, 56), (50, 72), (44, 85), (38, 71)], P["bone"], P["ink"], 2)
    poly(d, [(48, 56), (57, 54), (55, 73), (48, 83), (44, 70)], P["bone_shadow"], P["ink"], 2)
    poly(d, [(45, 57), (51, 57), (49, 76), (46, 83), (43, 76)], P["teal"], P["ink"], 2)
    line(d, [(47, 61), (47, 76)], P["teal_hi"], 2)
    rect(d, (42, 75, 46, 79), P["gold"], P["ink"])
    rect(d, (52, 77, 56, 81), P["gold"], P["ink"])

    # Arms with ink cuffs.
    poly(d, [(33, 58), (24, 66), (21, 82), (30, 86), (37, 72)], P["blue_hi"], P["ink"], 3)
    rect(d, (21, 80, 31, 88), P["navy"], P["ink"], 2)
    poly(d, [(58, 58), (69, 64), (78, 63), (83, 70), (73, 80), (58, 73)], P["blue"], P["ink"], 3)
    rect(d, (72, 64, 82, 74), P["bone"], P["ink"], 2)
    rect(d, (76, 68, 89, 77), P["bone_hi"], P["ink"], 2)

    # Resonant card box on the belt.
    poly(d, [(35, 82), (49, 81), (52, 95), (39, 99), (33, 92)], P["copper"], P["ink"], 3)
    poly(d, [(38, 85), (47, 84), (49, 92), (40, 95)], P["ink"], P["brass"], 2)
    rect(d, (42, 86, 47, 93), P["teal"])
    rect(d, (44, 88, 46, 91), P["teal_hi"])
    rect(d, (36, 82, 46, 85), P["gold"], P["ink"])

    # Three memory cards fanned from the right hand.
    poly(d, [(72, 56), (88, 39), (94, 48), (81, 69)], P["bone"], P["ink"], 3)
    poly(d, [(76, 55), (87, 45), (90, 49), (82, 63)], P["teal"])
    poly(d, [(68, 59), (88, 49), (91, 59), (75, 72)], P["gold"], P["ink"], 3)
    poly(d, [(72, 60), (86, 54), (88, 59), (77, 68)], P["copper"])
    poly(d, [(65, 64), (82, 61), (84, 72), (69, 77)], P["bone"], P["ink"], 3)
    rect(d, (71, 65, 79, 71), P["crimson"])
    rect(d, (74, 66, 77, 70), P["gold_hi"])

    # Cowl and high collar.
    poly(d, [(22, 39), (29, 20), (45, 9), (64, 17), (74, 35), (71, 51), (60, 60), (38, 59), (24, 51)], P["navy"], P["ink"], 4)
    poly(d, [(25, 37), (31, 23), (45, 14), (60, 21), (66, 35), (54, 28), (38, 28)], P["blue"])
    poly(d, [(25, 46), (35, 53), (33, 63), (24, 58), (19, 48)], P["blue_hi"], P["ink"], 3)
    poly(d, [(60, 52), (70, 47), (76, 56), (65, 65), (57, 59)], P["blue_hi"], P["ink"], 3)
    line(d, [(25, 47), (34, 56)], P["gold"], 2)
    line(d, [(61, 55), (71, 50)], P["gold"], 2)

    # Porcelain half-mask: large clean planes, no scattered highlights.
    poly(d, [(33, 25), (47, 19), (62, 24), (66, 37), (59, 49), (47, 54), (36, 49), (29, 38)], P["bone"], P["ink"], 4)
    poly(d, [(36, 27), (47, 22), (58, 26), (54, 33), (39, 34), (33, 38)], P["bone_hi"])
    poly(d, [(48, 34), (62, 27), (64, 38), (58, 47), (48, 52)], P["bone_shadow"])

    # Left eye and right resonance monocle.
    rect(d, (35, 34, 44, 39), P["ink"])
    rect(d, (37, 35, 41, 37), P["teal_hi"])
    d.ellipse((47, 28, 67, 48), fill=P["ink"], outline=P["ink"], width=3)
    d.ellipse((49, 30, 65, 46), outline=P["brass"], width=3)
    d.ellipse((52, 33, 62, 43), fill=P["blue_hi"], outline=P["ink"], width=2)
    rect(d, (55, 35, 60, 38), P["teal_hi"])
    rect(d, (57, 37, 59, 41), P["teal"])
    line(d, [(64, 40), (72, 44)], P["gold"], 2)

    # Short bell-brim crown and asymmetric clock-hand crest.
    poly(d, [(27, 24), (34, 14), (48, 9), (62, 14), (68, 24), (57, 20), (47, 23), (37, 20)], P["copper"], P["ink"], 3)
    poly(d, [(32, 20), (37, 14), (48, 11), (58, 15), (62, 20), (51, 17), (42, 20)], P["brass"])
    poly(d, [(45, 11), (48, 2), (51, 11), (49, 19), (46, 18)], P["gold"], P["ink"], 2)
    rect(d, (47, 3, 50, 8), P["gold_hi"])
    d.ellipse((66, 18, 74, 28), fill=P["gold"], outline=P["ink"], width=2)
    rect(d, (59, 22, 63, 25), P["crimson"], P["ink"])

    # Small mouth mark and porcelain crack.
    line(d, [(44, 45), (51, 45)], P["crimson"], 2)
    line(d, [(54, 45), (57, 48)], P["ink"], 1)
    return image


def make_hd_character(base: Image.Image, key: str) -> Image.Image:
    """Double-resolution sprite with a few deliberate sub-pixel-scale detail clusters."""
    image = base.resize((base.width * 2, base.height * 2), Image.Resampling.NEAREST)
    d = ImageDraw.Draw(image)
    if key == "ink_crawler":
        d.ellipse((28, 34, 96, 76), outline=P["blue_hi"], width=2)
        d.ellipse((40, 52, 50, 64), fill=P["ink"], outline=P["red_hi"], width=2)
        d.ellipse((74, 52, 84, 64), fill=P["ink"], outline=P["red_hi"], width=2)
        line(d, [(22, 68), (34, 76), (48, 79)], P["teal_hi"], 2)
    elif key == "blank_haunt":
        line(d, [(32, 40), (62, 24), (94, 40)], P["bone_hi"], 2)
        d.ellipse((44, 50, 60, 68), outline=P["teal_hi"], width=2)
        d.ellipse((74, 48, 90, 66), outline=P["teal_hi"], width=2)
        line(d, [(54, 84), (70, 92), (84, 82)], P["copper"], 2)
    elif key == "page_worm":
        line(d, [(28, 70), (44, 62), (58, 70)], P["bone_hi"], 2)
        line(d, [(46, 36), (64, 24), (84, 34)], P["gold"], 2)
        d.ellipse((24, 26, 48, 50), outline=P["red_hi"], width=2)
    elif key == "pollen_moth":
        line(d, [(56, 54), (24, 28), (16, 42)], P["gold"], 2)
        line(d, [(78, 54), (112, 24), (120, 42)], P["gold"], 2)
        line(d, [(56, 70), (30, 78), (22, 94)], P["copper"], 2)
        line(d, [(80, 70), (104, 78), (116, 94)], P["copper"], 2)
    elif key == "mirror_newt":
        d.ellipse((110, 20, 134, 48), outline=P["bone_hi"], width=2)
        line(d, [(30, 56), (62, 48), (96, 54)], P["teal_hi"], 2)
        for x, y in [(54, 52), (72, 58), (92, 50)]:
            rect(d, (x, y, x + 5, y + 5), P["teal_hi"])
    elif key == "slag_gear":
        d.ellipse((48, 62, 84, 98), outline=P["gold_hi"], width=2)
        line(d, [(34, 74), (46, 98)], P["ember"], 2)
        rect(d, (60, 80, 70, 90), P["gold_hi"])
    elif key == "ember_hound":
        line(d, [(44, 56), (98, 48), (112, 66)], P["ember"], 2)
        line(d, [(28, 72), (52, 72), (66, 82)], P["gold_hi"], 2)
        d.ellipse((20, 42, 34, 54), outline=P["gold_hi"], width=2)
    elif key == "pendulum_acolyte":
        line(d, [(60, 66), (68, 116), (72, 142)], P["gold_hi"], 2)
        d.ellipse((58, 30, 100, 42), outline=P["bone_hi"], width=2)
        d.ellipse((126, 146, 146, 166), outline=P["gold_hi"], width=2)
    elif key.endswith("_warden"):
        # Bosses get a clean central rim highlight and one luminous focal detail.
        w, h = image.size
        d.ellipse((w // 2 - 18, h // 2 - 45, w // 2 + 18, h // 2 - 9), outline=P["gold_hi"], width=2)
    return image


def make_archive_warden() -> Image.Image:
    image, d = new_sprite(88, 98)
    # Long page cloak.
    poly(d, [(31, 35), (57, 34), (72, 88), (54, 93), (43, 86), (31, 94), (14, 87)], P["navy"], P["ink"], 3)
    poly(d, [(44, 36), (57, 35), (70, 86), (54, 91)], P["blue"])
    # Book page armor plates.
    for i in range(4):
        y = 40 + i * 12
        poly(d, [(24, y + 5), (37, y), (41, y + 8), (28, y + 12)], P["bone"] if i % 2 == 0 else P["bone_shadow"], P["ink"])
        line(d, [(29, y + 4), (36, y + 2)], P["copper"], 2)
    rect(d, (58, 43, 66, 52), P["crimson"], P["ink"], 2)
    rect(d, (60, 45, 64, 50), P["red_hi"])
    # Shoulders and arms.
    poly(d, [(22, 33), (33, 28), (38, 40), (27, 47), (17, 42)], P["crimson"], P["ink"], 2)
    poly(d, [(53, 28), (67, 34), (72, 44), (62, 45), (54, 39)], P["blue_hi"], P["ink"], 2)
    poly(d, [(66, 40), (76, 47), (79, 61), (71, 62), (65, 52)], P["bone_shadow"], P["ink"], 2)
    # Quill lance.
    line(d, [(75, 64), (86, 21)], P["ink"], 5)
    line(d, [(75, 64), (85, 24)], P["gold"], 2)
    poly(d, [(82, 31), (88, 8), (80, 17), (77, 30)], P["bone"], P["ink"], 2)
    line(d, [(82, 29), (86, 12)], P["crimson"], 1)
    # Helmet-mask and crest.
    poly(d, [(28, 20), (43, 8), (59, 20), (57, 36), (44, 43), (31, 36)], P["bone"], P["ink"], 3)
    poly(d, [(33, 20), (44, 13), (53, 20), (49, 25), (36, 25)], P["bone_hi"])
    rect(d, (33, 27, 41, 31), P["ink"])
    rect(d, (47, 27, 56, 31), P["ink"])
    rect(d, (37, 28, 40, 30), P["teal_hi"])
    rect(d, (48, 28, 51, 30), P["teal_hi"])
    line(d, [(39, 36), (49, 36)], P["crimson"], 2)
    # Crown of pinned pages.
    poly(d, [(27, 18), (31, 4), (39, 13), (44, 1), (50, 13), (59, 5), (61, 20), (45, 16)], P["blue"], P["ink"], 2)
    # Floating pages.
    for x, y, w, h in [(8, 25, 12, 15), (68, 16, 11, 14), (72, 70, 10, 13)]:
        poly(d, [(x, y + 2), (x + w - 2, y), (x + w, y + h - 2), (x + 2, y + h)], P["bone"], P["ink"])
        line(d, [(x + 3, y + 5), (x + w - 3, y + 4)], P["copper"], 1)
        line(d, [(x + 3, y + 9), (x + w - 4, y + 8)], P["copper"], 1)
    return image


def make_garden_warden() -> Image.Image:
    image, d = new_sprite(96, 98)
    # Root cloak.
    poly(d, [(34, 41), (62, 41), (76, 89), (58, 94), (48, 84), (35, 94), (18, 88)], P["moss"], P["ink"], 3)
    poly(d, [(49, 42), (62, 42), (74, 88), (57, 93)], P["verdigris"])
    for x in [24, 34, 46, 58, 68]:
        line(d, [(x, 48), (x - 2, 62), (x + 2, 75), (x - 1, 88)], P["teal_hi"], 1)
    # Root arms.
    line(d, [(33, 47), (18, 56), (12, 70), (18, 81)], P["ink"], 7)
    line(d, [(33, 47), (18, 56), (12, 70), (18, 81)], P["verdigris"], 4)
    line(d, [(63, 46), (78, 55), (84, 73), (77, 83)], P["ink"], 7)
    line(d, [(63, 46), (78, 55), (84, 73), (77, 83)], P["verdigris"], 4)
    # Arms ending in flower buds.
    d.ellipse((8, 76, 23, 91), fill=P["crimson"], outline=P["ink"], width=2)
    d.ellipse((13, 80, 18, 86), fill=P["gold_hi"])
    d.ellipse((72, 79, 87, 94), fill=P["crimson"], outline=P["ink"], width=2)
    d.ellipse((77, 83, 82, 89), fill=P["gold_hi"])
    # Mask.
    poly(d, [(31, 26), (48, 12), (66, 26), (63, 44), (48, 52), (33, 44)], P["bone"], P["ink"], 3)
    poly(d, [(36, 26), (48, 17), (60, 26), (55, 31), (41, 31)], P["bone_hi"])
    rect(d, (37, 34, 45, 38), P["ink"])
    rect(d, (53, 34, 62, 38), P["ink"])
    rect(d, (41, 35, 44, 37), P["teal_hi"])
    rect(d, (54, 35, 57, 37), P["teal_hi"])
    line(d, [(43, 44), (55, 44)], P["crimson"], 2)
    # Branch antlers and petals.
    line(d, [(34, 26), (22, 16), (16, 5)], P["ink"], 5)
    line(d, [(34, 26), (23, 15), (18, 6)], P["copper"], 2)
    line(d, [(24, 16), (28, 6)], P["copper"], 2)
    line(d, [(63, 26), (76, 16), (83, 5)], P["ink"], 5)
    line(d, [(63, 26), (75, 15), (81, 6)], P["copper"], 2)
    line(d, [(75, 16), (71, 6)], P["copper"], 2)
    # Halo flower.
    d.ellipse((37, 2, 61, 24), fill=P["verdigris"], outline=P["ink"], width=2)
    for pts in [
        [(49, 3), (54, 10), (49, 14), (44, 10)],
        [(38, 11), (45, 8), (49, 13), (43, 18)],
        [(60, 11), (54, 8), (49, 13), (55, 18)],
        [(42, 21), (45, 14), (49, 18), (48, 24)],
        [(56, 21), (53, 14), (49, 18), (50, 24)],
    ]:
        poly(d, pts, P["red_hi"] if len(pts) % 2 == 0 else P["gold"])
    d.ellipse((45, 10, 53, 18), fill=P["gold_hi"], outline=P["ink"])
    # Hanging pollen.
    for x, y in [(9, 32), (84, 37), (70, 18), (16, 42), (80, 89)]:
        rect(d, (x, y, x + 3, y + 3), P["gold_hi"])
    return image


def make_forge_warden() -> Image.Image:
    image, d = new_sprite(100, 100)
    # Massive legs.
    poly(d, [(23, 71), (45, 69), (44, 96), (17, 96)], P["navy"], P["ink"], 3)
    poly(d, [(55, 69), (77, 72), (84, 96), (57, 96)], P["navy"], P["ink"], 3)
    rect(d, (19, 88, 42, 95), P["crimson"], P["ink"], 2)
    rect(d, (58, 88, 82, 95), P["crimson"], P["ink"], 2)
    # Torso.
    poly(d, [(21, 34), (37, 22), (64, 22), (81, 36), (75, 75), (27, 76)], P["crimson"], P["ink"], 3)
    poly(d, [(30, 39), (68, 38), (66, 67), (32, 68)], P["ink"], P["copper"], 3)
    # Open furnace core.
    poly(d, [(36, 56), (42, 40), (47, 51), (53, 39), (59, 52), (63, 44), (63, 62), (49, 69), (36, 63)], P["ember"], P["ink"], 2)
    poly(d, [(42, 58), (47, 46), (50, 55), (55, 47), (58, 61), (49, 66)], P["gold_hi"])
    # Gear shoulders.
    for cx, cy, r in [(18, 42, 14), (82, 42, 14)]:
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=P["copper"], outline=P["ink"], width=3)
        d.ellipse((cx - 6, cy - 6, cx + 6, cy + 6), fill=P["ink"], outline=P["gold"])
        for dx, dy in [(-r - 3, 0), (r + 3, 0), (0, -r - 3), (0, r + 3)]:
            rect(d, (cx + dx - 3, cy + dy - 3, cx + dx + 3, cy + dy + 3), P["copper"], P["ink"])
    # Furnace head.
    poly(d, [(32, 16), (50, 7), (68, 16), (70, 27), (61, 34), (39, 34), (29, 27)], P["copper"], P["ink"], 3)
    rect(d, (35, 20, 64, 25), P["ink"])
    rect(d, (38, 22, 46, 24), P["ember"])
    rect(d, (53, 22, 62, 24), P["gold_hi"])
    # Chimneys.
    rect(d, (20, 14, 30, 34), P["navy"], P["ink"], 2)
    rect(d, (22, 10, 28, 17), P["copper"], P["ink"], 2)
    rect(d, (69, 14, 79, 34), P["navy"], P["ink"], 2)
    rect(d, (71, 10, 77, 17), P["copper"], P["ink"], 2)
    rect(d, (23, 5, 28, 11), P["bone_shadow"])
    rect(d, (72, 4, 77, 10), P["bone_shadow"])
    # Hammer arm.
    line(d, [(80, 54), (94, 65), (87, 82)], P["ink"], 9)
    line(d, [(80, 54), (94, 65), (87, 82)], P["blue_hi"], 5)
    poly(d, [(74, 77), (99, 81), (96, 94), (71, 89)], P["copper"], P["ink"], 3)
    line(d, [(78, 82), (94, 85)], P["gold_hi"], 2)
    # Rivets.
    for x, y in [(28, 36), (70, 36), (31, 69), (67, 69)]:
        rect(d, (x, y, x + 3, y + 3), P["gold"], P["ink"])
    return image


def make_belfry_warden() -> Image.Image:
    image, d = new_sprite(108, 108)
    # Bell-shaped robe.
    poly(d, [(34, 46), (56, 39), (78, 46), (96, 96), (74, 103), (56, 95), (37, 103), (13, 93)], P["navy"], P["ink"], 3)
    poly(d, [(58, 43), (77, 48), (93, 94), (73, 100)], P["blue"])
    line(d, [(31, 53), (22, 88), (28, 98)], P["gold"], 2)
    line(d, [(31, 53), (26, 89), (33, 99)], P["copper"], 2)
    line(d, [(80, 54), (86, 88), (78, 100)], P["gold"], 2)
    # Clock chest.
    d.ellipse((35, 49, 75, 89), fill=P["ink"], outline=P["copper"], width=4)
    d.ellipse((42, 56, 68, 82), fill=P["bone"], outline=P["ink"], width=2)
    line(d, [(55, 69), (55, 59)], P["crimson"], 3)
    line(d, [(55, 69), (64, 74)], P["crimson"], 3)
    d.ellipse((52, 66, 58, 72), fill=P["gold"], outline=P["ink"])
    for angle in range(0, 360, 45):
        import math
        x1 = int(55 + math.cos(math.radians(angle)) * 9)
        y1 = int(69 + math.sin(math.radians(angle)) * 9)
        x2 = int(55 + math.cos(math.radians(angle)) * 13)
        y2 = int(69 + math.sin(math.radians(angle)) * 13)
        line(d, [(x1, y1), (x2, y2)], P["ink"], 1)
    # Large bell halo behind head.
    d.ellipse((16, 2, 92, 58), fill=P["ink"], outline=P["copper"], width=4)
    d.ellipse((22, 8, 86, 52), outline=P["gold"], width=2)
    # Head/mask.
    poly(d, [(38, 24), (55, 14), (74, 24), (71, 45), (56, 51), (40, 45)], P["bone"], P["ink"], 3)
    poly(d, [(43, 24), (55, 18), (68, 24), (62, 29), (47, 29)], P["bone_hi"])
    rect(d, (45, 33, 52, 37), P["ink"])
    rect(d, (60, 33, 68, 37), P["ink"])
    rect(d, (49, 34, 52, 36), P["red_hi"])
    rect(d, (61, 34, 64, 36), P["red_hi"])
    line(d, [(50, 43), (62, 43)], P["crimson"], 2)
    # Bell crown.
    poly(d, [(38, 22), (44, 5), (55, 13), (65, 2), (72, 22), (55, 17)], P["copper"], P["ink"], 2)
    rect(d, (54, 0, 57, 8), P["gold"], P["ink"])
    # Pendulum staff.
    line(d, [(85, 39), (94, 86), (80, 99)], P["ink"], 6)
    line(d, [(85, 39), (94, 86), (80, 99)], P["gold"], 2)
    d.ellipse((69, 84, 85, 100), fill=P["copper"], outline=P["ink"], width=3)
    d.ellipse((74, 89, 80, 95), fill=P["gold_hi"])
    # Floating rings.
    for x, y in [(8, 28), (94, 25), (11, 69)]:
        d.ellipse((x, y, x + 8, y + 8), outline=P["gold"], width=2)
    return image


def make_icon_attack() -> Image.Image:
    image, d = new_sprite(32, 32)
    d.ellipse((2, 2, 29, 29), fill=P["navy"], outline=P["copper"], width=2)
    line(d, [(7, 24), (24, 7)], P["ink"], 5)
    line(d, [(7, 24), (24, 7)], P["bone"], 3)
    line(d, [(7, 8), (24, 24)], P["red"], 4)
    poly(d, [(20, 21), (29, 23), (25, 29)], P["gold"], P["ink"])
    rect(d, (6, 22, 10, 27), P["copper"], P["ink"])
    return image


def make_icon_skill() -> Image.Image:
    image, d = new_sprite(32, 32)
    d.ellipse((2, 2, 29, 29), fill=P["navy"], outline=P["copper"], width=2)
    poly(d, [(16, 5), (26, 9), (24, 21), (16, 27), (8, 21), (6, 9)], P["teal"], P["ink"], 2)
    poly(d, [(16, 8), (22, 11), (21, 19), (16, 23)], P["blue_hi"])
    line(d, [(16, 8), (16, 23)], P["gold_hi"], 2)
    return image


def make_icon_power() -> Image.Image:
    image, d = new_sprite(32, 32)
    d.ellipse((2, 2, 29, 29), fill=P["navy"], outline=P["copper"], width=2)
    d.ellipse((7, 10, 25, 22), fill=P["bone"], outline=P["ink"], width=2)
    d.ellipse((12, 13, 20, 19), fill=P["crimson"], outline=P["ink"])
    rect(d, (15, 14, 17, 18), P["gold_hi"])
    for x in range(9, 25, 4):
        line(d, [(x, 7), (x + 1, 10)], P["gold"], 1)
        line(d, [(x, 22), (x + 1, 25)], P["gold"], 1)
    return image


def make_icon_exhaust() -> Image.Image:
    image, d = new_sprite(32, 32)
    d.ellipse((2, 2, 29, 29), fill=P["navy"], outline=P["crimson"], width=2)
    poly(d, [(17, 5), (24, 13), (22, 19), (27, 24), (20, 28), (11, 26), (7, 20), (11, 17), (9, 12), (14, 14)], P["red"], P["ink"], 1)
    poly(d, [(16, 15), (20, 20), (18, 25), (13, 23), (12, 19)], P["gold_hi"])
    return image


def make_icon_anchor() -> Image.Image:
    image, d = new_sprite(32, 32)
    d.ellipse((2, 2, 29, 29), fill=P["navy"], outline=P["copper"], width=2)
    poly(d, [(10, 12), (16, 5), (22, 12), (19, 12), (19, 22), (24, 22), (24, 26), (8, 26), (8, 22), (13, 22), (13, 12)], P["gold"], P["ink"], 1)
    rect(d, (15, 20, 17, 26), P["crimson"])
    d.ellipse((12, 19, 20, 27), outline=P["brass"], width=2)
    return image


def make_icon_echo() -> Image.Image:
    image, d = new_sprite(32, 32)
    for size, color in [(28, P["copper"]), (21, P["gold"]), (14, P["teal_hi"]), (7, P["bone_hi"])]:
        offset = (32 - size) // 2
        d.ellipse((offset, offset, offset + size, offset + size), outline=color, width=2)
    rect(d, (15, 13, 17, 20), P["ink"])
    return image


def make_resonance_ring() -> Image.Image:
    image, d = new_sprite(80, 80)
    d.ellipse((4, 4, 75, 75), outline=P["ink"], width=7)
    d.ellipse((5, 5, 74, 74), outline=P["copper"], width=4)
    d.ellipse((11, 11, 68, 68), outline=P["gold"], width=3)
    d.ellipse((18, 18, 61, 61), outline=P["blue_hi"], width=3)
    for x, y in [(40, 1), (40, 75), (1, 40), (75, 40)]:
        rect(d, (x - 2, y - 2, x + 2, y + 2), P["gold_hi"], P["ink"])
    line(d, [(40, 8), (40, 16)], P["gold_hi"], 2)
    line(d, [(40, 64), (40, 72)], P["gold_hi"], 2)
    line(d, [(8, 40), (16, 40)], P["gold_hi"], 2)
    line(d, [(64, 40), (72, 40)], P["gold_hi"], 2)
    return image


def load_font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    candidates = [
        r"C:\Windows\Fonts\msyhbd.ttc" if bold else r"C:\Windows\Fonts\msyh.ttc",
        r"C:\Windows\Fonts\simhei.ttf",
    ]
    for path in candidates:
        try:
            return ImageFont.truetype(path, size)
        except OSError:
            continue
    return ImageFont.load_default()


def paste_scaled(canvas: Image.Image, sprite: Image.Image, x: int, baseline: int, scale: int) -> None:
    scaled = sprite.resize((sprite.width * scale, sprite.height * scale), Image.Resampling.NEAREST)
    canvas.alpha_composite(scaled, (x, baseline - scaled.height))


def make_preview(assets: dict[str, Image.Image]) -> None:
    width, height = 1600, 900
    image = Image.new("RGBA", (width, height), P["ink"])
    d = ImageDraw.Draw(image)
    # Layered pixel-diorama backdrop.
    for y in range(height):
        t = y / height
        color = (
            int(7 + 16 * t),
            int(18 + 28 * t),
            int(48 + 37 * t),
            255,
        )
        d.line([(0, y), (width, y)], fill=color)
    for y in range(0, 510, 6):
        d.rectangle((0, y, width, y + 2), fill=(10, 24, 56, 70))
    # Copper clock halo.
    d.ellipse((930, 70, 1490, 630), outline=P["copper"], width=8)
    d.ellipse((978, 118, 1442, 582), outline=P["gold"], width=4)
    for angle in range(0, 360, 30):
        import math
        x1 = int(1210 + math.cos(math.radians(angle)) * 220)
        y1 = int(350 + math.sin(math.radians(angle)) * 220)
        x2 = int(1210 + math.cos(math.radians(angle)) * 250)
        y2 = int(350 + math.sin(math.radians(angle)) * 250)
        d.line([(x1, y1), (x2, y2)], fill=P["gold"], width=4)
    # Folded city skyline.
    skyline = [
        (0, 720), (0, 520), (140, 435), (270, 560), (410, 400), (560, 585), (710, 470),
        (860, 590), (1010, 430), (1170, 565), (1320, 455), (1600, 600), (1600, 900), (0, 900),
    ]
    d.polygon(skyline, fill=(15, 36, 69, 255))
    d.line(skyline[:-2], fill=P["teal"], width=4)
    # Perspective floor tiles.
    for y in range(690, 900, 28):
        d.line([(0, y), (width, y)], fill=(27, 65, 90, 160), width=2)
    for x in range(-300, 1800, 180):
        d.line([(x, 690), (x + 260, 900)], fill=(27, 65, 90, 100), width=2)
    # Character showcase.
    placements = [
        ("hero", assets["hero"], 650, 840, 5),
        ("ink_crawler", assets["ink_crawler"], 900, 838, 5),
        ("page_worm", assets["page_worm"], 1210, 838, 4),
        ("pollen_moth", assets["pollen_moth"], 1390, 838, 3),
    ]
    for _, sprite, x, baseline, scale in placements:
        shadow_w = sprite.width * scale * 0.7
        d.ellipse((x + (sprite.width * scale - shadow_w) / 2, baseline - 10, x + (sprite.width * scale + shadow_w) / 2, baseline + 18), fill=(3, 8, 20, 150))
        paste_scaled(image, sprite, x, baseline, scale)

    # Boss strip in the upper right.
    boss_keys = ["archive_warden", "garden_warden", "forge_warden", "belfry_warden"]
    for index, key in enumerate(boss_keys):
        sprite = assets[key]
        paste_scaled(image, sprite, 875 + index * 165, 430, 2)

    # Text and palette.
    title_font = load_font(92, True)
    eyebrow_font = load_font(22, True)
    body_font = load_font(25)
    label_font = load_font(18, True)
    d.text((72, 52), "余响牌匣  /  PIXEL 3D STYLE BOARD", font=eyebrow_font, fill=P["gold"])
    d.text((68, 92), "余响牌匣", font=title_font, fill=P["bone_hi"], stroke_width=4, stroke_fill=P["ink"])
    d.text((78, 205), "暗色奇幻 · 铜金机械 · 塔罗铭牌", font=body_font, fill=P["teal_hi"])
    # Palette swatches.
    swatches = ["ink", "blue", "teal", "copper", "gold", "bone", "crimson", "ember"]
    for index, key in enumerate(swatches):
        x = 78 + index * 76
        rect(d, (x, 258, x + 58, 316), P[key], P["ink"], 3)
        d.text((x, 322), key, font=label_font, fill=P["bone"])
    d.text((78, 378), "像素贴图 + 低分辨率渲染 + 手绘立体场景", font=body_font, fill=P["bone"])
    d.text((78, 416), "四区域守响者与拾响人角色设定预览", font=body_font, fill=P["bone_shadow"])
    # Card motif samples.
    card_font = load_font(24, True)
    for index, (key, label, color) in enumerate([
        ("icon_attack", "墨刃 / 攻击", P["red"]),
        ("icon_skill", "钟盾 / 技能", P["teal"]),
        ("icon_power", "旧日刻痕 / 能力", P["gold"]),
    ]):
        x = 78 + index * 184
        rect(d, (x, 574, x + 158, 844), (12, 28, 56, 255), P["ink"], 5)
        rect(d, (x + 3, 577, x + 155, 841), None, color, 2)
        icon = assets[key].resize((72, 72), Image.Resampling.NEAREST)
        image.alpha_composite(icon, (x + 43, 592))
        d.text((x + 18, 692), label, font=label_font, fill=P["bone_hi"])
        d.text((x + 18, 726), "金属铭牌", font=load_font(15), fill=P["bone_shadow"])
        d.text((x + 18, 750), "与记忆残页质感", font=load_font(15), fill=P["bone_shadow"])
    # Foot line.
    d.rectangle((0, 878, width, 900), fill=P["ink"])
    d.text((78, 880), "Unity 2022.3 · Built-in Render Pipeline · Procedural Pixel 3D Diorama", font=label_font, fill=P["copper"])
    image.convert("RGB").save(DOCS_DIR / "pixel_style_preview.png")


def make_enemy_lineup(assets: dict[str, Image.Image]) -> None:
    width, height = 1600, 900
    image = Image.new("RGBA", (width, height), P["ink"])
    d = ImageDraw.Draw(image)
    for y in range(height):
        t = y / height
        d.line([(0, y), (width, y)], fill=(int(7 + 12 * t), int(18 + 21 * t), int(48 + 29 * t), 255))
    for y in range(0, height, 8):
        d.rectangle((0, y, width, y + 2), fill=(8, 22, 52, 90))
    d.text((64, 48), "ENEMY STYLE LINEUP  /  八种普通敌人", font=load_font(24, True), fill=P["gold"])
    d.text((60, 84), "普通遭遇风格谱系", font=load_font(62, True), fill=P["bone_hi"], stroke_width=3, stroke_fill=P["ink"])
    d.text((66, 164), "每个区域两位敌人：一主一轮替，轮廓、体态与行动节奏均不同。", font=load_font(22), fill=P["bone_shadow"])

    entries = [
        ("archive", "墨渍爬虫", "ink_crawler", P["crimson"]),
        ("archive", "空页游魂", "blank_haunt", P["copper"]),
        ("garden", "铜粉鳞蛾", "pollen_moth", P["verdigris"]),
        ("garden", "镜水蝾螈", "mirror_newt", P["teal"]),
        ("forge", "炉渣齿轮", "slag_gear", P["ember"]),
        ("forge", "熔渣炉犬", "ember_hound", P["red"]),
        ("belfry", "折页书虫", "page_worm", P["blue_hi"]),
        ("belfry", "钟摆侍从", "pendulum_acolyte", P["gold"]),
    ]
    cell_w = 360
    cell_h = 302
    start_x = 56
    start_y = 220
    for index, (region, title, key, accent) in enumerate(entries):
        col = index % 4
        row = index // 4
        x = start_x + col * 377
        y = start_y + row * 326
        rect(d, (x, y, x + cell_w, y + cell_h), (9, 25, 52, 230), P["ink"], 3)
        rect(d, (x + 3, y + 3, x + cell_w - 3, y + 7), accent)
        d.text((x + 16, y + 14), region.upper(), font=load_font(14, True), fill=accent)
        sprite = assets[key]
        fit_scale = min(4, 280 // sprite.width, 196 // sprite.height)
        scaled = sprite.resize((sprite.width * fit_scale, sprite.height * fit_scale), Image.Resampling.NEAREST)
        px = x + (cell_w - scaled.width) // 2
        baseline = y + 220
        d.ellipse((px + scaled.width * 0.18, baseline - 12, px + scaled.width * 0.82, baseline + 16), fill=(3, 8, 22, 150))
        image.alpha_composite(scaled, (px, baseline - scaled.height))
        d.text((x + cell_w // 2, y + 242), title, font=load_font(25, True), fill=P["bone_hi"], anchor="ma")
        d.text((x + cell_w // 2, y + 276), "POINT PIXEL · 3D BILLBOARD", font=load_font(12, True), fill=P["bone_shadow"], anchor="ma")
    d.text((64, 858), "余响牌匣  ·  四区普通遭遇设定  ·  像素点阵贴图 / 程序化立体场景", font=load_font(17, True), fill=P["copper"])
    image.convert("RGB").save(DOCS_DIR / "enemy_lineup_preview.png")


def make_hero_hd_preview(hero_hd: Image.Image) -> None:
    image = Image.new("RGBA", (1000, 900), P["ink"])
    d = ImageDraw.Draw(image)
    for y in range(900):
        t = y / 900
        d.line([(0, y), (1000, y)], fill=(int(7 + 12 * t), int(18 + 23 * t), int(48 + 31 * t), 255))
    d.rectangle((0, 760, 1000, 900), fill=(6, 16, 38, 255))
    d.rectangle((0, 0, 10, 900), fill=P["crimson"])
    d.rectangle((12, 0, 16, 900), fill=P["teal"])
    d.ellipse((510, 70, 950, 510), outline=P["copper"], width=4)
    d.ellipse((536, 96, 924, 484), outline=P["gold"], width=2)
    d.text((62, 58), "HD PIXEL CHARACTER  /  主角重绘", font=load_font(22, True), fill=P["gold"])
    d.text((58, 96), "拾响人", font=load_font(74, True), fill=P["bone_hi"], stroke_width=4, stroke_fill=P["ink"])
    d.text((64, 190), "钟楼拾响人 · 双倍像素密度", font=load_font(25, True), fill=P["teal_hi"])
    d.text((64, 248), "深靛长外套 · 半面钟楼冠", font=load_font(22), fill=P["bone"])
    d.text((64, 284), "单边共鸣镜 · 铜质牌匣", font=load_font(22), fill=P["bone"])
    d.text((64, 320), "三张记忆牌 · 成组干净高光", font=load_font(22), fill=P["bone"])
    d.text((64, 384), "减少散点与抖动噪点", font=load_font(20, True), fill=P["gold"])
    d.text((64, 418), "保留清晰轮廓和大色块", font=load_font(20), fill=P["bone_shadow"])
    for index, key in enumerate(["ink", "blue", "teal", "copper", "gold", "bone", "crimson"]):
        x = 64 + index * 50
        rect(d, (x, 484, x + 38, 522), P[key], P["ink"], 2)
    hero = hero_hd.resize((hero_hd.width * 5, hero_hd.height * 5), Image.Resampling.NEAREST)
    image.alpha_composite(hero, (430, 90))
    d.rectangle((60, 830, 940, 834), fill=P["copper"])
    d.text((64, 848), "96 × 120 高清像素贴图  ·  PPU 64  ·  最近邻采样", font=load_font(18, True), fill=P["bone_shadow"])
    image.convert("RGB").save(DOCS_DIR / "hero_hd_preview.png")


def main() -> None:
    assets = {
        "hero": make_hero(),
        "ink_crawler": make_ink_crawler(),
        "blank_haunt": make_blank_haunt(),
        "page_worm": make_page_worm(),
        "pollen_moth": make_pollen_moth(),
        "mirror_newt": make_mirror_newt(),
        "slag_gear": make_slag_gear(),
        "ember_hound": make_ember_hound(),
        "pendulum_acolyte": make_pendulum_acolyte(),
        "archive_warden": make_archive_warden(),
        "garden_warden": make_garden_warden(),
        "forge_warden": make_forge_warden(),
        "belfry_warden": make_belfry_warden(),
        "icon_attack": make_icon_attack(),
        "icon_skill": make_icon_skill(),
        "icon_power": make_icon_power(),
        "icon_exhaust": make_icon_exhaust(),
        "icon_anchor": make_icon_anchor(),
        "icon_echo": make_icon_echo(),
        "resonance_ring": make_resonance_ring(),
        "shadow_blob": make_shadow_blob(),
        "card_back": make_card_back(),
        "glow_blob": make_glow_blob(),
        "backdrop_archive": make_backdrop_archive(),
        "backdrop_garden": make_backdrop_garden(),
        "backdrop_forge": make_backdrop_forge(),
        "backdrop_belfry": make_backdrop_belfry(),
        "backdrop_title": make_backdrop_title(),
    }
    assets.update(make_status_icons())
    assets.update(make_ui_icons())
    for key in CARD_ART_KEYS:
        assets["cardart_" + key] = make_card_art(key)
    character_keys = [
        "hero",
        "ink_crawler",
        "blank_haunt",
        "page_worm",
        "pollen_moth",
        "mirror_newt",
        "slag_gear",
        "ember_hound",
        "pendulum_acolyte",
        "archive_warden",
        "garden_warden",
        "forge_warden",
        "belfry_warden",
    ]
    hero_hd = make_hero_hd()
    raw_keys = {
        "shadow_blob",
        "card_back",
        "glow_blob",
        "backdrop_archive",
        "backdrop_garden",
        "backdrop_forge",
        "backdrop_belfry",
        "backdrop_title",
        "status_strength",
        "status_weak",
        "status_vulnerable",
        "status_block",
        "status_regen",
        "status_thorns",
        "ui_menu",
        "ui_deck",
        "ui_draw",
        "ui_discard",
        "ui_exhaust",
    }
    for name, sprite in assets.items():
        if name in raw_keys:
            save(sprite, name)
        elif name in character_keys:
            hd_sprite = hero_hd if name == "hero" else make_hd_character(sprite, name)
            save(polish(hd_sprite), name)
        else:
            save(polish(sprite), name)

    preview_assets = {k: polish(v) for k, v in assets.items() if k not in raw_keys}
    preview_assets["hero"] = polish(hero_hd.resize((48, 60), Image.Resampling.NEAREST))
    make_preview(preview_assets)
    make_enemy_lineup(preview_assets)
    make_hero_hd_preview(polish(hero_hd))
    print(f"Generated {len(assets)} assets in {ART_DIR}; 13 character sprites are 2× HD, all polished")
    print(f"Style preview: {DOCS_DIR / 'pixel_style_preview.png'}")
    print(f"Enemy lineup: {DOCS_DIR / 'enemy_lineup_preview.png'}")
    print(f"Hero preview: {DOCS_DIR / 'hero_hd_preview.png'}")


if __name__ == "__main__":
    main()
