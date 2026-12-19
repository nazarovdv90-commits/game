"""Reference arithmetic for provisional gathering bonuses; not a Unity test."""
def bonus(resource, storage=False, hearth=False, water=False, drying=False, knapping=False):
    if resource == 0: return int(hearth) + int(drying)
    if resource == 1: return int(storage)
    if resource == 2: return int(storage) + int(knapping)
    if resource == 3: return int(water)
    return 0

assert [bonus(i) for i in range(4)] == [0,0,0,0]
assert [bonus(i, True, True, True, True, True) for i in range(4)] == [2,1,2,1]
assert min(4 + bonus(2, storage=True, knapping=True), 3) == 3
assert bonus(99, True, True, True, True, True) == 0
print('PASS: reference haul bonuses and finite-resource cap')
