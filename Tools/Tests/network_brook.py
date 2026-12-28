"""Compile only Tools/Tests/BrookRun.cs into the temporary development player.
Reuse the local multi-window launcher, its LEAF_TEST_* variables and latency profiles.
"""
import csv
import statistics
from network_leaf_grip import options, run, NO_HOLDER


def verify_return(seat, rows):
    # A single drop, pickup at the left shoal, carry back to the spring,
    # free drift past the dry stone and a catch by the other player.
    assert rows and rows[-1]['t'] > 24, (seat, 'short return')
    assert any(r['cx'] < -6 and r['cz'] > 20 and r['split'] < -.6
               and r['holder'] == NO_HOLDER and r['t'] < 6 for r in rows), (seat, 'left shoal')
    joint = [r for r in rows if r['pushing'] >= 2]
    parked = [r for r in rows if r['t'] > 11]
    assert joint and parked, (seat, 'joint push')
    assert all(-1 < r['rockX'] < .45 and 16.65 < r['rockZ'] < 18.7 and r['rockY'] > .32
               and r['split'] > .35 and not r['pushing'] for r in parked), (seat, 'stone rolled off')
    assert any(r['holder'] == 0 and r['cz'] > 20 and r['cx'] < -6 for r in rows), (seat, 'pickup')
    assert any(r['holder'] == 0 and r['cz'] < 13 for r in parked), (seat, 'carry')
    assert any(r['holder'] == NO_HOLDER and r['cz'] < 13 for r in parked), (seat, 'release')
    assert any(r['holder'] == NO_HOLDER and r['cx'] > -4 and 16 < r['cz'] < 20
               for r in parked), (seat, 'right arm')
    caught = [r for r in parked if r['holder'] == 1 and r['cz'] > 19 and r['cx'] > -4]
    assert caught and rows[-1]['holder'] == 1, (seat, 'guest catch')
    print(f"  Return: joint push {len(joint)} frames, rock x={parked[-1]['rockX']:.2f}, "
          f"guest caught at {caught[0]['t']:.2f} s")


def verify(work, count):
    for seat in range(count):
        log = (work / f'{seat}.log').read_text(errors='replace')
        assert not any(word in log for word in ('Exception:', '[Netcode] Error', 'Assertion failed')), seat
        with (work / f'{seat}.csv').open() as f:
            trace = [{k: int(v) if k == 'holder' else float(v) for k, v in row.items()}
                     for row in csv.DictReader(f)]
        assert all(r['count'] == count for r in trace)
        print(f"Seat {seat} median RTT {statistics.median(r['rtt'] for r in trace):.0f} ms")
        verify_return(seat, [r for r in trace if r['phase'] == 3])
        for idx in range(3):
            rows = [r for r in trace if r['phase'] == idx and r['t'] > .64]
            if idx == 2:
                joint = [r for r in rows if r['pushing'] >= 2]
                z = max(r['rockZ'] for r in rows)
                print(f'  Joint push {len(joint)} frames, farthest z={z:.2f}')
                assert rows[0]['rockZ'] < 2.5 and joint, (seat, 'no joint push from clearing')
                assert any(5.5 < r['rockZ'] < 7.6 and r['rockY'] > 1 for r in rows), (seat, 'missed crest')
                assert any(8 < r['rockZ'] < 10 and not r['pushing'] for r in rows), (seat, 'no coast')
                assert z > 11.3, (seat, 'did not roll into water')
                assert min(r['rockY'] for r in rows) < .57
                continue
            shoal = [r for r in rows if 5.52 < r['t'] < 6]
            assert shoal, (seat, idx, 'missing samples')
            r = shoal[-1]
            held = [a for a in rows if a['holder'] == 1]
            drift = r['az']-rows[0]['az']
            print(f"  Arm {idx} at ({r['cx']}, {r['cz']}), split {r['split']}, "
                  f"drift {drift:.2f}, held {len(held)} frames")
            assert 20.25 < r['cz'] < 23.55 and r['cy'] > -1, (seat, idx, 'shoal')
            assert (r['cx'] > -4 and r['split'] > 0 if idx == 0 else
                    r['cx'] < -6 and r['split'] < -.6), (seat, idx, 'wrong arm')
            assert drift > 2.45, (seat, idx, 'no drift')
            assert len(held) > 4 and rows[-1]['holder'] == NO_HOLDER, (seat, idx, 'pickup or release')


if __name__ == '__main__':
    run(options(), verify)
