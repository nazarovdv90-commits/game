"""Reference and static checks; Unity shader rendering and performance remain untested."""
from pathlib import Path
import hashlib

root = Path(__file__).resolve().parents[1]
script = (root / 'Assets/Scripts/CampPrototype.cs').read_text()
calendar = (root / 'Assets/Scripts/SeasonCalendar.cs').read_text()
shader = (root / 'Assets/Resources/RealWater/Water.shader').read_text()
normal = root / 'Assets/Resources/RealWater/ripples.jpg'
assert hashlib.sha256(normal.read_bytes()).hexdigest() == '7417230ea3b449bcc6a1c2b96b6d08ab3dacd6bf2b0d58d78474b44e00483704'
assert 'textureType: 1' in normal.with_name(normal.name + '.meta').read_text()
assert 'LoadNatureTexture("stream_water")' not in script
assert 'tex2D(_Ripple' in shader and '_Time.y' in shader
assert 'SeasonCalendar.SpringSnow' in script and 'dayInSeason-1' in calendar

def snow(day, fraction=0):
    t = max(0, min(1, (day - 1 + fraction) / 9))
    return 1 - t*t*(3-2*t)

values = [snow(1+i/10) for i in range(120)]
assert snow(1) == 1 and snow(10) == 0 and snow(11) == 0
assert all(a >= b for a,b in zip(values,values[1:]))
assert 'generatorVersion=3' in script and 's.generatorVersion!=3' in script
print('PASS: ripple asset, spring melt reference and save compatibility guard (not a Unity test)')
