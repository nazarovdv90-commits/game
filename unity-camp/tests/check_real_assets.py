"""Static checks only; do not replace importing and rendering in Unity."""
from pathlib import Path
from PIL import Image
root = Path(__file__).resolve().parents[1] / 'Assets' / 'Resources'
for folder in [*(root / 'RealMaterials' / name for name in ('forest_floor', 'dry_ground', 'bark', 'stone_wall', 'rock')), root / 'RealBoulder']:
    for name in ('albedo.jpg', 'normal.jpg'):
        with Image.open(folder / name) as image:
            assert image.size == (1024, 1024), (folder, name, image.size)
            image.verify()
    meta = (folder / 'normal.jpg.meta').read_text()
    assert 'textureType: 1' in meta and 'sRGBTexture: 0' in meta
obj = root / 'RealBoulder' / 'boulder.obj'
counts = {'v': 0, 'vt': 0, 'vn': 0, 'f': 0}
with obj.open() as f:
    for line in f:
        kind = line.split(' ', 1)[0]
        if kind in counts:
            counts[kind] += 1
assert counts == {'v': 67042, 'vt': 67042, 'vn': 67042, 'f': 66122}, counts
print('Real assets: static image, normal importer and mesh counts OK')
