"""Make approximate normal maps from albedo luminance; not scanned PBR data.
Requires Pillow and NumPy. Importer metadata marks these as linear normal maps.
"""
from pathlib import Path
import hashlib
import numpy as np
from PIL import Image, ImageFilter

root = Path(__file__).resolve().parents[1] / 'Assets' / 'Resources'
out = root / 'SurfaceNormals'
out.mkdir(parents=True, exist_ok=True)
names = ('shelter_thatch','shelter_hide','house_daub','house_brick','house_stone',
         'house_concrete','timber_split','hearth_ash','building_woven_reeds',
         'building_fur','building_clay','alpine_rock','snow_ground',
         'forest_floor','steppe_soil','savanna_soil','cliff','foliage','bark',
         'forest_floor_atlas','steppe_soil_atlas','savanna_soil_atlas','cliff_atlas','foliage_atlas','bark_atlas')
template = (root / 'RealTree' / 'branch-01-1_baseColor.png.meta').read_text()
for name in names:
    path = (root / 'TextureAtlases' / (name + '.png')) if name.endswith('_atlas') else (root / (name + '.png'))
    image = Image.open(path).convert('L').resize((512,512), Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(.7))
    height = np.asarray(image,dtype=np.float32) / 255.0
    # Wrapped finite differences match repeating texture sampling at the borders.
    dx = (np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*1.5
    dy = (np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*1.5
    normals = np.stack((-dx,dy,np.ones_like(height)),axis=2)
    normals /= np.linalg.norm(normals,axis=2,keepdims=True)
    img = Image.fromarray(np.uint8(np.clip((normals*.5+.5)*255,0,255)),'RGB')
    img.save(out / (name+'_normal.png'),optimize=True)
    # Stable unique GUID; textureType 1 causes Unity to use normal-map import.
    guid = hashlib.md5(('far-horizon-normal:'+name).encode()).hexdigest()
    meta = template.replace('76107478aca709b52bfa7d665a6247dd',guid).replace('sRGBTexture: 1','sRGBTexture: 0').replace('linearTexture: 0','linearTexture: 1').replace('textureType: 0','textureType: 1')
    (out / (name+'_normal.png.meta')).write_text(meta)
    print(name)
