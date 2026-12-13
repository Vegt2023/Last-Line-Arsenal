"""Synthesizes placeholder suppressed-rifle shot sounds (stdlib only).

Usage: python make_suppressed_shot.py <output_folder> [count]

Each variant layers:
  - a short muffled "thwack" (band-limited noise transient)
  - a low body thump (pitch-dropping sine)
  - a soft "pfft" gas tail (low-passed noise)
  - the bolt carrier cycling: a metallic clack, then a smaller return click
Replace these with real recordings whenever you like; any .wav/.ogg/.mp3/.flac in the folder is used.
"""
import math
import os
import random
import struct
import sys
import wave

RATE = 44100
LENGTH = 0.32  # seconds


class OnePole:
    """One-pole low-pass filter."""

    def __init__(self, cutoff):
        self.a = math.exp(-2.0 * math.pi * cutoff / RATE)
        self.y = 0.0

    def __call__(self, x):
        self.y = (1.0 - self.a) * x + self.a * self.y
        return self.y


def band_noise(rng, n, low, high):
    """White noise band-passed between low and high Hz (difference of two low-passes)."""
    lp_high, lp_low = OnePole(high), OnePole(low)
    out = []
    for _ in range(n):
        x = rng.uniform(-1.0, 1.0)
        out.append(lp_high(x) - lp_low(x))
    return out


def envelope(t, attack, decay):
    if t < attack:
        return t / attack
    return math.exp(-(t - attack) / decay)


def make_variant(seed):
    rng = random.Random(seed)
    n = int(RATE * LENGTH)
    out = [0.0] * n

    # 1) Muffled thwack: the suppressor still lets out a sharp, dull crack.
    thwack = band_noise(rng, n, rng.uniform(250, 400), rng.uniform(3200, 4500))
    for i in range(n):
        out[i] += 2.2 * thwack[i] * envelope(i / RATE, 0.0006, rng.uniform(0.010, 0.014))

    # 2) Body thump: a sine dropping from ~150 Hz to ~55 Hz.
    f0, f1 = rng.uniform(135, 165), rng.uniform(50, 62)
    phase = 0.0
    for i in range(n):
        t = i / RATE
        freq = f1 + (f0 - f1) * math.exp(-t / 0.03)
        phase += 2 * math.pi * freq / RATE
        out[i] += 0.55 * math.sin(phase) * envelope(t, 0.001, 0.035)

    # 3) Gas "pfft" tail.
    tail = band_noise(rng, n, 120, rng.uniform(900, 1400))
    for i in range(n):
        out[i] += 0.9 * tail[i] * envelope(i / RATE, 0.004, rng.uniform(0.045, 0.06))

    # 4) Bolt carrier: metallic clack, then a smaller return click.
    def clack(start, amp):
        modes = [rng.uniform(2500, 3000), rng.uniform(3900, 4400), rng.uniform(6000, 6800)]
        click = band_noise(rng, n, 2000, 9000)
        s = int(start * RATE)
        for i in range(s, n):
            t = (i - s) / RATE
            ring = sum(math.sin(2 * math.pi * f * t) / (k + 1) for k, f in enumerate(modes))
            out[i] += amp * (0.8 * click[i] * envelope(t, 0.0002, 0.0015) + 0.35 * ring * envelope(t, 0.0003, 0.009))

    clack(rng.uniform(0.018, 0.026), 0.55)
    clack(rng.uniform(0.060, 0.075), 0.30)

    # Normalize to -1 dBFS and fade the very end.
    peak = max(abs(x) for x in out) or 1.0
    gain = 0.89 / peak
    fade = int(0.02 * RATE)
    for i in range(n):
        out[i] *= gain
        if i > n - fade:
            out[i] *= (n - i) / fade
    return out


def write_wav(path, samples):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s)) * 32767)) for s in samples))


def main():
    folder = sys.argv[1]
    count = int(sys.argv[2]) if len(sys.argv) > 2 else 4
    os.makedirs(folder, exist_ok=True)
    for k in range(count):
        path = os.path.join(folder, f"suppressed_{k + 1:02d}.wav")
        write_wav(path, make_variant(1000 + k))
        print("wrote", path)


if __name__ == "__main__":
    main()
