"""PHD Flopper's emission map: its own colour on the round sign and the bulb, black elsewhere.

The machine's whole body is one material, so with its colour map as the emission map the whole machine glowed in the
dark (user, 2026-12-02: "phd machine glows in the dark and is bright"). Writes:
  - UnityAssets/.../mtl_p7_zm_vending_nuke_e.png: PerkImporter takes a material's _e.png as its emission map (and gives
    it the colour maps' vibrance) the next time the bundle is built;
  - glow/phd.png (vibrance already in): shipped beside the plugin, which puts it on a machine whose bundle still
    lights the whole colour map (PerkMachine.SetupGlow).
Run with the project venv.
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, ".."))
DIR = os.path.join(ROOT, "UnityAssets", "Perks", "Baked", "p7_zm_vending_nuke", "_images", "mtl_p7_zm_vending_nuke")

# Circles on the 512 px texture (x, y, radius): the round sign (top left) and the lit yellow bulb
LIT = [(81, 81, 77), (334, 417, 18)]

# PerkImporter.Vibrant's
SATURATION, CONTRAST = 1.35, 1.08


def vibrant(img):
    c = np.asarray(img, dtype=np.float32) / 255.0
    v = c.max(axis=2, keepdims=True)
    lo = c.min(axis=2, keepdims=True)
    s = np.where(v > 0, (v - lo) / np.maximum(v, 1e-6), 0)
    s2 = np.clip(s * SATURATION, 0, 1)
    k = np.where(s > 0, s2 / np.maximum(s, 1e-6), 1)
    o = v - (v - c) * k  # same hue and value, saturation scaled
    o = np.clip((o - 0.5) * CONTRAST + 0.5, 0, 1)
    return Image.fromarray((o * 255 + 0.5).astype(np.uint8), "RGB")


def main():
    # The 2x colour map the importer uses when there is one (tools/upscale_textures.py)
    big = os.path.join(ROOT, "upscaled", "mtl_p7_zm_vending_nuke_c.png")
    colour = Image.open(big if os.path.exists(big) else os.path.join(DIR, "mtl_p7_zm_vending_nuke_c.png")).convert("RGB")
    s = colour.size[0] / 512.0
    mask = Image.new("L", colour.size, 0)
    draw = ImageDraw.Draw(mask)
    for x, y, r in LIT:
        draw.ellipse(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(1.5 * s))
    black = Image.new("RGB", colour.size, (0, 0, 0))

    path = os.path.join(DIR, "mtl_p7_zm_vending_nuke_e.png")
    Image.composite(colour, black, mask).save(path)
    print("wrote", os.path.normpath(path), colour.size)

    os.makedirs(os.path.join(ROOT, "glow"), exist_ok=True)
    path = os.path.join(ROOT, "glow", "phd.png")
    Image.composite(vibrant(colour), black, mask).save(path)
    print("wrote", path)


if __name__ == "__main__":
    main()
