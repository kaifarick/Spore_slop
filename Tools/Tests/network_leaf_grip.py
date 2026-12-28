"""Loopback-only macOS QA for the standalone LeafGripRun fixture."""
import argparse
import csv
import itertools
import math
import os
import pathlib
import plistlib
import socket
import subprocess
import time
from contextlib import ExitStack
from network_latency import LOCAL, Link, PROFILES

NO_HOLDER = (1 << 64) - 1


def options():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('app', type=pathlib.Path, help='Local development build with LeafGripRun')
    p.add_argument('output', type=pathlib.Path, help='A new folder for the traces')
    p.add_argument('--players', type=int, choices=[2, 4], default=2)
    p.add_argument('--profile', type=int, choices=range(len(PROFILES)), default=3,
                   help='Index into network_latency.PROFILES (0 for a clean link)')
    return p.parse_args()


def verify_arc(rows, seat):
    # Compare visible poses after rendering, not the stepped position read by physics.
    # Skip compression, the apex, and contact with the returning leaf.
    for field in ('coneView', 'visual'):
        steps = [(a, b) for a, b in zip(rows, rows[1:])
                 if 2 < a['t'] < b['t'] < 4.2 and all(1.25 < r[field] < 4.1 for r in (a, b))]
        assert len(steps) >= 20, (seat, field, "short flight")
        distances = [abs(b[field] - a[field]) for a, b in steps]
        stalled = sum(d < .0001 for d in distances)
        slow = sum(d < b['t'] - a['t'] for d, (a, b) in zip(distances, steps)
                   if .012 < b['t'] - a['t'] < .021)
        print(f'Seat {seat} {field} stationary frames {stalled}/{len(steps)}, '
              f'slow {slow}, biggest frame {max(distances):.3f} m')
        if seat == 0:
            assert stalled == 0, (field, "host renders repeated physics poses")


def verify_pass(rows, seat, phase):
    groups = [(key, list(group)) for key, group in itertools.groupby(rows, lambda r: r['owner'])]
    owners = [k for k, _ in groups]
    assert owners == [NO_HOLDER, 0, NO_HOLDER, 1, NO_HOLDER, 0, NO_HOLDER], (seat, phase, owners)
    if phase == 7:
        assert not groups[2][1][-1]['shell'] and groups[3][1][-1]['shell'], (seat, 'eat before return')
        assert all(r['shell'] for _, group in groups[4:] for r in group), (seat, 'lost shell')
    for idx, sign in ((2, 1), (4, -1)):
        flight = groups[idx][1]
        assert len(flight) >= 6, (seat, phase, 'pass skipped')
        take = groups[idx+1][1][0]
        last = flight[-1]
        gap = math.hypot(take['viewX'] - last['viewX'], take['visual'] - last['visual'])
        travel = (last['viewX'] - flight[0]['viewX']) * sign
        steps = [math.hypot(b['viewX'] - a['viewX'], b['visual'] - a['visual'])
                 for a, b in zip(flight, flight[1:]) if .012 < b['t'] - a['t'] < .021]
        peak = max(steps, default=0.)
        print(f'Seat {seat} phase {phase} pass {idx//2} travel {travel:.2f} m, '
              f'catch step {gap:.3f} m, peak flight step {peak:.3f} m')
        assert travel > 1.3 and gap < .25, (phase, seat, "pass or catch discontinuity", travel, gap)
        if seat == 0:
            assert steps and peak < .14, (phase, "throw surged", peak)
            middle = [r for r in flight if .15 < r['t'] - flight[0]['t'] < .43]
            assert len(middle) >= 5 and all((b['viewX'] - a['viewX']) * sign > .0001
                                          for a, b in zip(middle, middle[1:])), "host throw stalled"
    return rows[-1]['viewX'], rows[-1]['visual']


