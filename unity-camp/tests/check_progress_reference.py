"""Independent reference checks for provisional era advancement rules."""
DAY = 24 * 60 * 60

def can_advance(era, buildings, wood, stone, elapsed):
    return 0 <= era < 6 and buildings >= 2 and wood >= 12 and stone >= 10 and (era != 5 or elapsed >= 15 * DAY)

assert not can_advance(0, 1, 12, 10, 0)
assert not can_advance(0, 2, 11, 10, 0)
assert can_advance(0, 2, 12, 10, 0)
assert not can_advance(5, 2, 12, 10, 15 * DAY - 1)
assert can_advance(5, 2, 12, 10, 15 * DAY)
assert not can_advance(6, 3, 50, 50, 30 * DAY)
print('PASS: reference era gates and 15-day boundary (not C# or trusted time)')
