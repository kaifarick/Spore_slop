"""Generate dry leaf layers and a stem popping loose. Run from the project root."""
from pathlib import Path
import math
import plyukh
from plyukh import RATE, Sound, swell, burst

plyukh.OUT = Path("Assets/_Project/Audio/SaltBay")
leaves = Sound("HazelLeaves", .78)
for start, width, gain in [(0, .189, .78), (.15, .235, .52), (.35, .218, .29), (.53, .21, .12)]:
    leaves.add(start, width, gain, swell(.31, .45),
               [(545, 330, .28), (1910, 1150, .49), (4750, 2100, .37), (8200, 3250, .17)])
    for i in range(13):
        onset = start + leaves.rng.uniform(.012, width * .73)
        leaves.add(onset, .049, gain * leaves.rng.uniform(.32, .68), burst(7),
                   [(leaves.rng.uniform(990, 4100), 330, .62), (6330, 1590, .51)])
leaves.save()

snap = Sound("HazelSnap", .28)
snap.add(.007, .063, .72, burst(8), [(660, 350, .56), (3450, 2000, .57)])
for hz, decay, gain in [(215, 23, .6), (396, 32, .56), (1360, 49, .24)]:
    for i in range(round(.24 * RATE)):
        t = i / RATE
        snap.data[i] += gain * math.exp(-decay * t) * math.sin(math.tau * hz * t * (1 + .21 * math.exp(-37 * t)))
snap.save()
