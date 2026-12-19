"""Check generated approximate normals and Unity importer metadata, not rendering."""
from pathlib import Path
import re
import numpy as np
from PIL import Image

root = Path(__file__).resolve().parents[1] / 'Assets'
normal_dir = root / 'Resources' / 'SurfaceNormals'
names = ('shelter_thatch','shelter_hide','house_daub','house_brick','house_stone','house_concrete',
         'timber_split','hearth_ash','building_woven_reeds','building_fur','building_clay','alpine_rock',
         'snow_ground','forest_floor','steppe_soil','savanna_soil','cliff','foliage','bark',
         'forest_floor_atlas','steppe_soil_atlas','savanna_soil_atlas','cliff_atlas','foliage_atlas','bark_atlas')
guids = set()
for name in names:
    path = normal_dir / (name + '_normal.png')
    image = np.asarray(Image.open(path).convert('RGB'),dtype=np.float32)/255*2-1
    assert image.shape == (512,512,3)
    assert np.max(np.abs(np.linalg.norm(image,axis=2)-1)) < .02
    meta = Path(str(path)+'.meta').read_text()
    assert 'textureType: 1' in meta and 'sRGBTexture: 0' in meta
    guid = re.search(r'^guid: ([0-9a-f]{32})$',meta,re.M).group(1)
    assert guid not in guids
    guids.add(guid)
for path in root.rglob('*.meta'):
    if path.parent == normal_dir: continue
    match = re.search(r'^guid: ([0-9a-f]{32})$',path.read_text(errors='replace'),re.M)
    if match: assert match.group(1) not in guids, path
print('PASS: 25 approximate normal maps, unit vectors and unique Unity importer GUIDs (not a render test)')
