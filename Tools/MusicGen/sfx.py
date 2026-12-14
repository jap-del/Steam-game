"""Render the game's sound effects into Assets/Resources/Audio as Sfx_<Name>.ogg (needs numpy and ffmpeg).

    python3 Tools/MusicGen/sfx.py                    # every sound
    python3 Tools/MusicGen/sfx.py Slash Hit          # only some
    python3 Tools/MusicGen/sfx.py --preview DIR      # also MP3 copies and one file with all of them in a row

Each sound is built in layers the way a sound designer would stack samples: a short transient (the click or crack
that tells you something happened), a body (the weight of it) and a tail (air, ring or room). The names match the
Sound enum in Sfx.cs. Sounds the player hears all the time (Slash, Hit) come in three takes; the game picks one at
random so a long fight does not repeat the same sample. Sfx.cs falls back to its old built-in recipe for any sound
that has no file.
"""
import hashlib
import math
import os
import subprocess
import sys
import tempfile
import uuid

import numpy as np

import synth
from synth import SR, secs, fft_filter, make_ir, fft_convolve

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Audio'))

# Short sounds decompress when loaded so they start without delay.
SFX_META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.8
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  preloadAudioData: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


# ------------------------------------------------------------------ building blocks

def noise(n):
    return synth.RNG.standard_normal(n)


def tt(n):
    return np.arange(n) / SR


def env(n, a=0.002, decay=10.0, hold=0.0):
    """Attack in a seconds, hold, then exponential decay (larger = shorter)."""
    t = tt(n)
    return np.clip(t / max(a, 1e-4), 0, 1) * np.exp(-np.maximum(t - a - hold, 0) * decay)


def swell(n, peak=0.5, power=1.0):
    """Rises to its top at `peak` (0..1 of the length) and falls back to zero."""
    x = np.linspace(0, 1, n)
    up = np.clip(x / peak, 0, 1)
    down = np.clip((1 - x) / (1 - peak), 0, 1)
    return (np.minimum(up, down)) ** power


def osc(freq, n, kind='sin', phase=0.0):
    """freq is a number or an array (Hz per sample)."""
    f = np.broadcast_to(np.asarray(freq, dtype=float), (n,))
    ph = 2 * np.pi * np.cumsum(f) / SR + phase
    if kind == 'sin':
        return np.sin(ph)
    if kind == 'tri':
        return 2 / np.pi * np.arcsin(np.sin(ph))
    if kind == 'saw':
        # band-limited enough for low notes: sum the first harmonics
        y = np.zeros(n)
        for k in range(1, 14):
            y += np.sin(ph * k) / k * (1.0 if k * f.max() < SR * 0.45 else 0.0)
        return y * 0.6
    if kind == 'sq':
        y = np.zeros(n)
        for k in range(1, 14, 2):
            y += np.sin(ph * k) / k * (1.0 if k * f.max() < SR * 0.45 else 0.0)
        return y * 0.9
    raise ValueError(kind)


def drop(f0, f1, n, rate):
    """Frequency that falls (or rises) from f0 toward f1, fast at first."""
    return f1 + (f0 - f1) * np.exp(-tt(n) * rate)


def glide(f0, f1, n):
    """Even glide in pitch from f0 to f1 over the whole sound."""
    return f0 * (f1 / f0) ** np.linspace(0, 1, n)


def band(n, lo, hi, order=2):
    return fft_filter(noise(n), lo, hi, order)


def svf(x, f0, f1, q=2.0, mode='bp'):
    """Resonant filter whose centre sweeps from f0 to f1 (exponentially) across the sound."""
    n = len(x)
    fc = f0 * (f1 / f0) ** np.linspace(0, 1, n)
    g = 2 * np.sin(np.pi * np.minimum(fc, SR * 0.22) / SR)
    damp = 1.0 / q
    low = band_ = 0.0
    out = np.zeros(n)
    for i in range(n):
        high = x[i] - low - damp * band_
        band_ += g[i] * high
        low += g[i] * band_
        out[i] = band_ if mode == 'bp' else (low if mode == 'lp' else high)
    return out


def metal(partials, n):
    """Inharmonic ringing: list of (freq, amp, decay)."""
    t = tt(n)
    y = np.zeros(n)
    for f, a, d in partials:
        y += a * np.sin(2 * np.pi * f * t + synth.RNG.uniform(0, 6.28)) * np.exp(-t * d)
    return y * np.clip(t / 0.0006, 0, 1)


