"""Rebuild Plyukh's original mono sounds with Python 3, from the project root."""
import math
import random
import struct
import wave
from pathlib import Path


RATE = 48000
OUT = Path("Assets/_Project/Audio/Plyukh")
TAU = 2 * math.pi


def ease(t):
    t = min(1, max(0, t))
    return t * t * (3 - 2 * t)


def band(source, hz, width):
    """Two-pole resonator. Normalize each layer before mixing it."""
    r = math.exp(-math.pi * width / RATE)
    a = 2 * r * math.cos(TAU * hz / RATE)
    b = r * r
    y = z = 0
    buf = []
    for x in source:
        z, y = y, x + a * y - b * z
        buf.append(y)
    gain = math.sqrt(len(buf) / max(1e-10, sum(v * v for v in buf)))
    return [v * gain for v in buf]


class Sound:
    def __init__(self, name, seconds):
        self.name = name
        self.rng = random.Random(name)
        self.data = [0.] * round(seconds * RATE)

    def add(self, start, duration, level, envelope, bands, pitch=None):
        count = round(RATE * duration)
        offset = round(RATE * start)
        assert offset + count <= len(self.data)
        noise = [self.rng.uniform(-1., 1.) for _ in range(count)]
        if pitch:
            # Soft glottal pulses with slight irregularity, mixed with turbulent air.
            phase = 0
            for i, sample in enumerate(noise):
                phase += pitch(i / count) * (1 + 0.045 * sample) / RATE
                p = phase % 1
                noise[i] = 0.12 * sample + (math.sin(math.pi * p / 0.52) ** 2 if p < 0.52 else 0) - 0.26
        layers = [(band(noise, f, w), g) for f, w, g in bands]
        for i in range(count):
            amp = envelope(i / count) * level
            self.data[offset + i] += amp * sum(buf[i] * g for buf, g in layers)

    def save(self):
        # Remove DC and low rumble, roll off the final milliseconds and round peaks.
        prev = y = 0
        for i, x in enumerate(self.data):
            y = x - prev + 0.994 * y
            prev = x
            self.data[i] = y * ease(i / 110) * ease((len(self.data) - 1 - i) / 480)
        gain = 1.45 / max(map(abs, self.data))
        samples = [round(28000 * math.tanh(gain * v)) for v in self.data]
        with wave.open(str(OUT / (self.name + ".wav")), "wb") as file:
            file.setparams((1, 2, RATE, 0, "NONE", ""))
            file.writeframes(struct.pack(f"<{len(samples)}h", *samples))


def swell(attack, release):
    return lambda x: ease(x / attack) * ease((1 - x) / (1 - release))


def burst(fall):
    return lambda x: ease(x * 70) * math.exp(-x * fall) * ease((1 - x) * 5)


def breathing(name, duration, inward, fast, variation):
    s = Sound(name, duration)
    f = 1 + variation * 0.08
    env = swell(0.52, 0.56) if inward else swell(0.19, 0.24)
    air = [(410, 260, 0.42), (1050*f, 430, 0.74), (2640, 1000, 0.31)] if inward else [
        (325, 210, 0.76), (660*f, 350, 0.56), (1570, 740, 0.38), (3560, 1400, 0.13)]
    s.add(0, duration, 1, lambda x: env(x) * (1 + 0.1 * math.sin(35*x + variation)), air)
    if not inward:
        # A low, voiced onset that dissolves into air.
        s.add(0.012, duration * 0.74, 0.64 if fast else 0.28, swell(0.14, 0.2),
              [(198, 180, 0.85), (515, 190, 0.48), (1080, 270, 0.19)],
              lambda x: (144 if fast else 102) * f * (1 - 0.37*x + 0.06*math.sin(9*x)))
    s.save()


def sniff(n):
    s = Sound("Snuffle" + str(n), 0.53)
    for start, duration, gain in [(0, 0.127, 0.73), (0.154 + n * 0.017, 0.29, 1)]:
        env = swell(0.35, 0.48)
        s.add(start, duration, gain, lambda x: env(x) * (1 + 0.28 * math.sin(x * 49)),
              [(385, 200, 0.78), (930 + n * 105, 240, 1), (2700, 800, 0.52), (4700, 1200, 0.18)])
        s.add(start, duration, gain * 0.33, swell(0.35, 0.53), [(220, 100, 1), (620, 160, 0.65)],
              lambda x: 86 + 59 * math.sin(x * 3) + 10 * math.sin(22*x))
    for t in (0.068, 0.248, 0.286):
        s.add(t, .045, .18, burst(3.9), [(925, 100, 1), (2550, 340, .29)],
              lambda x: 440 + 820 * x)
    s.save()


