"""Short wooden impact and loose seeds, using the existing mono sound generator."""
from pathlib import Path
import math
import plyukh
from plyukh import RATE, Sound, burst

plyukh.OUT = Path("Assets/_Project/Audio/SaltBay")
clip = Sound("SeedRattle", .42)
clip.add(0, .084, .82, burst(6), [(275, 123, .8), (1430, 850, .5), (3870, 2500, .3)])
for hz, decay, level in [(342, 27, .88), (514, 39, .55), (937, 42, .34), (2154, 67, .33)]:
    for i in range(round(.23 * RATE)):
        t = i / RATE
        clip.data[i] += level * math.exp(-t * decay) * math.sin(t * math.tau * hz)
for k in range(13):
    t = .015 + .022 * k + clip.rng.uniform(-.009, .009)
    clip.add(t, .048, .43 * math.exp(-7 * t), burst(6),
             [(clip.rng.uniform(760, 2350), 245, .9), (4780, 2100, .53)])
clip.save()
