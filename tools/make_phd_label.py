"""
PHD Flopper's bottle label (user, 2026-11-26: the PHD bottle showed Widow's Wine's label).

BO3 has no PHD bottle: ours is Widow's Wine's bottle in PHD's lavender (BottleImporter). This makes its label from
Widow's own: the dark disc and torn rim kept (rim recoloured), Widow's ink (name, ring, spider shield) painted out,
and PHD's drawn in its place: "PHD" over the top, "FLOPPER" under, the ring, and PHD's shield (icons/phd.png).

Out: labels/i_wpn_t7_zmb_perk_bottle_paper_phd_c.png (1024 px), read by BottleImporter for the PHD bottle.
Run: C:\\Git\\.venv\\Scripts\\python.exe -I tools\\make_phd_label.py
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
EXPORT = os.environ.get('KZ_EXPORT_ROOT') or r'E:\Greyhound boz\exported_files\black_ops_3'
SRC = os.path.join(EXPORT, 'xmodels', 'wpn_t7_zmb_perk_bottle_wido_world', '_images',
                   'mtl_wpn_t7_zmb_perk_bottle_paper_wido', 'i_wpn_t7_zmb_perk_bottle_paper_wido_c.png')
ICON = os.path.join(ROOT, 'icons', 'phd.png')
OUT_DIR = os.path.join(ROOT, 'labels')
OUT = os.path.join(OUT_DIR, 'i_wpn_t7_zmb_perk_bottle_paper_phd_c.png')
FONT = r'C:\Windows\Fonts\georgiab.ttf'
CAP_SRC = os.path.join(EXPORT, 'xmodels', 'wpn_t7_zmb_perk_bottle_wido_world', '_images',
                       'mtl_wpn_t7_zmb_perk_bottle_metal_wido', 'i_wpn_t7_zmb_perk_bottle_metal_wido_c.png')
CAP_OUT = os.path.join(OUT_DIR, 'i_wpn_t7_zmb_perk_bottle_metal_phd_c.png')

N = 1024
INK = np.array([150, 95, 225], np.float32)  # PHD's lavender, about as bright as Widow's red ink on the dark


def box_blur(a, r):
    """Separable box blur (edges clamped), r in pixels, over the first two axes."""
    if r < 1:
        return a
    k = 2 * r + 1
    for axis in (0, 1):
        pad = [(0, 0)] * a.ndim
        pad[axis] = (r + 1, r)
        p = np.pad(a, pad, mode='edge')
        c = np.cumsum(p, axis=axis)
        hi = np.take(c, range(k, k + a.shape[axis]), axis=axis)
        lo = np.take(c, range(0, a.shape[axis]), axis=axis)
        a = (hi - lo) / k
    return a


def blur(a, r):
    for _ in range(3):
        a = box_blur(a, r)
    return a


def main():
    src = Image.open(SRC).convert('RGBA').resize((N, N), Image.LANCZOS)
    a = np.asarray(src).astype(np.float32)
    rgb, alpha = a[..., :3], a[..., 3]

    # The disc: from the alpha's extent
    ys, xs = np.nonzero(alpha > 128)
    cx, cy = (xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2
    rx, ry = (xs.max() - xs.min()) / 2, (ys.max() - ys.min()) / 2
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
    d = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
    print(f'disc centre ({cx:.0f}, {cy:.0f}) radii ({rx:.0f}, {ry:.0f})')

    red = rgb[..., 0] - np.maximum(rgb[..., 1], rgb[..., 2])
    ink = np.clip((red - 18) / 40, 0, 1) * (alpha > 8)
    # Where the red ink sits, by distance from the middle (to place ours where Widow's was)
    for lo in np.arange(0, 1.05, 0.05):
        sel = (d >= lo) & (d < lo + 0.05)
        print(f'  d {lo:.2f}: ink {ink[sel].mean():.3f}')

    RIM = 0.88
    inner = (d < RIM).astype(np.float32)
    # Grown a little so no red fringe is left round the painted-out ink
    erase = np.clip(blur(ink * inner, 2) * 3, 0, 1) * inner

    # Paint out: the background from what's around (masked blur, wide then fine)
    keep = 1 - erase
    fill = np.zeros_like(rgb)
    got = np.zeros(alpha.shape, np.float32)
    for r in (40, 16, 6):
        w = blur(keep, r)
        f = blur(rgb * keep[..., None], r) / np.maximum(w, 1e-4)[..., None]
        use = (w > 0.05).astype(np.float32) * (1 - got)
        fill += f * use[..., None]
        got = np.clip(got + use, 0, 1)
    # The disc's scratches and grain, borrowed from a turned copy of itself where that copy isn't ink
    turned = np.asarray(src.rotate(137, resample=Image.BILINEAR, center=(cx, cy))).astype(np.float32)
    t_rgb = turned[..., :3]
    t_red = np.clip((t_rgb[..., 0] - np.maximum(t_rgb[..., 1], t_rgb[..., 2]) - 18) / 40, 0, 1)
    detail = (t_rgb - blur(t_rgb, 6)) * (1 - t_red)[..., None] * (turned[..., 3:4] > 128)
    fill = np.clip(fill + detail * 0.9, 0, 255)
    rgb = rgb * keep[..., None] + fill * erase[..., None]
    # Anything reddish left inside goes grey (the disc is near black)
    grey = rgb.mean(axis=2, keepdims=True)
    left = np.clip((rgb[..., 0] - np.maximum(rgb[..., 1], rgb[..., 2]) - 6) / 20, 0, 1)[..., None] * inner[..., None]
    rgb = rgb * (1 - left) + grey * left

    # The torn rim, red -> PHD's lavender (same brightness)
    rim = np.clip((red - 10) / 30, 0, 1) * (1 - inner)
    lum = rgb.max(axis=2, keepdims=True)
    lav = lum * (INK / INK.max())
    rgb = rgb * (1 - rim[..., None]) + lav * rim[..., None]

    # ---- PHD's ink, drawn as a mask
    mask = Image.new('L', (N, N), 0)
    dr = ImageDraw.Draw(mask)
    s = (rx + ry) / 2

    # The ring round the shield
    rr = 0.605  # on Widow's old ring (its trace stays faintly)
    w = max(4, int(s * 0.022))
    dr.ellipse([cx - rx * rr, cy - ry * rr, cx + rx * rr, cy + ry * rr], outline=255, width=w)

    # The shield: outline and the symbol from PHD's icon
    icon = Image.open(ICON).convert('RGBA')
    ia = np.asarray(icon).astype(np.float32)
    shape = (ia[..., 3] > 128).astype(np.uint8) * 255
    symbol = ((ia[..., 3] > 128) & (ia[..., :3].mean(axis=2) > 140)).astype(np.uint8) * 255
    sh = int(s * 0.78)  # shield height
    sw = int(sh * icon.width / icon.height)
    shape_i = Image.fromarray(shape).resize((sw, sh), Image.LANCZOS)
    symbol_i = Image.fromarray(symbol).resize((sw, sh), Image.LANCZOS)
    edge = max(3, int(s * 0.02)) | 1
    outline = np.asarray(shape_i).astype(np.int16) - np.asarray(shape_i.filter(ImageFilter.MinFilter(edge * 2 + 1))).astype(np.int16)
    shield = np.clip(outline, 0, 255).astype(np.float32)
    # The symbol, kept clear of the outline
    sym = np.asarray(symbol_i.filter(ImageFilter.MinFilter(3))).astype(np.float32)
    shield = np.maximum(shield, sym)
    ox, oy = int(cx - sw / 2), int(cy - sh / 2 + s * 0.01)
    mask.paste(Image.fromarray(shield.astype(np.uint8)), (ox, oy), Image.fromarray(shield.astype(np.uint8)))

    # The name round the ring: PHD over the top, FLOPPER under
    def arc_text(text, size, radius, centre_deg, top):
        font = ImageFont.truetype(FONT, size)
        widths = [font.getlength(ch) for ch in text]
        spacing = size * 0.12
        total = sum(widths) + spacing * (len(text) - 1)
        span = total / radius  # radians along the arc
        # Top: left to right clockwise over the top; bottom: left to right anticlockwise under
        ang = math.radians(centre_deg) + (span / 2 if top else -span / 2)
        for ch, cw in zip(text, widths):
            step = (cw + spacing) / radius
            mid = ang - (cw / 2) / radius if top else ang + (cw / 2) / radius
            px = cx + math.cos(mid) * radius * rx / s
            py = cy - math.sin(mid) * radius * ry / s
            glyph = Image.new('L', (size * 2, size * 2), 0)
            ImageDraw.Draw(glyph).text((size, size), ch, font=font, fill=255, anchor='mm')
            rot = math.degrees(mid) - 90 if top else math.degrees(mid) + 90
            glyph = glyph.rotate(rot, resample=Image.BICUBIC)
            mask.paste(255, (int(px - size), int(py - size)), glyph)
            ang = ang - step if top else ang + step

    arc_text('PHD', int(s * 0.25), s * 0.735, 90, True)
    arc_text('FLOPPER', int(s * 0.17), s * 0.735, 270, False)

    m = np.asarray(mask.filter(ImageFilter.GaussianBlur(0.8))).astype(np.float32) / 255
    # Worn like Widow's ink: the disc's own grain eats into it a little
    g = rgb.mean(axis=2)
    wear = np.clip(1 - np.abs(g - blur(g, 4)) / 40, 0.55, 1)
    m = m * wear * inner
    ink_rgb = INK[None, None, :] * (0.8 + 0.25 * (g / 255)[..., None])
    rgb = rgb * (1 - m[..., None]) + ink_rgb * m[..., None]

    out = np.dstack([np.clip(rgb, 0, 255), alpha]).astype(np.uint8)
    os.makedirs(OUT_DIR, exist_ok=True)
    Image.fromarray(out, 'RGBA').save(OUT)
    print('wrote', OUT)

    # The cap and neck foil: Widow's dark red turned to PHD's purple
    cap = Image.open(CAP_SRC).convert('RGBA')
    c = np.asarray(cap).astype(np.float32)
    r, g = c[..., 0], c[..., 1]
    c[..., 0], c[..., 2] = r * 0.8, np.maximum(c[..., 2], r * 1.15)
    Image.fromarray(np.clip(c, 0, 255).astype(np.uint8), 'RGBA').save(CAP_OUT)
    print('wrote', CAP_OUT)


if __name__ == '__main__':
    sys.exit(main())
