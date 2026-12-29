"""Loopback-only macOS QA for the standalone EggRun fixture."""
import os
from network_leaf_grip import options, run


def verify(work, count):
    assert len({(work / f'{i}.done').read_text() for i in range(count)}) == 1
    for i in range(count):
        log = (work / f'{i}.log').read_text(errors='replace')
        assert not any(word in log for word in ('Exception:', '[Netcode] Error', 'Assertion failed')), i
        if count == 2 and os.getenv('LEAF_TEST_DROP') == '1':
            assert 'FLOCK seat' not in log and ('FLOCK solo' in log) == (i == 0), i
            print(*(s for s in log.splitlines() if s.startswith('FLOCK ')))
            continue
        if count == 2 or os.getenv('LEAF_TEST_CLUTCH') == '1':
            leaves = i == 3 and os.getenv('LEAF_TEST_DROP') == '1'
            assert ('FLOCK seat' in log) != leaves, i
            print(*(s for s in log.splitlines() if s.startswith('FLOCK ')))
            if count == 2:
                continue
        if os.getenv('LEAF_TEST_CLUTCH') == '1':
            assert 'CLUTCH ' in log, i
            print(*(s for s in log.splitlines() if s.startswith('CLUTCH ')))
            continue
        assert 'EGG passes' in log and ('EGG friend deposit' in log) == (i != 3), i
        print(i, *(s for s in log.splitlines() if s.startswith('EGG ')))


if __name__ == '__main__':
    args = options()
    args.players = 2 if os.getenv('LEAF_TEST_PAIR') == '1' else 4
    run(args, verify)