def call(n, alarm):
    s = Sound(("Startle" if alarm else "Oof") + str(n), 0.51 if alarm else 0.38)
    pitch = 0.89 if n == 1 else 1.16
    if alarm:
        # Gulp, a short upward break, then a smaller catch in the throat.
        s.add(0, 0.143, 0.62, swell(0.36, 0.42), [(870, 340, 1), (2650, 900, 0.6)])
        s.add(0.046, 0.337 if n == 1 else 0.235, 1, swell(0.19, 0.37),
              [(370, 150, 0.97), (810, 190, 0.61), (1640, 430, 0.3), (2630, 620, 0.18)],
              lambda x: pitch * (137 + 153 * ease(x / .31) - 147 * ease((x-.28)/.68)
                                  + 14 * math.sin(24*x) + 9 * math.sin(47*x)))
        s.add(0.313 if n == 1 else .254, 0.18, 0.34 if n == 1 else 0.61, swell(0.24, 0.31), [(360, 170, 1), (1340, 330, .38)],
              lambda x: pitch * (139 - 57*x + 9*math.sin(18*x)))
    else:
        s.add(0, 0.35, 0.76, swell(0.09, 0.13), [(395, 270, 1), (1370, 750, 0.65)])
        s.add(0.014, 0.299, 1, swell(0.17, 0.24),
              [(243, 145, 1), (516, 180, 0.65), (1190, 260, 0.32)],
              lambda x: pitch * (167 - 96 * ease(x/.73) + 8 * math.sin(24*x)))
    s.save()


def step(index):
    s = Sound(f"Step{index}", .19)
    rand = s.rng.uniform
    f = rand(.83, 1.21)
    # Pad first, a damp suction sound as the toes spread, then loose grit.
    s.add(0, .138, .85, burst(6), [(102*f, 62, 1), (174*f, 95, .53), (405*f, 140, .22)])
    s.add(rand(.013, .031), .092, rand(.42, .69), burst(5),
          [(470*f, 192, 1), (1040*f, 415, .68), (2660, 960, .47)])
    s.add(.029, .153, .088, swell(.16, .19),
          [(610*f, 430, 1), (1880, 880, .75), (4890, 2100, .48)])
    for t in [rand(.024, .053), rand(.073, .108)]:
        s.add(t, .059, rand(.21, .35), burst(3.1), [(620*f, 154, 1), (1660*f, 350, .37)],
              lambda x: f * (325 + 571 * ease(x/.61)))
    for _ in range(13):
        s.add(rand(.004, .149), rand(.008, .033), rand(.04, .18), burst(5),
              [(rand(810, 1900), 375, .83), (rand(2400, 4900), 900, .66)])
    s.save()


def hit(name, size, hard):
    s = Sound(name, 0.39)
    rand = s.rng.uniform
    f = rand(0.92, 1.09) / size
    s.add(0, 0.146 * size, 1, burst(5),
          [(120*f, 82, 1), (226*f, 138, .62), (530*f, 280, .25)])
    s.add(rand(.013, .031), .115, .82, burst(5.5),
          [(375*f, 270, .72), (965*f, 540, .76), (2120, 950, .26 + hard*.44)])
    for _ in range(14):
        s.add(rand(0.006, .22), rand(.014, .042), rand(.05, .24), burst(5),
              [(rand(700, 1600), 300, .88), (rand(2200, 4400), 960, .47)])
    if hard:
        s.add(0, .165, hard, burst(7.5), [(760, 420, 1), (1980, 1300, .8), (3800, 900, .46)])
    s.add(.055, .305, .39, burst(4.5), [(108*f, 80, 1), (310, 185, .67), (870, 460, .28)])
    if name == "Prop":
        s.add(.007, .218, .8, burst(6), [(395, 30, 1), (795, 62, .62), (1530, 74, .41)])
    if name == "Landing":
        s.add(.058, .2, .92, burst(5.8), [(135, 117, 1), (450, 320, .65), (1700, 780, .52)])
    s.save()


