"""Generate the four original, mono Salt Bay cues. Run from the project root."""
from pathlib import Path
import math
import plyukh
from plyukh import Sound, RATE, burst, swell

plyukh.OUT = Path("Assets/_Project/Audio/SaltBay")
plyukh.OUT.mkdir(parents=True, exist_ok=True)


def clack(clip, start, base, gain):
    clip.add(start, .053, gain, burst(6), [(1700, 770, .46), (3720, 1600, .38)])
    for i in range(round(.194 * RATE)):
        t = i / RATE
        for ratio, amp, decay in ((1, 1, 37), (1.66, .64, 51), (2.35, .39, 67)):
            clip.data[i + round(start * RATE)] += (gain * amp * min(1, t * 760)
                * math.exp(-decay * t) * math.sin(t * math.tau * base * ratio))


reply = Sound("Claws", .48)
clack(reply, 0, 1190, .76)
clack(reply, .18, 927, 1)
reply.save()
ring = Sound("HalfShell", .33)
clack(ring, 0, 638, 1)
clack(ring, .097, 779, .23)
ring.save()
sand = Sound("Sand", .23)
sand.add(0, .19, 1, burst(6), [(166, 115, .95), (480, 210, .37), (2270, 1100, .2)])
sand.save()
eat = Sound("Crack", .61)
for i in range(16):
    t = eat.rng.uniform(.012, .22)
    eat.add(t, .066, 1.15 - t * 3.6, burst(5),
            [(eat.rng.uniform(870, 3400), 910, .67), (410, 220, .48)])
eat.add(.23, .32, .62, swell(.16, .32), [(290, 119, .85), (990, 260, .32)],
        lambda t: 128 + 70 * math.sin(5.4 * t))
eat.save()
