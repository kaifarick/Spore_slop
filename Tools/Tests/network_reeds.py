"""Run the optional pocket sequence in the BrookRun development fixture."""
import csv
import os
import statistics

from network_leaf_grip import options, run


def verify(work, count):
    for seat in range(count):
        log = (work / f'{seat}.log').read_text(errors='replace')
        assert not any(word in log for word in ('Exception:', '[Netcode] Error', 'Assertion failed')), seat
        with (work / f'{seat}.csv').open() as f:
            trace = [{k: float(v) for k, v in row.items()} for row in csv.DictReader(f)]

        def samples(start, end):
            rows = [r for r in trace if start < r['t'] < end]
            assert rows, (seat, 'no samples', start, end)
            return rows

        assert all(r['solid'] == 3 * (1-r['open']) for r in trace), (seat, 'invisible wall')
        assert all(r['open'] and r['players'] == count for r in samples(.1, .9)), (seat, 'late join')
        assert all(not r['open'] and 19 < r['z0'] < 19.98 and 19 < r['z1'] < 19.98
                   for r in samples(10, 11.4)), (seat, 'side feed')
        changes = [r for prev, r in zip(trace, trace[1:]) if prev['open'] != r['open']]
        assert len(changes) == (2 if seat == 1 else 3), (seat, changes)
        hit = changes[1]
        assert 11.6 < hit['t'] < 12.95 and hit['open'], (seat, hit)
        assert any(r['runner'] > 19 for r in samples(11.9, 13.45)), (seat, 'guest sprint')
        if seat != 1:
            assert all(r['open'] and r['players'] == count-1 and r['z0'] > 20.7 and r['z1'] > 20.7
                       for r in samples(16, 19)), (seat, 'disconnect or release')
            assert 7.5 < changes[-1]['t'] - hit['t'] < 8.55, (seat, changes)
            assert all(not r['open'] for r in samples(21.3, 21.95)), (seat, 'regrowth')
        print(f"Seat {seat} median RTT {statistics.median(r['rtt'] for r in trace):.0f} ms, "
              f"transitions {[r['t'] for r in changes]}, final z={trace[-1]['z0']}, {trace[-1]['z1']}")


if __name__ == '__main__':
    os.environ['LEAF_TEST_REEDS'] = '1'
    run(options(), verify)
