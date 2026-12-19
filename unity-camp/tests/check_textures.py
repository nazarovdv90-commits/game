"""Validate generated variants and atlas placement; not a Unity import test."""
from pathlib import Path
from hashlib import sha256
from PIL import Image, ImageChops

assets = Path(__file__).resolve().parents[1] / 'Assets'
groups = ('forest_floor', 'steppe_soil', 'savanna_soil', 'cliff', 'bark', 'foliage', 'stream_water')
hashes = set()
for group in groups:
    atlas = Image.open(assets / 'Resources' / 'TextureAtlases' / f'{group}_atlas.png').convert('RGB')
    assert atlas.size == (1024, 1024)
    for i in range(10):
        path = assets / 'Art' / 'GeneratedTextures' / f'{group}_{i+1:02}.png'
        image = Image.open(path).convert('RGB')
        assert image.size == (256, 256)
        hashes.add(sha256(image.tobytes()).digest())
        x, y = (i % 4) * 256, (i // 4) * 256
        assert ImageChops.difference(image, atlas.crop((x, y, x + 256, y + 256))).getbbox() is None
assert len(hashes) == 70
print('PASS: 70 distinct texture variants and atlas placement (not a Unity rendering test)')
