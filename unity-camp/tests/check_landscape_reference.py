"""Reference checks for landscape masks and texture-weight equations.
These exercise the formulas independently, not Unity's terrain implementation.
"""
import math
import random


def smooth(a, b, value):
    t = max(0.0, min(1.0, (value - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def weights(forest, steppe, savanna, rock, alpine, summit):
    bare = 1 - summit
    return [forest * (1-rock)*bare, steppe*(1-rock)*bare,
            savanna*(1-rock)*bare, rock*(1-alpine)*bare, summit, rock*alpine*bare]


def seasonal(base, snow):
    return [v * (1-snow) + (snow if i == 4 else 0) for i, v in enumerate(base)]


rng = random.Random(7)
for _ in range(10000):
    s = rng.random(); a = rng.random() * (1-s); forest = 1-s-a
    base = weights(forest, s, a, rng.random(), rng.random(), rng.random())
    assert abs(sum(base)-1) < 1e-12 and min(base) >= 0
    for season in (0, .25, .65, 1):
        result = seasonal(base, season)
        assert abs(sum(result)-1) < 1e-12 and result[4] >= base[4] - 1e-12
print('PASS: seasonal terrain-weight conservation (reference formulas)')
