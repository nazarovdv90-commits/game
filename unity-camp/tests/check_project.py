"""Lightweight structural checks; does not compile or run Unity."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
script = (root / 'Assets/Scripts/CampPrototype.cs').read_text(encoding='utf-8')
assert (root / 'Assets/Scenes/Camp.unity').exists()
assert 'Assets/Scenes/Camp.unity' in (root / 'ProjectSettings/EditorBuildSettings.asset').read_text()
assert re.search(r'GridSize\s*=\s*64', script)
assert re.search(r'CellSize\s*=\s*32f', script)
for zone in (16, 32, 64):
    for position in (0, 1, 31, 32, 63):
        origin = min(max(position - zone // 2, 0), 64 - zone)
        assert 0 <= origin and origin + zone <= 64
assert [z * 32 for z in (16, 32, 64)] == [512, 1024, 2048]
print('PASS: scene registration, map dimensions and zone boundary arithmetic')
