"""Check a Python reference of the flow equations, not the C# or Unity runtime."""
import math
import random


def step(bed, depth, flux, spacing, dt, damping=1.5):
    outgoing = [0.0] * len(depth)
    proposed = []
    for i, q in enumerate(flux):
        mean_depth = (depth[i] + depth[i + 1]) * 0.5
        gradient = (bed[i + 1] + depth[i + 1] - bed[i] - depth[i]) / spacing
        q = (q - 9.81 * mean_depth * gradient * dt) / (1.0 + damping * dt)
        transfer = q * dt / spacing
        proposed.append(transfer)
        outgoing[i if transfer > 0 else i + 1] += abs(transfer)
    delta = [0.0] * len(depth)
    for i, transfer in enumerate(proposed):
        donor = i if transfer >= 0 else i + 1
        if outgoing[donor] > depth[donor] and outgoing[donor] > 0:
            transfer *= depth[donor] / outgoing[donor]
        delta[i] -= transfer
        delta[i + 1] += transfer
        flux[i] = transfer * spacing / dt
    for i in range(len(depth)):
        depth[i] = max(0.0, depth[i] + delta[i])


def check():
    flat = [1.4] * 4
    flux = [0.0] * 3
    for _ in range(100):
        step([2.0] * 4, flat, flux, 8.0, 0.1)
    assert all(abs(d - 1.4) < 1e-10 for d in flat)
    slope = [1.4] * 4
    step([3, 2, 1, 0], slope, [0.0] * 3, 8.0, 0.1)
    assert slope[-1] > 1.4 and slope[0] < 1.4
    rng = random.Random(9)
    for _ in range(12):
        bed = [rng.uniform(-25, 25) for _ in range(40)]
        depth = [rng.uniform(0.001, 2.0) for _ in bed]
        flux = [0.0] * (len(bed) - 1)
        start = sum(depth)
        for _ in range(1000):
            step(bed, depth, flux, 8.0, 0.1)
            assert all(d >= 0 and math.isfinite(d) for d in depth)
        assert abs(sum(depth) - start) < 1e-7
    print('PASS: reference equations — flat water, downhill flow, positivity, conservation')


if __name__ == '__main__':
    check()
