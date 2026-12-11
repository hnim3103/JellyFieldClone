# Synthesizes the game's bubbly SFX as 16-bit mono WAVs into Assets/Resources/Sfx.
# Run: python Tools/Audio/make_sfx.py   (stdlib only, deterministic)
import math
import os
import random
import struct
import wave

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Sfx")
random.seed(7)


def env(t, dur, attack=0.005, curve=4.0):
    """Fast attack, exponential-ish decay to 0 at dur."""
    if t < attack:
        return t / attack
    x = (t - attack) / max(1e-6, dur - attack)
    return max(0.0, (1 - x)) ** curve


def tone(dur, f0, f1=None, wave_fn=math.sin, curve=4.0, attack=0.005, vib=0.0):
    """Pitch glide f0 -> f1 (exponential) with envelope; returns float samples."""
    f1 = f1 or f0
    n = int(SR * dur)
    out, phase = [], 0.0
    for i in range(n):
        t = i / SR
        f = f0 * (f1 / f0) ** (t / dur)
        f *= 1 + vib * math.sin(2 * math.pi * 6 * t)
        phase += 2 * math.pi * f / SR
        out.append(wave_fn(phase) * env(t, dur, attack, curve))
    return out


def tri(p):
    return 2 / math.pi * math.asin(math.sin(p))


def noise(dur, curve=6.0, lp=0.15):
    n, y, out = int(SR * dur), 0.0, []
    for i in range(n):
        y += lp * (random.uniform(-1, 1) - y)  # one-pole low-pass
        out.append(y * env(i / SR, dur, 0.001, curve))
    return out


def mix(*tracks, offsets=None):
    offsets = offsets or [0] * len(tracks)
    n = max(int(o * SR) + len(t) for t, o in zip(tracks, offsets))
    out = [0.0] * n
    for t, o in zip(tracks, offsets):
        s = int(o * SR)
        for i, v in enumerate(t):
            out[s + i] += v
    return out


def save(name, samples, gain=0.8):
    peak = max(1e-6, max(abs(s) for s in samples))
    data = b"".join(struct.pack("<h", int(max(-1, min(1, s / peak * gain)) * 32767)) for s in samples)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data)
    print("wrote", name)


os.makedirs(OUT, exist_ok=True)

# Pick up: quick rising bloop
save("pick", tone(0.12, 380, 760, curve=2.5), 0.55)
# Place: soft squishy thud + short low wobble
save("place", mix(tone(0.16, 210, 110, curve=3, vib=0.08), noise(0.06, lp=0.08)), 0.75)
# Invalid drop: two low boops
save("invalid", mix(tone(0.09, 240, 200, tri), tone(0.12, 180, 150, tri), offsets=[0, 0.1]), 0.6)
# Pop: bubbly burst — fast downward chirp over a click of noise
save("pop", mix(tone(0.09, 1100, 320, curve=3), noise(0.03, lp=0.5), tone(0.06, 1700, 900, curve=5)), 0.8)
# Expand: gloopy slide up
save("expand", tone(0.22, 160, 330, tri, curve=1.8, vib=0.12), 0.5)
# Goal complete: bright two-note ding
save("goal", mix(tone(0.25, 1046, curve=3), tone(0.35, 1568, curve=3), offsets=[0, 0.08]), 0.6)
# UI click
save("click", mix(tone(0.05, 900, 600, curve=4), noise(0.015, lp=0.6)), 0.5)
# Win: rising major arpeggio + sparkle
notes = [523, 659, 784, 1046]
save("win", mix(*[tone(0.35, f, wave_fn=tri, curve=2.5) for f in notes] + [tone(0.6, 2093, curve=3, vib=0.01)],
                offsets=[0, 0.1, 0.2, 0.3, 0.42]), 0.7)
# Lose: descending minor, wobbly
save("lose", mix(*[tone(0.4, f, f * 0.97, tri, curve=2, vib=0.03) for f in [392, 311, 262]],
                 offsets=[0, 0.22, 0.44]), 0.6)