def bellnote(freq, n, decay=3.0, bright=1.0):
    """A small struck bell: a few inharmonic partials, the high ones die first."""
    ratios = [(1.0, 1.0, 1.0), (2.0, 0.55, 1.4), (2.76, 0.4 * bright, 1.9), (5.4, 0.22 * bright, 2.8), (8.9, 0.1 * bright, 3.8)]
    return metal([(freq * r, a, decay * k) for r, a, k in ratios], n)


def sat(x, drive=2.0):
    return np.tanh(x * drive) / np.tanh(drive)


def at(n, *parts):
    """Mix (signal, start seconds, gain) parts into n samples."""
    y = np.zeros(n)
    for sig, start, gain in parts:
        s = secs(start)
        if s >= n:
            continue
        m = min(len(sig), n - s)
        y[s:s + m] += sig[:m] * gain
    return y


def room(x, t60=0.6, tone=5000.0, wet=0.2):
    """Add a short room after the sound. The result is longer by the tail."""
    ir = make_ir(t60, tone)[0]
    tail = fft_convolve(x, ir)[:len(x) + len(ir) // 2]
    y = np.zeros(len(tail))
    y[:len(x)] += x
    return y + tail * wet


def sparkle(n, count, lo, hi, spread, decay=60.0, gain=1.0):
    """Little glints: short high pings scattered over the first `spread` seconds."""
    y = np.zeros(n)
    for _ in range(count):
        f = synth.RNG.uniform(lo, hi)
        start = synth.RNG.uniform(0, spread)
        ln = secs(0.12)
        ping = np.sin(2 * np.pi * f * tt(ln)) * np.exp(-tt(ln) * decay)
        y = y + at(n, (ping, start, synth.RNG.uniform(0.4, 1.0) * gain))
    return y


def finish(x, peak=0.8, hp=35.0):
    x = fft_filter(x, hp, None, 2)
    k = min(len(x), secs(0.002))
    x[:k] *= np.linspace(0, 1, k)
    k = min(len(x), secs(0.012))
    x[-k:] *= np.linspace(1, 0, k)
    # trim silence at the end
    a = np.abs(x)
    last = np.nonzero(a > a.max() * 0.002)[0]
    if len(last):
        x = x[:min(len(x), last[-1] + secs(0.02))]
    m = np.abs(x).max()
    return x * (peak / max(m, 1e-9))


# ------------------------------------------------------------------ the sounds

def slash(v=0):
    """The player's sword. Air cut first, a thin steel ring under it, a little weight at the start."""
    n = secs(0.22)
    air = svf(noise(n), 5600 * (1 + 0.07 * v), 900 + 120 * v, q=1.4) * env(n, 0.01, 20)
    hiss = band(n, 6000, 14000) * env(n, 0.004, 45) * 0.35
    ring = metal([(3150 + 140 * v, 0.2, 34), (4750 + 90 * v, 0.12, 42), (6300, 0.07, 55)], n)
    thump = osc(drop(260, 95, n, 30), n) * env(n, 0.002, 38) * 0.3
    x = air * 1.0 + hiss + ring * 0.35 + thump
    return finish(room(x, 0.35, 6500, 0.1), 0.9)


def hit(v=0):
    """A blow that lands: a deep punch, a crunch, a bright snap."""
    n = secs(0.3)
    body = osc(drop(175 + 12 * v, 52, n, 24), n) * env(n, 0.001, 16)
    crunch = band(n, 700 + 100 * v, 4200) * env(n, 0.0005, 50)
    snap = band(n, 3500, 11000) * env(n, 0.0003, 130) * 0.55
    sub = osc(46, n) * env(n, 0.003, 13) * 0.45
    x = sat(body * 1.1 + crunch * 0.85 + snap + sub, 2.4)
    return finish(room(x, 0.3, 4000, 0.07), 0.6)


def pincer():
    """Player and shadow strike together: a heavier hit and a bright double chime that rings out."""
    n = secs(0.9)
    h = hit(1)
    bells = at(n, (bellnote(988, n, 2.2), 0.0, 0.32), (bellnote(1480, n, 2.4), 0.045, 0.26), (bellnote(1976, n, 2.8), 0.09, 0.16))
    glint = sparkle(n, 10, 4000, 9000, 0.18, 50, 0.12)
    x = at(n, (h / max(np.abs(h).max(), 1e-9), 0, 0.9)) + bells + glint
    return finish(room(x, 0.9, 7000, 0.22), 0.92)


def block():
    """A shield takes the hit: a metal clang with a dull knock."""
    n = secs(0.5)
    clang = metal([(1180, 1.0, 9), (1730, 0.7, 12), (2410, 0.5, 15), (3320, 0.35, 19), (4470, 0.2, 26), (610, 0.4, 14)], n)
    knock = osc(drop(320, 140, n, 40), n) * env(n, 0.001, 35) * 0.6
    click = band(n, 2500, 9000) * env(n, 0.0003, 160) * 0.7
    x = sat(clang * 0.6 + knock + click, 1.6)
    return finish(room(x, 0.5, 6000, 0.14), 0.63)


def hurt():
    """The player is hit: a dull blow, a crack and a sour falling tone."""
    n = secs(0.45)
    blow = osc(drop(140, 45, n, 18), n) * env(n, 0.001, 12)
    crack = band(n, 1200, 6000) * env(n, 0.0004, 70) * 0.8
    sour = (osc(glide(520, 260, n), n, 'saw') + osc(glide(545, 272, n), n, 'saw')) * env(n, 0.004, 9) * 0.25
    sour = fft_filter(sour, None, 2400, 2)
    x = sat(blow * 1.2 + crack + sour, 2.0)
    return finish(room(x, 0.3, 3500, 0.08), 0.62)


def jump():
    n = secs(0.16)
    air = svf(noise(n), 500, 2600, q=1.6) * swell(n, 0.25) * 0.8
    blip = osc(glide(260, 540, n), n, 'tri') * env(n, 0.004, 22) * 0.35
    return finish(air + blip, 0.42)


def dash():
    n = secs(0.32)
    air = svf(noise(n), 3200, 600, q=2.2) * swell(n, 0.18, 1.2)
    low = osc(drop(180, 70, n, 9), n) * swell(n, 0.2) * 0.35
    x = air + low
    return finish(room(x, 0.25, 5000, 0.08), 0.62)


def swap():
    """Trading places with the shadow: a reversed shimmer that snaps into two rising tones."""
    n = secs(0.45)
    rev = band(n, 2500, 12000)[::-1] * (np.linspace(0, 1, n) ** 3) * 0.5
    rev[secs(0.16):] = 0
    tones = (osc(glide(440, 880, n), n) + osc(glide(660, 1320, n), n) * 0.6) * env(n, 0.003, 9)
    tones = at(n, (tones, 0.15, 0.5))
    glint = sparkle(n, 6, 3000, 7000, 0.3, 45, 0.15)
    x = rev + tones + at(n, (glint, 0.15, 1.0))
    return finish(room(x, 0.6, 6000, 0.2), 0.62)


def anchor():
    """The shadow is pinned: a deep thud, a chain's clank and a low hum that holds."""
    n = secs(0.8)
    thud = osc(drop(110, 44, n, 12), n) * env(n, 0.002, 8)
    clank = metal([(620, 0.6, 22), (910, 0.5, 26), (1490, 0.35, 30), (2210, 0.2, 38)], n)
    hum = (osc(98, n) + osc(147, n) * 0.5) * env(n, 0.02, 4) * 0.25
    x = sat(thud + clank * 0.5 + hum, 1.5)
    return finish(room(x, 0.9, 3000, 0.2), 0.53)


def pulse():
    """The shadow wave from a pinned clone: a deep boom that rushes outward."""
    n = secs(0.7)
    boom = osc(drop(85, 34, n, 7), n) * env(n, 0.002, 6)
    rush = svf(noise(n), 300, 2200, q=1.2) * swell(n, 0.2) * 0.5
    ring = osc(glide(392, 196, n), n, 'tri') * env(n, 0.01, 7) * 0.18
    x = boom + rush + ring
    # a short comb (two close echoes) gives it a hollow, otherworldly edge
    x = x + np.concatenate([np.zeros(secs(0.007)), x[:-secs(0.007)]]) * 0.5
    return finish(room(sat(x, 1.4), 0.8, 2500, 0.22), 0.82)


def warn():
    n = secs(0.16)
    x = metal([(1760, 1.0, 26), (2640, 0.5, 32), (3520, 0.25, 42)], n) + band(n, 3000, 9000) * env(n, 0.0003, 200) * 0.3
    return finish(x, 0.28)


def shoot():
    """An enemy bolt: a falling magic zap with a fizz."""
    n = secs(0.24)
    zap = osc(drop(1500, 360, n, 22), n) * env(n, 0.002, 14)
    sub = fft_filter(osc(drop(300, 120, n, 18), n, 'sq'), None, 900, 2) * env(n, 0.002, 16) * 0.35
    fizz = band(n, 2000, 7000) * env(n, 0.001, 26) * 0.25
    return finish(room(zap + sub + fizz, 0.3, 6000, 0.1), 0.38)


def enemy_die():
    """A monster falls apart: a thump, a crunchy burst and a little falling sparkle as it dissolves."""
    n = secs(0.75)
    thump = osc(drop(140, 40, n, 16), n) * env(n, 0.001, 11)
    burst = band(n, 400, 3500) * env(n, 0.0005, 14) * 0.7
    poof = band(n, 120, 900) * swell(n, 0.12, 1.5) * 0.4
    notes = [1568, 1175, 880, 659]
    fall = at(n, *[(bellnote(f, n, 6.0, 0.6), 0.05 + k * 0.045, 0.16) for k, f in enumerate(notes)])
    x = sat(thump + burst + poof, 1.8) + fall
    return finish(room(x, 0.5, 5000, 0.15), 0.6)


def explosion():
    n = secs(1.3)
    b = synth.boom(1.3, 1.0)[:n]
    mid = band(n, 180, 2200) * env(n, 0.002, 6) * 0.8
    crackle = np.zeros(n)
    for _ in range(60):
        s = int(synth.RNG.uniform(0, 0.5) * SR)
        crackle[s] += synth.RNG.uniform(-1, 1)
    crackle = fft_filter(crackle, 1200, 6000) * env(n, 0.001, 4) * 6
    x = sat(b * 1.2 + mid + crackle, 2.2)
    return finish(room(x, 1.0, 3000, 0.18), 0.65)


def coin(f):
    n = secs(0.35)
    return metal([(f, 1.0, 22), (f * 1.5, 0.6, 26), (f * 2.05, 0.35, 32), (f * 2.9, 0.2, 40)], n)


def buy():
    """Coins on the counter and a little register chime."""
    n = secs(0.85)
    x = at(n, (coin(2637), 0.0, 0.5), (coin(3135), 0.06, 0.42), (coin(2794), 0.13, 0.38),
           (bellnote(1319, n, 3.0), 0.2, 0.35), (bellnote(1976, n, 3.2), 0.26, 0.28))
    return finish(room(x, 0.6, 7000, 0.18), 0.66)


def deny():
    n = secs(0.3)
    buzz = fft_filter(osc(150, n, 'sq'), None, 900, 2)
    gate = np.zeros(n)
    gate[:secs(0.11)] = 1
    gate[secs(0.15):secs(0.27)] = 1
    gate = np.convolve(gate, np.ones(200) / 200, 'same')
    return finish(buzz * gate * 0.6, 0.25)


def door_open():
    """A gate of light opens: a rising rush and a bright chord rolled upward."""
    n = secs(1.2)
    rush = svf(noise(n), 300, 2400, q=1.3) * swell(n, 0.35) * 0.45
    notes = [523, 659, 784, 1047, 1319]
    chord = at(n, *[(bellnote(f, n, 2.0), 0.05 + k * 0.05, 0.22) for k, f in enumerate(notes)])
    x = rush + chord + at(n, (sparkle(n, 8, 3000, 8000, 0.4, 40, 0.1), 0.1, 1.0))
    return finish(room(x, 1.4, 6000, 0.28), 0.7)


def solve():
    n = secs(1.5)
    notes = [523, 659, 784, 1047, 1319, 1568]
    x = at(n, *[(bellnote(f, n, 1.8), k * 0.075, 0.24) for k, f in enumerate(notes)])
    x += at(n, (sparkle(n, 14, 4000, 10000, 0.6, 35, 0.12), 0.3, 1.0))
    return finish(room(x, 1.6, 7000, 0.3), 0.7)


def boss_intro():
    n = secs(2.2)
    rise = synth.reverse_swell(1.0, 1.0)
    rise = np.concatenate([rise, np.zeros(n)])[:n]
    hit_ = synth.boom(1.2, 1.0)
    drum = synth.taiko(0.8, 1.0)
    x = at(n, (rise, 0.0, 0.8), (hit_, 1.0, 1.0), (drum, 1.0, 0.7))
    return finish(room(sat(x, 1.6), 1.6, 2500, 0.25), 0.92)


def boss_rage():
    """A roar: a growl that rises and shakes, with breath noise."""
    n = secs(1.2)
    f = glide(85, 140, n) * (1 + 0.06 * np.sin(2 * np.pi * 17 * tt(n)))
    growl = osc(f, n, 'saw') + osc(f * 1.01, n, 'saw') * 0.7 + osc(f * 0.5, n, 'sq') * 0.4
    growl = fft_filter(growl, None, 2200, 2) * swell(n, 0.3, 0.8)
    breath = band(n, 300, 1800) * (0.6 + 0.4 * np.sin(2 * np.pi * 31 * tt(n))) * swell(n, 0.25) * 0.5
    x = sat(growl * 0.7 + breath, 2.6)
    return finish(room(x, 0.9, 3000, 0.2), 0.9)


def boss_slam():
    n = secs(1.0)
    b = synth.boom(1.0, 1.0)[:n]
    rubble = band(n, 100, 1400) * env(n, 0.001, 7) * 0.8
    debris = np.zeros(n)
    for _ in range(25):
        s = int(synth.RNG.uniform(0.02, 0.5) * SR)
        debris[s] += synth.RNG.uniform(-1, 1)
    debris = fft_filter(debris, 800, 4000) * 5
    x = sat(b * 1.3 + rubble + debris, 2.4)
    return finish(room(x, 1.0, 2500, 0.16), 0.78)


def boss_die():
    """A boss falls: a long breaking roar that sinks, then the body turns to light."""
    n = secs(2.8)
    b = synth.boom(2.0, 1.0)
    sink = fft_filter(osc(glide(300, 40, n), n, 'saw'), None, 1800, 2) * env(n, 0.01, 1.6) * 0.5
    crash = synth.crash(1.0, 2.0)
    lights = at(n, *[(bellnote(f, n, 1.2, 0.8), 1.0 + k * 0.12, 0.16) for k, f in enumerate([784, 988, 1175, 1568, 1976])])
    x = at(n, (b, 0, 1.0), (crash, 0, 0.5)) + sink + lights
    return finish(room(sat(x, 1.8), 2.0, 4000, 0.25), 0.92)


def shatter():
    n = secs(0.8)
    shards = np.zeros(n)
    for _ in range(28):
        f = synth.RNG.uniform(2800, 9000)
        start = synth.RNG.uniform(0, 0.22) ** 1.6
        ln = secs(0.25)
        shards = shards + at(n, (np.sin(2 * np.pi * f * tt(ln)) * np.exp(-tt(ln) * synth.RNG.uniform(25, 60)), start, synth.RNG.uniform(0.2, 0.6)))
    burst = band(n, 3000, 14000) * env(n, 0.0005, 18) * 0.8
    crack = band(n, 500, 3000) * env(n, 0.0003, 60) * 0.6
    return finish(room(shards + burst + crack, 0.7, 8000, 0.2), 0.75)


def chime():
    n = secs(1.3)
    x = at(n, (bellnote(1318, n, 2.0), 0, 0.5), (bellnote(1322, n, 2.0), 0, 0.3), (bellnote(1976, n, 2.4), 0.08, 0.35))
    return finish(room(x, 1.2, 8000, 0.3), 0.6)


def beam():
    """Light gathers and fires: a rising buzz through a resonant filter, crackling."""
    n = secs(0.7)
    buzz = osc(glide(160, 640, n), n, 'saw') + osc(glide(162, 646, n), n, 'saw')
    buzz = svf(buzz, 400, 4000, q=5.0) * swell(n, 0.75, 0.7)
    crack = np.zeros(n)
    for _ in range(40):
        crack[int(synth.RNG.uniform(0.2, 0.65) * SR)] += synth.RNG.uniform(-1, 1)
    crack = fft_filter(crack, 2000, 9000) * 4
    sub = osc(glide(60, 120, n), n) * swell(n, 0.8) * 0.4
    return finish(room(sat(buzz * 0.6 + crack + sub, 1.8), 0.6, 6000, 0.16), 0.7)


def judgment():
    """A strike from above: a held heavenly chord under a thunderclap."""
    n = secs(2.0)
    chord = np.zeros(n)
    for f in (220, 277.2, 329.6, 440, 554.4):
        for d in (-3, 0, 3):
            chord += osc(f * 2 ** (d / 1200), n, 'saw') * 0.1
    chord = fft_filter(chord, 200, 2600, 2) * swell(n, 0.25, 0.8)
    thunder = synth.boom(1.6, 1.0)
    clap = band(n, 1500, 9000) * env(n, 0.001, 9) * 0.8
    x = at(n, (chord, 0, 0.6), (thunder, 0.0, 1.0)) + clap
    return finish(room(sat(x, 1.6), 1.8, 5000, 0.3), 0.92)


def mark():
    n = secs(0.8)
    x = at(n, (bellnote(660, n, 3.0), 0, 0.35), (bellnote(990, n, 3.0), 0.1, 0.3), (bellnote(1320, n, 3.4), 0.2, 0.22))
    x += osc(glide(660, 990, n), n, 'tri') * env(n, 0.01, 8) * 0.12
    return finish(room(x, 0.8, 6000, 0.25), 0.6)


def tick():
    """A clock tick, also the menu cursor: short and woody."""
    n = secs(0.06)
    x = metal([(2400, 0.6, 140), (3600, 0.3, 170)], n) + osc(900, n) * env(n, 0.0005, 120) * 0.6 + band(n, 4000, 12000) * env(n, 0.0002, 300) * 0.4
    return finish(x, 0.5)


def cage():
    """Iron bars slam down and rattle."""
    n = secs(1.0)
    bars = metal([(310, 0.8, 5), (440, 0.6, 6), (622, 0.5, 7), (877, 0.4, 8), (1245, 0.3, 10), (1760, 0.2, 13)], n)
    rattle = bars * (0.75 + 0.25 * np.sin(2 * np.pi * 23 * tt(n)))
    thud = osc(drop(120, 50, n, 14), n) * env(n, 0.001, 10)
    clank = band(n, 1500, 7000) * env(n, 0.0004, 80) * 0.6
    return finish(room(sat(rattle * 0.6 + thud + clank, 1.6), 0.7, 4000, 0.18), 0.82)


def freeze():
    """Time stops: the world sinks with a whoomp and freezes into a high, glassy chord."""
    n = secs(1.4)
    whoomp = osc(glide(420, 70, n), n) * env(n, 0.003, 5) * 0.8
    trem = 0.7 + 0.3 * np.sin(2 * np.pi * 9 * tt(n))
    ice = np.zeros(n)
    for f in (2093, 2349, 2637, 3136):
        ice += osc(f, n) * 0.18
    ice = ice * trem * swell(n, 0.2, 0.7)
    glints = sparkle(n, 16, 5000, 11000, 0.8, 40, 0.15)
    x = at(n, (whoomp, 0, 1.0), (ice, 0.08, 1.0)) + glints
    return finish(room(x, 1.8, 9000, 0.3), 0.66)


def spike():
    n = secs(0.32)
    up = svf(noise(n), 1500, 7000, q=3.0) * env(n, 0.004, 14)
    ring = metal([(2400, 0.5, 26), (3600, 0.35, 30)], n)
    thud = osc(drop(200, 80, n, 30), n) * env(n, 0.001, 30) * 0.5
    return finish(room(up + ring * 0.5 + thud, 0.3, 6000, 0.1), 0.62)


def clear():
    """The whole run is won: a brass chord and bells rolling up, ringing long."""
    n = secs(2.6)
    brass_ = np.zeros(n)
    for f in (261.6, 329.6, 392.0, 523.3):
        tone = synth.brass(f, 1.8)
        brass_ = brass_ + at(n, (tone, 0.42, 0.22))
    bells = at(n, *[(bellnote(f, n, 1.4), k * 0.14, 0.25) for k, f in enumerate([523, 659, 784, 1047])])
    x = bells + brass_ + at(n, (sparkle(n, 18, 4000, 10000, 1.0, 30, 0.1), 0.4, 1.0))
    return finish(room(x, 2.2, 6000, 0.3), 0.78)


def bell():
    n = secs(3.2)
    x = synth.bell(196, 3.0) if hasattr(synth, 'bell') else bellnote(196, n, 0.8)
    x = np.concatenate([x, np.zeros(n)])[:n]
    x += bellnote(98, n, 0.6, 0.5) * 0.5
    x += band(n, 800, 5000) * env(n, 0.0004, 40) * 0.25
    return finish(room(x, 3.0, 3000, 0.3), 0.85)


def palm():
    """Child and shadow touch palms: a small warm chime and a breath of air."""
    n = secs(1.5)
    x = at(n, (bellnote(784, n, 1.6, 0.6), 0, 0.3), (bellnote(1175, n, 1.8, 0.6), 0.07, 0.24), (bellnote(1568, n, 2.0, 0.5), 0.14, 0.16))
    x += band(n, 400, 3000) * swell(n, 0.1, 1.5) * 0.06
    return finish(room(x, 1.6, 5000, 0.3), 0.55)


def rise():
    """The shadow stands up out of the ground: a low airy swell and a whisper."""
    n = secs(1.0)
    air = svf(noise(n), 120, 1200, q=1.4) * swell(n, 0.7, 1.2) * 0.8
    whisper = band(n, 2500, 6000) * swell(n, 0.6, 2.0) * 0.15
    sub = osc(glide(55, 110, n), n) * swell(n, 0.7) * 0.4
    return finish(room(air + whisper + sub, 0.9, 3000, 0.2), 0.55)


def hum():
    """A sun or a night filling up: a low beating drone that swells."""
    n = secs(1.5)
    drone = osc(110, n) + osc(111.5, n) * 0.8 + osc(165, n) * 0.4 + osc(55, n) * 0.5
    drone = drone * swell(n, 0.55, 1.0)
    air = band(n, 200, 900) * swell(n, 0.5) * 0.2
    return finish(room(drone + air, 1.2, 2000, 0.2), 0.62)


SOUNDS = {
    'Slash': lambda: slash(0), 'Slash_2': lambda: slash(1), 'Slash_3': lambda: slash(-1),
    'Hit': lambda: hit(0), 'Hit_2': lambda: hit(1), 'Hit_3': lambda: hit(-1),
    'Pincer': pincer, 'Block': block, 'Hurt': hurt, 'Jump': jump, 'Dash': dash, 'Swap': swap,
    'Anchor': anchor, 'Warn': warn, 'Shoot': shoot, 'EnemyDie': enemy_die, 'Explosion': explosion,
    'Buy': buy, 'Deny': deny, 'DoorOpen': door_open, 'Solve': solve, 'BossIntro': boss_intro,
    'BossRage': boss_rage, 'BossSlam': boss_slam, 'BossDie': boss_die, 'Shatter': shatter, 'Chime': chime,
    'Beam': beam, 'Judgment': judgment, 'Mark': mark, 'Tick': tick, 'Cage': cage, 'Freeze': freeze,
    'Spike': spike, 'Clear': clear, 'Bell': bell, 'Palm': palm, 'Rise': rise, 'Pulse': pulse, 'Hum': hum,
}


def guid_for(path):
    meta = path + '.meta'
    if os.path.exists(meta):
        for line in open(meta):
            if line.startswith('guid:'):
                return line.split()[1]
    return uuid.uuid4().hex


def encode(wav, dst, args):
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', wav] + args + [dst], check=True)


def render(name):
    synth.RNG = np.random.default_rng(int(hashlib.md5(('sfx' + name).encode()).hexdigest()[:8], 16))
    x = SOUNDS[name]()
    return np.clip(x, -1, 1)


def main(argv):
    preview = None
    if '--preview' in argv:
        i = argv.index('--preview')
        preview = argv[i + 1]
        argv = argv[:i] + argv[i + 2:]
        os.makedirs(preview, exist_ok=True)
    names = argv or list(SOUNDS)
    reel = []
    with tempfile.TemporaryDirectory() as tmp:
        for name in names:
            x = render(name)
            wav = os.path.join(tmp, name + '.wav')
            synth.write_wav(wav, x[None, :])
            dst = os.path.join(OUT, 'Sfx_' + name + '.ogg')
            encode(wav, dst, ['-c:a', 'libvorbis', '-q:a', '7'])
            with open(dst + '.meta', 'w') as f:
                f.write(SFX_META.format(guid=guid_for(dst)))
            if preview:
                reel += [x, np.zeros(secs(0.7))]
            print('%-10s %5.2fs  %5.1f KB' % (name, len(x) / SR, os.path.getsize(dst) / 1024))
        if preview and reel:
            wav = os.path.join(tmp, 'reel.wav')
            synth.write_wav(wav, np.concatenate(reel)[None, :])
            encode(wav, os.path.join(preview, 'sfx_preview.mp3'), ['-c:a', 'libmp3lame', '-b:a', '192k'])


if __name__ == '__main__':
    main(sys.argv[1:])
