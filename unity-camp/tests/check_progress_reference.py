"""Independent reference checks of provisional stage requirements."""
def requirements(era):
    return (30 + era*6, 24 + era*4, 25 + era*5, 25 + era*5)

def can_advance(era, homes, stores, workshops, wood, stone, food, water):
    if not 0 <= era < 6 or homes < 2 or stores < 1 or workshops < 1:
        return False
    return all(a >= b for a, b in zip((wood, stone, food, water), requirements(era)))

assert not can_advance(0,1,1,1,30,24,25,25)
assert not can_advance(0,2,0,1,30,24,25,25)
assert not can_advance(0,2,1,0,30,24,25,25)
assert not can_advance(0,2,1,1,29,24,25,25)
assert can_advance(0,2,1,1,30,24,25,25)
assert can_advance(5,2,1,1,60,44,50,50)
assert not can_advance(6,99,99,99,999,999,999,999)
assert all(x < y for x, y in zip(requirements(0), requirements(5)))
print('PASS: building and resource thresholds, including modern stage without time gate (reference only)')
