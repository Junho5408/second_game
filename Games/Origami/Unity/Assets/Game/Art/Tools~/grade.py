"""Shared grade pass (ARCHITECTURE §14.8): value x0.85, saturation -15 %, faint tileable value noise (amplitude 3 %).
Also normal-map resize with renormalisation and metal-gloss packing. Deterministic (fixed seed)."""
import numpy as np
from PIL import Image

VALUE = 0.85
SAT = 0.85
NOISE_AMP = 0.03
SEED = 24

def _tile_noise(size, cells, rng):
    """Tileable value noise in [-1, 1]: random grid (wrapped), bicubic-upsampled from a 3x3 tiling, centre crop."""
    g = rng.uniform(-1, 1, (cells, cells)).astype(np.float32)
    big = np.tile(g, (3, 3))
    im = Image.fromarray(big, mode='F').resize((size * 3, size * 3), Image.BICUBIC)
    a = np.asarray(im)[size:2 * size, size:2 * size]
    return a / max(1e-6, np.abs(a).max())

def value_noise(size, seed=SEED):
    rng = np.random.default_rng(seed)
    n = 0.65 * _tile_noise(size, 6, rng) + 0.35 * _tile_noise(size, 24, rng)
    return n / max(1e-6, np.abs(n).max())

def grade(img, seed=SEED, value=VALUE, target_mean=None):
    """Shared grade. value: brightness factor (VALUE for every colour map). The hero paper is the one exception
    (DECISIONS 2026-11-29, review ORIGAMI-024 W-3): value=1.0 and target_mean=0.97, i.e. the result is rescaled so its
    mean (all channels) is 0.97 — a detail map that multiplies the sheet colours without darkening them."""
    rgba = img.convert('RGBA') if img.mode in ('RGBA', 'LA') else None
    rgb = np.asarray(img.convert('RGB')).astype(np.float32) / 255.0
    lum = (rgb * np.array([0.299, 0.587, 0.114], np.float32)).sum(-1, keepdims=True)
    rgb = lum + (rgb - lum) * SAT
    rgb = rgb * value
    h, w = rgb.shape[:2]
    n = value_noise(max(h, w), seed)[:h, :w][..., None]
    rgb = rgb * (1.0 + NOISE_AMP * n)
    if target_mean is not None:
        rgb = rgb * (target_mean / max(1e-6, float(rgb.mean())))
    out = Image.fromarray((np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB')
    if rgba is not None:
        out.putalpha(rgba.getchannel('A'))
    return out

def resize_color(img, size):
    return img.resize((size, size), Image.LANCZOS) if img.size != (size, size) else img

def resize_normal(img, size):
    im = img.convert('RGB')
    if im.size != (size, size):
        im = im.resize((size, size), Image.LANCZOS)
    n = np.asarray(im).astype(np.float32) / 255.0 * 2 - 1
    l = np.linalg.norm(n, axis=-1, keepdims=True)
    n = n / np.maximum(l, 1e-6)
    return Image.fromarray((np.clip(n * 0.5 + 0.5, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB')

def tile2x2(img):
    w, h = img.size
    out = Image.new(img.mode, (w * 2, h * 2))
    for x in (0, w):
        for y in (0, h):
            out.paste(img, (x, y))
    return out

def metal_gloss(metal, rough, size):
    m = metal.convert('L').resize((size, size), Image.LANCZOS)
    r = rough.convert('L').resize((size, size), Image.LANCZOS)
    a = Image.fromarray(255 - np.asarray(r), 'L')
    return Image.merge('RGBA', (m, m, m, a))