def verify(work, count):
    traces = []
    for seat in range(count):
        log = (work / f'{seat}.log').read_text(errors='replace')
        assert 'Exception:' not in log and 'Assertion failed' not in log, log[-1000:]
        with (work / f'{seat}.csv').open() as stream:
            rows = [{k: int(v) if k == 'owner' else float(v) for k, v in row.items()}
                    for row in csv.DictReader(stream)]
        if seat:
            print(f'Client {seat} final transport RTT {rows[-1]["rtt"]:.0f} ms')
        traces.append(rows)
    for phase in range(8):
        if phase in (6, 7):
            landings = [verify_pass([r for r in trace if r['phase'] == phase and r['t'] > .45], seat, phase)
                        for seat, trace in enumerate(traces)]
            assert all(math.dist(p, landings[0]) < .05 for p in landings), (phase, 'final drop', landings)
            continue
        flight_errors, pose_errors, ends, heights = [], [], [], []
        for seat, trace in enumerate(traces):
            rows = [r for r in trace if r['phase'] == phase and r['t'] > .65]
            assert rows and rows[0]['count'] == count, (phase, seat, "wrong team")
            assert min(r['leaf'] for r in rows) < .57, (phase, seat, "no compression")
            if phase == 5:
                assert max(r['jump'] for r in rows if r['t'] < 1) < 1.9, (seat, "premature launch")
                flights = [max(r['lowestPlayer'] for r in rows if a < r['t'] < a + .93) for a in (1.73, 2.98)]
                assert all(4.3 < y < 4.95 for y in flights), (seat, "stone missed group", flights)
                pulses = [r for r in rows if r['t'] > 1.65]
                hops = sum(a['stone'] < 1.865 <= b['stone'] for a, b in zip(pulses, pulses[1:]))
                assert hops >= (4 if seat == 0 else 3), (seat, "stone stopped", hops)
                assert max(r['stone'] for r in pulses) < 2.10, (seat, "excess stone impulse")
                print(f'Seat {seat}: boulder initiated group peaks {flights} and made {hops} more hops')
                continue
            assert max(r['jump'] for r in rows if r['t'] < 2) > 3.8, (phase, seat, "no impact")
            # The last seat disconnects before the apex of the last launch.
            if phase == 4 and seat == count - 1:
                assert rows[-1]['jump'] > 2.0, (phase, seat, "left before launch")
            else:
                first = max(r['jump'] for r in rows if 2.25 < r['t'] < 3.25)
                second = max(r['jump'] for r in rows if 3.65 < r['t'] < 4.72)
                assert 4.3 < first < 4.95 and abs(second - first) < .14, (phase, seat, "uneven cycles", first, second)
                assert min(r['jump'] for r in rows if 3.04 < r['t'] < 3.85) < 1.9, (phase, seat, "no return")
                assert min(r['leaf'] for r in rows if 3.04 < r['t'] < 3.85) < .57, (phase, seat, "missed second bend")
            if phase == 2:
                assert all(r['owner'] == NO_HOLDER for r in rows), "loose item acquired"
                assert max(r['visual'] for r in rows) > 3.3, "loose item did not rise"
                verify_arc(rows, seat)
                group = max(r['lowestPlayer'] for r in rows if 2.25 < r['t'] < 3.25)
                again = max(r['lowestPlayer'] for r in rows if 3.65 < r['t'] < 4.72)
                assert abs(again - group) < .14, (seat, "passenger missed second lift", group, again)
                light = max(r['visual'] for r in rows)
                heavy = max(r['upperCone'] for r in rows)
                print(f'Seat {seat}: group peaks y={group:.2f}/{again:.2f} m, seed {light:.2f} m, higher cone {heavy:.2f} m')
                assert 4.3 < group < 4.95, (seat, "not everyone bounced together")
                # The cone's center sits higher even though its vertical displacement is smaller.
                assert 4.12 < max(r['lowerCone'] for r in rows) <= heavy < 4.65, (seat, "wrong cone trajectory")
                assert 4.3 < light < 4.8, (seat, "wrong seed trajectory")
                landed = [r for r in rows if r['t'] > 3.65]
                assert min(r['visual'] for r in landed) < 1.15 and min(r['upperCone'] for r in landed) < 1.25, \
                    (seat, "loose props never returned")
                continue
            receiver = (1, 0, None, 2 if count == 4 else 1, count - 1)[phase]
            # Include rising poses even if the replicated animator is still grounded.
            # A reliable grant may trail the first interpolated upward sample.
            flight = [r for r in rows if 1.6 < r['t'] < 3.3 and r['count'] == count
                      and max(r['poseY'], r['y']) > 1.83 and (not r['ground'] or r['t'] < 3.0)]
            first = next((i for i, r in enumerate(flight) if r['owner'] == receiver), None)
            assert first is not None, (phase, seat, "missed pickup")
            if first:
                delay = flight[first]['t'] - flight[0]['t']
                print(f'Phase {phase} seat {seat} waited {delay:.3f}s for confirmation in flight')
                assert seat != 0 and delay < .25 and all(r['owner'] == NO_HOLDER for r in flight[:first])
            arc = flight[first:]
            assert len(arc) >= 5 and all(r['owner'] == receiver for r in arc), (phase, seat, "lost holder")
            assert all(r['left'] >= 0 and r['right'] >= 0 for r in arc), (phase, seat, "no pose")
            flight_errors.extend(max(r['left'], r['right']) for r in arc)
            pose_errors.extend(r['delta'] for r in arc)
            if phase == 4 and seat == receiver:
                continue
            assert rows[-1]['owner'] == NO_HOLDER, (phase, seat, "stale grip")
            if phase == 4:
                assert rows[-1]['count'] == count-1, "disconnect"
                continue
            heights.append(max(r['y'] for r in arc))
            ends.append(rows[-1]['x'])
            if phase < 2:
                assert rows[-1]['x'] > 33.75 and 3.0 < rows[-1]['y'] < 3.25, (phase, seat, "missed ledge", rows[-1])
            else:
                assert max(r['y'] for r in rows if r['t'] > 3.65) > 4.3, (seat, "thrower missed second lift")
        if flight_errors:
            print(f'Phase {phase} observed {len(flight_errors)} held air samples, '
                  f'worst wrist {max(flight_errors):.4f} m, visual {max(pose_errors):.4f} m, '
                  f'landing x {ends}')
            assert max(flight_errors) < .03 and max(pose_errors) < .005, "grip separation"
        if ends:
            assert max(ends) - min(ends) < .03 and max(heights) - min(heights) < .14
    print("All eight scenarios passed in", count, "players")


