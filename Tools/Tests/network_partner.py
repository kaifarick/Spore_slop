"""Compile Tools/Tests/PartnerRun.cs into a temporary local development app only."""
import csv
from network_leaf_grip import options, run


def verify(work, count):
    for seat in range(count):
        log = (work / f'{seat}.log').read_text(errors='replace')
        assert 'Exception:' not in log and 'Assertion failed' not in log, log[-1000:]
        with (work / f'{seat}.csv').open() as stream:
            trace = [{k: v if k == 'roles' else float(v) for k, v in row.items()}
                     for row in csv.DictReader(stream)]
        for phase in range(3):
            rows = [r for r in trace if r['phase'] == phase]
            both = [r for r in rows if 2.25 <= r['t'] <= 2.95]
            off = [r for r in rows if 4.65 < r['t'] < 5.85]
            launch = [r for r in rows if 3.08 < r['t'] < 4.55]
            assert both and launch and off
            tag = (seat,phase)
            roles = ('PC' if phase == 1 else 'CP') * (count // 2)
            rise = max(r['by'] for r in launch) - both[0]['by']
            travel = off[-1]['bz'] - both[0]['bz']
            grip = max(r['handGap'] for r in both)
            print(f"{tag} {both[-1]['roles']} -> {off[-1]['roles']} height +{rise:.2f}m, "
                  f"travel {travel:.2f}m, max hand-ankle {grip:.2f}m, RTT {both[-1]['rtt']:.0f}ms")
            assert all(r['count'] == count and r['roles'] == roles for r in both), (tag, 'ride')
            assert all(r['roles'] == '-' * count for r in off), (tag, 'release')
            assert all(.04 < r['headX'] < .96 and .04 < r['headY'] < .95 for r in both), (tag, 'framing')
            assert grip < .32, (tag, 'broken grip', grip)
            assert travel > 2.6 if phase == 0 else travel > 1., (tag, 'no forward travel')
            if phase == 0:
                assert .82 < rise < 1.65, (tag, 'running jump')
            elif phase == 1:
                assert 1.8 < rise < 2.55 and off[-1]['bx'] - both[0]['bx'] > .75, (tag, 'shared jump')
            else:
                assert rise < .25, (tag, 'unrequested toss')


if __name__ == '__main__':
    run(options(), verify)
