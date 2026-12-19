"""Independent reference checks and wiring checks, not a Unity gameplay test."""
from pathlib import Path
root=Path(__file__).resolve().parents[1]
script=(root/'Assets/Scripts/CampPrototype.cs').read_text()
rules=(root/'Assets/Scripts/CampTaskRules.cs').read_text()
assert 'CampTaskRules.IsPreferred' in script
assert 'if(priority==0&&builder!=null)builder.BuildTarget=null' in script
assert 'priorityCode=CampTaskRules.EncodePriority' in script and 'CampTaskRules.DecodePriority' in script
assert 'code==0?1:code-1' in rules
assert 'node.Amount>0' in script and 'zoneNotificationUntil=Time.unscaledTime+20f' in script
assert 'cameraTarget=exhaustedZonePosition' in script and 'ZoneNotificationRect().Contains(guiPoint)' in script
assert 'outline.SetPositions(points);outline.enabled=false' in script
# Reference ranking and backward-compatible save encodings.
def preferred(priority,distance,best_priority,best_distance):
    return priority>0 and (priority>best_priority or (priority==best_priority and distance<best_distance))
assert not preferred(0,0,0,float('inf'))
assert preferred(2,1000,1,1) and preferred(1,4,1,9)
assert not preferred(1,9,1,4)
assert [1 if code==0 else code-1 for code in (0,1,2,3)]==[1,0,1,2]
print('PASS: task priority and depletion notification reference/wiring (not a Unity gameplay test)')
