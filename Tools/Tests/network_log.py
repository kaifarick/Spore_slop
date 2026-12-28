"""Compile Tools/Tests/LogCarryRun.cs in a temporary development player first."""
import csv
import math
import statistics
from network_leaf_grip import options, run


def verify(work, count):
    for seat in range(count):
        with (work / f'{seat}.csv').open() as f:
            trace = [{k: float(v) for k, v in row.items()} for row in csv.DictReader(f)]

        def phase(a, b, holders):
            rows = [r for r in trace if a <= r['t'] <= b]
            assert len(rows) >= 2 and all(r['holders'] == holders for r in rows), (seat, a, rows[:1])
            return {k: statistics.median(r[k] for r in rows) for k in rows[0]}

        solo = phase(1.48, 1.8, 1)
        pull = phase(1.92, 2.21, 1)
        pivot = phase(3.41, 3.61, 1)
        pair = phase(4.64, 4.90, 2)
        walk = phase(6.10, 6.33, 2)
        turn = phase(7.35, 7.7, 2)
        dropped = phase(8.73, 9.09, 1)
        again = phase(10.12, 10.5, 2)
        gaps = [r['gap'] for r in trace if 4.7 <= r['t'] < 7.7]
        assert abs(pull['x'] - 2) < .10 and abs(pull['z'] + 3.65) < .10, pull
        tip_height = (pivot['r'] - pivot['l']) / 2
        dx = math.sqrt(max(0, 1.9**2 * (1 - pivot['axisZ']**2) - tip_height**2))
        drift = math.hypot(pivot['x'] + dx - 3.9, pivot['z'] + 1.9 * pivot['axisZ'] + 3.65)
        assert abs(pivot['axisZ']) > .18 and drift < .11, (pivot, drift)
        print(f"Solo pivot Z {pivot['axisZ']:.2f}, free cut drift {drift:.3f} m")
        p95 = statistics.quantiles(gaps, n=20)[18]
        print(f"Seat {seat} RTT {pair['rtt']:.0f} ms, carry {pair['y']:.2f} m, "
              f"travel {walk['z']-pair['z']:.2f} m, axis Z {turn['axisZ']:.2f}, wrist gap p95 {p95:.3f} m")
        for r in (solo, pivot, dropped):
            assert r['l'] > .78 and r['r'] < .43, r
        for r in (pair, walk, turn, again):
            assert min(r['l'], r['r']) > .78, r
        assert walk['z']-pair['z'] > 1.1 and abs(turn['axisZ'] - walk['axisZ']) > .20, turn
        assert p95 < .15, p95
        if seat != 1:
            left = phase(11.4, 11.74, 1)
            assert left['l'] > .78 and left['r'] < .43, left
            assert phase(12.68, 13.02, 0)['y'] < .38
        logs = (work / f'{seat}.log').read_text(errors='replace')
        assert not any(word in logs for word in ('Exception:', '[Netcode] Error', 'Assertion failed')), seat


if __name__ == '__main__':
    run(options(), verify)
