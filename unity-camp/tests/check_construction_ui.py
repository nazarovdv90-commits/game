"""Checks assets and key guards statically; does not run Unity's UI or AI."""
from pathlib import Path
from PIL import Image
p=Path(__file__).resolve().parents[1]
s=(p/'Assets/Scripts/CampPrototype.cs').read_text()
for i in range(8):
    with Image.open(p/'Assets/Resources/BuildingIcons'/f'{i}.png') as icon:
        assert icon.size==(128,128) and icon.mode=='RGBA'
assert 'const float LeftScale=1f/1.5f' in s and 'guiPoint/LeftScale' in s
assert 'new GUIContent("",cost)' in s and 'DrawCursorTooltip()' in s
assert 'ConstructionRules.WoodCost' in s and 'ConstructionRules.StoneCost' in s
assert 'MakeEraBuilding(Ground(hit.point),buildingMode,era)' in s
assert 'ValidBuildSite(hit.point)' in s and 'collider.enabled=false' in s
assert '!SiteHasBuilder(site,w)' in s and '!SiteHasBuilder(buildings[saved.buildTarget],w)' in s
assert 'closest<3.6f' in s and 'MoveResident(w,' in s
assert 'const int StreamCount=7' in s and 'stream<=4?0:2' in s
assert 'generatorVersion=3' in s and 's.generatorVersion!=3' in s
print('PASS: icons, placement, single-builder, avoidance and tributary guards (not a Unity test)')

# Reference segment guard: two positions on opposite sides of a resident
# must be rejected even when both endpoints themselves are outside the radius.
def closest_segment(a,b,q):
    dx,dy=b[0]-a[0],b[1]-a[1]
    length=dx*dx+dy*dy
    t=max(0,min(1,((q[0]-a[0])*dx+(q[1]-a[1])*dy)/length)) if length else 0
    return ((a[0]+t*dx-q[0])**2+(a[1]+t*dy-q[1])**2)**.5
assert closest_segment((-5,0),(5,0),(0,0)) < 3.6
assert closest_segment((-5,4),(5,4),(0,0)) >= 3.6
