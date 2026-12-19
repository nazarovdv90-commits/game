"""Build 1000 portrait variants from eight illustrated sources (Pillow required).
The 100-cell pages contain repeated faces with light crop/color changes, not
1000 independently illustrated people. Index 0/1 uses source 1/2 respectively.
"""
from pathlib import Path
from PIL import Image, ImageEnhance, ImageOps
import random

root = Path(__file__).resolve().parents[1] / 'Assets'
src = root / 'Art' / 'PortraitSources'
out = root / 'Resources' / 'Portraits'
out.mkdir(parents=True, exist_ok=True)
for group, count in (('man', 300), ('woman', 300), ('boy', 200), ('girl', 200)):
    originals = [Image.open(src / f'{group}_{i:02}.png').convert('RGB') for i in (1, 2)]
    for page in range(count // 100):
        atlas = Image.new('RGB', (960, 960))
        for slot in range(100):
            index = page * 100 + slot
            rng = random.Random(4789 + index * 37 + len(group) * 729)
            image = originals[index % 2]
            width, height = image.size
            # Modest reframing preserves identity; different files are not new faces.
            side = int(min(width, height) * rng.uniform(.85, .98))
            left = rng.randrange(max(1, width - side + 1)); top = rng.randrange(max(1, height - side + 1))
            image = image.crop((left, top, left + side, top + side))
            if (index // 2) % 2: image = ImageOps.mirror(image)
            image = ImageEnhance.Color(image).enhance(rng.uniform(.88, 1.12))
            image = ImageEnhance.Brightness(image).enhance(rng.uniform(.93, 1.07))
            image = image.resize((96, 96), Image.Resampling.LANCZOS)
            atlas.paste(image, ((slot % 10) * 96, (slot // 10) * 96))
        atlas.save(out / f'{group}_{page:02}.jpg', quality=92, subsampling=0, optimize=True)
        print(f'{group} page {page}: 100 variants')
