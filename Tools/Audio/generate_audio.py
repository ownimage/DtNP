"""Original DtNP sounds and Winter Patrol loop. Python standard library only.

Usage: python Tools/Audio/generate_audio.py [output_directory]
"""
from array import array
from pathlib import Path
import hashlib
import json
import math
import random
import sys
import wave

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[2] / 'Assets/Resources/NorthPoleAudio'
OUT.mkdir(parents=True, exist_ok=True)
TAU = 2 * math.pi
manifest = {}


def save(name, samples, rate, channels=1):
    peak = max(abs(v) for v in samples) or 1
    scale = .86 / peak
    pcm = array('h', (round(max(-1, min(1, v * scale)) * 32767) for v in samples))
    if sys.byteorder != 'little':
        pcm.byteswap()
    with wave.open(str(OUT / (name + '.wav')), 'wb') as file:
        file.setnchannels(channels)
        file.setsampwidth(2)
        file.setframerate(rate)
        file.writeframes(pcm.tobytes())
    manifest[name] = dict(seconds=len(samples) / rate / channels,
                          peak=.86, rms=math.sqrt(sum((v * scale) ** 2 for v in samples) / len(samples)),
                          sha256=hashlib.sha256((OUT / (name + '.wav')).read_bytes()).hexdigest())


for kind, length in [('Bazooka', .65), ('Cannon', .46), ('Carrot', .24), ('BazookaHit', .8), ('CannonHit', .45), ('CarrotHit', .16)]:
    rate = 44100
    rng = random.Random(231 + len(kind))
    result = array('f')
    low = phase = 0
    for i in range(round(rate * length)):
        t = i / rate
        noise = rng.uniform(-1, 1)
        low = low * .94 + noise * .06
        if kind == 'Bazooka':
            frequency = 44 + 100 * math.exp(-t * 18)
            phase += TAU * frequency / rate
            v = .75 * math.sin(phase) * math.exp(-t * 9) + 1.8 * low * math.exp(-t * 6) + .17 * noise * math.exp(-t * 13)
        elif kind == 'Cannon':
            phase += TAU * (65 + 115 * math.exp(-t * 30)) / rate
            v = math.sin(phase) * math.exp(-t * 17) + .35 * noise * math.exp(-t * 65)
            v += .15 * (math.sin(TAU * 463 * t) + .5 * math.sin(TAU * 1079 * t)) * math.exp(-t * 19)
        elif kind == 'Carrot':
            phase += TAU * (260 + 880 * math.exp(-t * 22)) / rate
            v = (math.sin(phase) + .22 * math.sin(phase * 2)) * math.exp(-t * 20) + .07 * noise * math.exp(-t * 120)
        elif kind == 'BazookaHit':
            phase += TAU * (32 + 60 * math.exp(-t * 16)) / rate
            v = .8 * math.sin(phase) * math.exp(-t * 7) + 3 * low * math.exp(-t * 5) + .35 * noise * math.exp(-t * 24)
        elif kind == 'CannonHit':
            v = .6 * noise * math.exp(-t * 22) + .4 * math.sin(TAU * 184 * t) * math.exp(-t * 16)
            v += .2 * math.sin(TAU * 1873 * t) * math.exp(-t * 45)
        else:
            v = .6 * math.sin(TAU * 760 * t) * math.exp(-t * 65) + .5 * noise * math.exp(-t * 95)
        v *= min(1, t / .003) * min(1, (length - t) / .025)
        result.append(v)
    save(kind, result, rate)

# 16 bars at 96 BPM. An original bell melody, soft pads, bass and brushed rhythm.
rate = 22050
beat = 60 / 96
length = 16 * 4 * beat
frames = round(rate * length)
left, right = array('f', [0]) * frames, array('f', [0]) * frames


def note(time, midi, duration, gain, instrument='bell', pan=0):
    freq = 440 * 2 ** ((midi - 69) / 12)
    tail = .9 if instrument == 'bell' else .12
    n = round((duration + tail) * rate)
    offset = round(time * rate)
    for i in range(n):
        t = i / rate
        attack = min(1, t / (.008 if instrument == 'bell' else .06))
        if instrument == 'bell':
            envelope = math.exp(-t * 3.4) * min(1, (duration + tail - t) / .1)
            value = math.sin(TAU * freq * t) + .25 * math.sin(TAU * freq * 2.006 * t) * math.exp(-t * 5)
        elif instrument == 'pad':
            envelope = min(1, t / .2) * min(1, (duration + tail - t) / .3)
            value = .7 * math.sin(TAU * freq * t) + .15 * math.sin(TAU * freq * 2 * t)
        else:
            envelope = math.exp(-t * 5) * min(1, (duration + tail - t) / .04)
            value = math.sin(TAU * freq * t) + .15 * math.sin(TAU * freq * 3 * t)
        value *= gain * attack * max(0, envelope)
        at = (offset + i) % frames  # Wrap release tails for a continuous music loop.
        left[at] += value * (1 - pan * .5)
        right[at] += value * (1 + pan * .5)


chords = [(55, 59, 62), (52, 55, 59), (48, 52, 55), (50, 54, 57)]
melodies = [
    [(0, 74, .5), (.5, 71, .5), (1, 67, 1), (2, 69, .5), (2.5, 71, .5), (3, 74, .8)],
    [(0, 76, .7), (1, 74, .5), (1.5, 71, .5), (2, 67, .8), (3, 71, .8)],
    [(0, 72, .5), (.5, 71, .5), (1, 69, .8), (2, 67, .8), (3, 64, .8)],
    [(0, 69, .8), (1, 66, .5), (1.5, 69, .5), (2, 74, 1.4)],
    [(0, 71, .5), (.5, 74, .5), (1, 79, 1.3), (3, 74, .8)],
    [(0, 76, .8), (1, 71, .8), (2, 67, .5), (2.5, 69, .5), (3, 71, .8)],
    [(0, 72, .5), (.5, 76, .5), (1, 74, .8), (2, 72, .8), (3, 67, .8)],
    [(0, 69, .8), (1, 66, .8), (2, 67, 1.5)],
]
for bar in range(16):
    start = bar * 4 * beat
    chord = chords[bar % 4]
    for index, pitch in enumerate(chord):
        note(start, pitch, 3.8 * beat, .035, 'pad', (index - 1) * .4)
    for pos in (0, 2):
        note(start + pos * beat, chord[0] - 12, .7 * beat, .10, 'bass')
    for index, (pos, pitch, duration) in enumerate(melodies[bar % 8]):
        note(start + pos * beat, pitch, duration * beat, .12 if bar < 8 else .10, pan=(-1 if index % 2 else 1) * .3)
    if bar >= 8:
        note(start + 3 * beat, chord[1] + 12, .4 * beat, .035, pan=-.5)
    rng = random.Random(811 + bar)
    for pos in range(8):
        offset = round((start + pos * beat / 2) * rate)
        previous = 0
        for i in range(round(.075 * rate)):
            t = i / rate
            noise = rng.uniform(-1, 1)
            value = (noise - previous) * .008 * math.exp(-t * 65) * min(1, t / .003)
            previous = noise
            at = (offset + i) % frames
            left[at] += value
            right[at] += value
stereo = array('f')
for a, b in zip(left, right):
    stereo.extend((a, b))
save('WinterPatrol', stereo, rate, 2)
(OUT / 'Synthesis.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf-8')
print(json.dumps(manifest, indent=2))
