"""Run a local macOS development build with only CrossingRun staged under Assets."""
import csv
import statistics
from network_leaf_grip import options, run, NO_HOLDER


def verify(work, count):
    for seat in range(count):
        log = (work / f'{seat}.log').read_text(errors='replace')
        assert not any(word in log for word in ('Exception:', '[Netcode] Error', 'Assertion failed')), seat
        with (work / f'{seat}.csv').open() as f:
            trace = [{k: int(v) if k == 'holder' else float(v) for k, v in row.items()}
                     for row in csv.DictReader(f)]
        assert trace and trace[-1]['t'] >= 24 and all(r['count'] == count for r in trace)
        west = [r for r in trace if r['t'] < 7.8]
        wait = [r for r in trace if 11 < r['t'] < 14]
        jump = [r for r in trace if 14 < r['t'] < 17.9]
        # Measure from the arrival of the new stone pose on each client.
        # A fixed host time counts playback delay against the guest's roll.
        entry = next(r for r in trace if r['t'] > 18 and r['sx'] > 25 and r['sz'] < 4)
        east = [r for r in trace if r['t'] >= entry['t'] + 5]
        assert east and east[-1]['sz'] > 8.5, (seat, 'stone stranded above the path')
        print(f"Seat {seat} median RTT {statistics.median(r['rtt'] for r in trace):.0f} ms, "
              f"lights {max(r['lights'] for r in west):.0f}, west z={west[-1]['sz']}, "
              f"cone x={wait[-1]['x']} peak y={max(r['y'] for r in jump)}, "
              f"east z={east[-1]['sz']}")
        if seat == 0:
            assert any(r['push'] for r in west), 'guest never in contact'
        assert any(r['gz'] < 6 and r['sz'] > 10 and r['lights'] >= 3 for r in west), (seat, 'roll')
        assert any(8 < r['t'] < 9 and r['holder'] == 0 for r in trace), (seat, 'grab')
        assert any(29.6 < r['x'] < 32 and r['holder'] == NO_HOLDER and r['y'] < 1.3
                   for r in wait), (seat, 'leaf')
        assert any(r['gy'] > 3 for r in jump), (seat, 'guest jump')
        assert any(r['x'] > 29.6 and r['y'] > 3 and r['holder'] == NO_HOLDER
                   for r in jump), (seat, 'launch')
        assert all(24 < r['sx'] < 32 and 1.3 < r['sy'] < 1.8 and r['sz'] > 7.5
                   for r in east), (seat, 'east bank')


if __name__ == '__main__':
    run(options(), verify)