def mutations():
    # A short intake followed by the throat closing. The accent lands on the
    # first compression of the pose, before the trait-specific movement.
    for part in ("Arms", "Gills", "Belly", "Fins", "Plates"):
        s = Sound("Grow" + part, .98)
        rand = s.rng.uniform
        s.add(0, .146, .34, swell(.62, .75), [(418, 195, 1), (1390, 770, .46), (2850, 850, .24)])
        s.add(.081, .173, .76, swell(.18, .34), [(257, 99, 1), (526, 120, .73), (1050, 310, .31)],
              lambda x: 98 + 123 * ease(x/.29) - 154 * ease((x-.27)/.59))
        s.add(.143, .126, .78, burst(4.6), [(119, 65, 1), (580, 265, .6), (1760, 540, .22)])

        if part == "Arms":
            # Two flexes out of phase and a low effort grunt.
            for t, f in ((.243, 167), (.361, 136)):
                s.add(t, .244, 1, burst(4), [(f, 64, 1), (325, 142, .6), (1120, 550, .37)])
            s.add(.397, .453, .72, swell(.11, .38), [(326, 90, 1), (760, 148, .56), (1690, 380, .17)],
                  lambda x: 136 + 34 * math.sin(x * 5) + 6 * math.sin(x * 36))
        elif part == "Gills":
            # Three wet membranes separate, followed by a whistling breath.
            for i in range(3):
                s.add(.21 + .063*i, .215, .72, burst(3.2),
                      [(505 + i*179, 155, .8), (1370 + i*241, 252, 1), (4390, 1150, .29)])
            s.add(.342, .59, .48, swell(.24, .39), [(563, 180, 1), (1620, 640, .79), (3340, 910, .45)])
            s.add(.35, .371, .4, swell(.48, .67), [(716, 92, 1), (1563, 184, .5)],
                  lambda x: 249 + 109 * ease(x/.48) - 94 * ease((x-.45)/.55))
        elif part == "Belly":
            # A falling, hollow groan with bubbles of unequal size.
            s.add(.186, .69, .86, swell(.18, .45), [(175, 70, 1), (377, 97, .81), (755, 145, .36)],
                  lambda x: 172 - 88 * ease(x/.74) + 9 * math.sin(35*x))
            for t, f in ((.22, 380), (.308, 292), (.453, 186), (.633, 209), (.731, 432)):
                s.add(t, .132, .69, burst(3.6), [(f, 82, 1), (2*f, 185, .36)],
                      lambda x: f * (.65 + ease(x/.7)))
            s.add(.47, .28, .74, burst(4), [(99, 67, 1), (261, 120, .43)])
        elif part == "Fins":
            for t in (.203, .365):
                s.add(t, .25, .48, swell(.52, .64), [(576, 265, .9), (2270, 470, .8), (4280, 1650, .41)])
                for j in range(3):
                    s.add(t + .1 + .023*j, .088, .52, burst(5),
                          [(524 + j*80, 175, 1), (1680 + 230*j, 390, .46), (3780, 940, .31)])
            s.add(.53, .274, .52, swell(.16, .45), [(441, 132, 1), (1325, 283, .48)],
                  lambda x: 174 + 98 * ease(x/.38) - 65 * x)
        else:
            # Four hard plates locking over soft tissue.
            for i, t in enumerate((.216, .297, .414, .54)):
                f = 1.21 - .127 * i
                s.add(t, .158, .85, burst(5.5), [(363*f, 65, 1), (985*f, 78, .79), (2143*f, 153, .48)])
                s.add(t + .017, .195, .72, burst(4), [(135*f, 60, 1), (373, 175, .38)])
                for _ in range(5):
                    s.add(t + rand(.005, .051), .035, .2, burst(4), [(rand(1200, 3200), 570, 1)])
            s.add(.55, .395, .43, swell(.18, .37), [(317, 135, 1), (1120, 380, .54)])
        s.save()


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for variant in (1, 2):
        breathing(f"Inhale{variant}", .83, True, False, variant)
        breathing(f"Exhale{variant}", 1.17, False, False, variant)
        breathing(f"PantIn{variant}", .224, True, True, variant)
        breathing(f"PantOut{variant}", .345, False, True, variant)
        sniff(variant)
        call(variant, False)
        call(variant, True)
    for index in range(1, 6):
        step(index)
    hit("Landing", 1.55, .28)
    hit("Body", 1.26, 0)
    hit("Wall", 1.44, .87)
    hit("Prop", 1.1, .53)
    hit("Stumble", 1.82, .48)
    mutations()
