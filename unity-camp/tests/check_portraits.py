"""Check portrait atlas capacity, cell diversity and demographics arithmetic.
These checks do not claim the variants represent independently drawn people.
"""
from pathlib import Path
from hashlib import sha256
from PIL import Image

assets = Path(__file__).resolve().parents[1] / 'Assets'
for group, pages in (('man', 3), ('woman', 3), ('boy', 2), ('girl', 2)):
    hashes = set()
    for page in range(pages):
        atlas = Image.open(assets / 'Resources' / 'Portraits' / f'{group}_{page:02}.jpg').convert('RGB')
        assert atlas.size == (960, 960)
        for slot in range(100):
            x, y = slot % 10 * 96, slot // 10 * 96
            hashes.add(sha256(atlas.crop((x, y, x+96, y+96)).tobytes()).digest())
    assert len(hashes) == pages * 100
# Existing generation's variant values 0..9.
groups = [('boy' if i % 2 == 0 else 'girl') if i >= 8 else
          ('man' if i % 2 == 0 else 'woman') for i in range(10)]
assert [groups.count(g) for g in ('man', 'woman', 'boy', 'girl')] == [4, 4, 1, 1]
print('PASS: 1000 different atlas cells in four category capacities; 10-person prototype demographics')
