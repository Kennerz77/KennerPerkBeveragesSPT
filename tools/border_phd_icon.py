r"""
PhD Flopper's HUD icon (icons/phd.png) came without the rim the other eight have (user, 2026-11-29: "phd needs a border
like the others"). The others fill the whole 256x256 canvas: a shield with a ~4 px pale rim tinted toward the shield's
colour, a dark line inside it, and a soft glow at the bottom tip. Here PhD's shield is stretched to the same canvas, cut to
Jugger-Nog's exact silhouette (its alpha, glow tip included), and given the same rim in PhD's purple.

The original is kept as tools/phd_noborder.png (made on the first run; later runs start from it).
Run: C:\Git\.venv\Scripts\python.exe -I tools\border_phd_icon.py
"""
import os

import numpy as np
from PIL import Image

ICONS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'icons')
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'phd_noborder.png')   # not in icons: the build ships every icons png
OUT = os.path.join(ICONS, 'phd.png')
TEMPLATE = os.path.join(ICONS, 'jugg.png')

RIM_OUT = np.array([222, 210, 222.])     # the rim's outer edge: pale, a touch of lavender (the others' cream tinted)
RIM_MID = np.array([170, 152, 186.])
DARK = np.array([52, 38, 70.])          # the dark line inside the rim


def Steps(mask, most=12):
    """How far in from the edge each pixel is (in pixels, round-ish: plus-shaped and square erosions taken in turn)."""
    d = np.zeros(mask.shape)
    m = mask.copy()
    for k in range(most):
        p = np.pad(m, 1)
        e = p[1:-1, 1:-1] & p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
        if k % 2:
            e &= p[:-2, :-2] & p[:-2, 2:] & p[2:, :-2] & p[2:, 2:]
        d += m
        m = e
    return d + m * 0


def main():
    if not os.path.exists(SRC):
        os.replace(OUT, SRC)
    phd = Image.open(SRC).convert('RGBA')
    tpl = np.asarray(Image.open(TEMPLATE).convert('RGBA')).astype(np.float64)
    n = tpl.shape[0]

    # PhD's shield stretched over the whole canvas, like the others
    body = phd.crop(phd.getbbox()).resize((n, n), Image.LANCZOS)
    rgb = np.asarray(body).astype(np.float64)[..., :3]
    # Its fill colour at the empty edges (where the stretched shield's own edge was soft)
    fill = np.median(rgb[40:60, 20:40].reshape(-1, 3), axis=0)
    a_body = np.asarray(body).astype(np.float64)[..., 3:4] / 255
    rgb = rgb * a_body + fill * (1 - a_body)

    # Distance in from the template's edge (the canvas border counts as edge)
    alpha = tpl[..., 3]
    inside = np.pad(alpha > 200, 1)
    d = Steps(inside)[1:-1, 1:-1][..., None]

    rim = np.where(d < 2.5, RIM_OUT + (RIM_MID - RIM_OUT) * (d / 2.5),
                   RIM_MID + (DARK - RIM_MID) * np.clip((d - 2.5) / 2.5, 0, 1))
    to_body = np.clip((d - 5.0) / 2.0, 0, 1)
    out = rim * (1 - to_body) + rgb * to_body
    # The glow tip below the shield (template alpha < 200): the rim colour, the template's alpha
    out = np.where((alpha < 200)[..., None], RIM_OUT * 0.85, out)
    img = np.dstack([np.clip(out, 0, 255), alpha]).astype(np.uint8)
    Image.fromarray(img, 'RGBA').save(OUT)
    print('wrote', OUT)


if __name__ == '__main__':
    main()