def run(args, verifier=verify):
    app = args.app.resolve()
    work = args.output.resolve()
    count, quality = args.players, args.profile
    work.mkdir(parents=True, exist_ok=False)
    with (app / 'Contents/Info.plist').open('rb') as f:
        binary = plistlib.load(f)['CFBundleExecutable']
    clients = []

    def wait_for(check, seconds=38):
        deadline = time.monotonic() + seconds
        while not check():
            for i, p in enumerate(clients):
                if p.poll() is not None and not (work / f'{i}.done').exists():
                    raise RuntimeError(f'Client {i} exited with {p.returncode}')
            if time.monotonic() > deadline:
                raise TimeoutError('See client logs in ' + str(work))
            time.sleep(.1)

    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        probe.bind((LOCAL, 0))
        port = probe.getsockname()[1]
    with ExitStack() as stack:
        links = [stack.enter_context(Link(port)) for _ in range(count - 1)]
        for link in links:
            link.configure(PROFILES[quality])
        try:
            for i, p in enumerate([port] + [link.port for link in links]):
                name = str(i)
                env = dict(os.environ, LEAF_TEST_DIR=str(work), LEAF_TEST_SEAT=name,
                           LEAF_TEST_COUNT=str(count), LEAF_TEST_PORT=str(p),
                           SPORESLOP_CREATURE_PROFILE_DIR=str(work / ('profiles'+name)),
                           SPORESLOP_PICKUP_PROFILE_DIR=str(work / ('profiles'+name)))
                clients.append(subprocess.Popen(
                    [str(app / 'Contents/MacOS' / binary), '-screen-fullscreen','0',
                     '-screen-width','800','-screen-height','500',
                     '-logFile',str(work / f'{i}.log')], env=env, stdout=subprocess.DEVNULL,
                    stderr=subprocess.STDOUT))
                joined = work / f'{i}.joined'
                wait_for(joined.exists)
                print('Joined', i, joined.read_text(), flush=True)
            time.sleep(1.0)
            gate = work / 'start.tmp'
            gate.write_text(str(round(time.time()*1000)+800))
            gate.rename(work/'start')
            wait_for(lambda: len(list(work.glob('*.done'))) == count, 64)
            for process in clients:
                if process.wait(timeout=12) != 0:
                    raise RuntimeError(f'Player exited with {process.returncode}')
        finally:
            for i, link in enumerate(links, 1):
                print(f'Client {i} lost {link.lost} of {link.count} datagrams, profile {PROFILES[quality]}')
            for p in clients:
                if p.poll() is None:
                    p.terminate()
                    p.wait(timeout=12)
    verifier(work, count)


if __name__ == '__main__':
    run(options())
