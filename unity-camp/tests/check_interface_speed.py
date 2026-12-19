"""Static and reference tests, not a Unity GUI or runtime test."""
from pathlib import Path
p = Path(__file__).resolve().parents[1]
s = (p / 'Assets/Scripts/CampPrototype.cs').read_text()
data = (p / 'Assets/Scripts/CampSaveData.cs').read_text()
assert 'GameSpeeds={1f,1.5f,2f}' in s
assert 'Time.deltaTime*GameSpeeds[speedIndex]' in s
assert 'float dt=Time.unscaledDeltaTime' in s  # camera is not accelerated
assert 'if(paused||finished)' in s
assert 'speedIndex=speedIndex' in s and 'speedIndex=data.speedIndex' in s and 'speedIndex' in data
assert 's.speedIndex<0||s.speedIndex>=GameSpeeds.Length' in s
assert 'GUI.matrix=Matrix4x4.Scale' in s
assert 'p.x/UIScale,(Screen.height-p.y)/UIScale' in s
assert 'MainPanelRect().Contains(leftPoint)' in s and 'MinimapRect().Contains(guiPoint)' in s
assert 'EnsureEraSkin()' in s and 'currentEra<=1' in s and 'currentEra<=3' in s
assert 'Time.timeScale=' not in s
for rate in (1, 1.5, 2):
    dt = 1 / 60
    elapsed = sum(dt * rate for _ in range(600))
    assert abs(elapsed - 10 * rate) < 1e-9
print('PASS: interface scale, input mapping, save fields and time-speed reference (not a Unity test)')
