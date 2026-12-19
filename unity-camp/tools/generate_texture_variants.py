"""Rebuild 70 derived texture variants and seven 4x4 atlases.

Requires Pillow and NumPy. The outputs are transformations of the project's
existing images, not 70 independently painted or AI-generated source images.
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageEnhance

root = Path(__file__).resolve().parents[1] / 'Assets'
resources = root / 'Resources'
variants = root / 'Art' / 'GeneratedTextures'
atlases = resources / 'TextureAtlases'
variants.mkdir(parents=True, exist_ok=True)
atlases.mkdir(parents=True, exist_ok=True)
categories = ('forest_floor', 'steppe_soil', 'savanna_soil', 'cliff', 'bark', 'foliage', 'stream_water')
size = 256
for group, name in enumerate(categories):
    original = Image.open(resources / (name + '.png')).convert('RGB').resize((size, size), Image.Resampling.LANCZOS)
    # Common soft edge color gives neighbouring atlas cells a smooth transition.
    mean = np.asarray(original, dtype=np.float32).mean(axis=(0, 1))
    y, x = np.mgrid[:size, :size]
    edge = np.minimum.reduce([x, y, size - 1 - x, size - 1 - y]) / (size * .09)
    edge = np.clip(edge, 0, 1)
    edge = edge * edge * (3 - 2 * edge)
    images = []
    for i in range(10):
        rng = np.random.default_rng(9181 + group * 101 + i)
        im = original.transpose((Image.Transpose.ROTATE_90, Image.Transpose.ROTATE_180,
                                 Image.Transpose.ROTATE_270, Image.Transpose.FLIP_LEFT_RIGHT,
                                 Image.Transpose.FLIP_TOP_BOTTOM)[i % 5])
        im = ImageEnhance.Contrast(im).enhance(.86 + .035 * (i % 6))
        arr = np.asarray(im, dtype=np.float32).copy()
        color = np.array([rng.uniform(.90, 1.10), rng.uniform(.90, 1.10), rng.uniform(.90, 1.10)])
        phase = rng.uniform(0, 2 * np.pi)
        waves = 1 + .07 * np.sin(x * (2 * np.pi / size) + phase) * np.cos(y * (2 * np.pi / size) + phase * .7)
        arr = arr * color * waves[:, :, None]
        arr = arr * edge[:, :, None] + mean * (1 - edge[:, :, None])
        out = Image.fromarray(np.uint8(np.clip(arr, 0, 255)), 'RGB')
        out.save(variants / f'{name}_{i + 1:02}.png', optimize=True)
        images.append(out)
    atlas = Image.new('RGB', (size * 4, size * 4))
    for i in range(16):
        atlas.paste(images[i % 10], ((i % 4) * size, (i // 4) * size))
    atlas.save(atlases / (name + '_atlas.png'), optimize=True)
    print(f'{name}: 10 variants + atlas')
