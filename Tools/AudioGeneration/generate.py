"""Génère toutes les musiques et tous les bruitages de Sculpt' Cake."""
import os
import numpy as np
from synth import *

OUT = '/home/claude/audio/out'
os.makedirs(OUT, exist_ok=True)


def place(track, inst, bars, bar_len, beat_len, swing=0.0, octave_shift=0, gain=1.0, dur_scale=1.0):
    """bars : liste de mesures, chacune = liste de (temps, note, durée en temps)"""
    for b, notes in enumerate(bars):
        for beat, name, dur in notes:
            frac = beat % 1
            if swing and abs(frac - 0.5) < 1e-6:
                beat = beat - 0.5 + 0.5 + swing  # croche « swinguée »
            start = b * bar_len + beat * beat_len
            f = midi_hz(n(name) + octave_shift)
            track.add(inst(f, dur * beat_len * dur_scale + 0.6), start, gain)


# =====================================================================
# MUSIQUE 1 : « Salon de thé » (menu, boutique, écrans de fin) — jazz café doux, fa majeur, 90 bpm
# =====================================================================
def salon_de_the():
    bpm = 90
    beat = 60 / bpm
    bar = 4 * beat
    nbars = 16
    length = nbars * bar

    chords = ['Fmaj7', 'Dm7', 'Gm7', 'C7', 'Fmaj7', 'Dm7', 'Gm7', 'C7',
              'Bbmaj7', 'Am7', 'Gm7', 'C7', 'Fmaj7', 'D7', 'Gm7', 'C7']
    voicing = {  # accords serrés autour du do central
        'Fmaj7': ['A3', 'C4', 'E4', 'F4'], 'Dm7': ['F3', 'A3', 'C4', 'D4'],
        'Gm7': ['F3', 'Bb3', 'D4', 'G4'], 'C7': ['E3', 'Bb3', 'C4', 'G4'],
        'Bbmaj7': ['F3', 'A3', 'D4', 'Bb3'], 'Am7': ['G3', 'C4', 'E4', 'A3'],
        'D7': ['F#3', 'C4', 'D4', 'A3'],
    }
    roots = {'Fmaj7': ('F2', 'C3'), 'Dm7': ('D2', 'A2'), 'Gm7': ('G2', 'D3'), 'C7': ('C2', 'G2'),
             'Bbmaj7': ('Bb1', 'F2'), 'Am7': ('A1', 'E2'), 'D7': ('D2', 'A2')}

    melody = [
        [(0, 'A5', 1), (1, 'C6', .5), (1.5, 'A5', .5), (2, 'G5', 1), (3, 'F5', 1)],
        [(0, 'E5', 1.5), (1.5, 'F5', .5), (2, 'A5', 2)],
        [(0, 'Bb5', 1), (1, 'A5', .5), (1.5, 'G5', .5), (2, 'F5', 1), (3, 'D5', 1)],
        [(0, 'E5', 2), (2, 'G5', 1), (3, 'Bb5', 1)],
        [(0, 'A5', 1), (1, 'C6', .5), (1.5, 'D6', .5), (2, 'C6', 1), (3, 'A5', 1)],
        [(0, 'F5', 1), (1, 'A5', 1), (2, 'C6', 2)],
        [(0, 'D6', 1), (1, 'C6', .5), (1.5, 'Bb5', .5), (2, 'A5', 1), (3, 'G5', 1)],
        [(0, 'G5', 1), (1, 'E5', 1), (2, 'C5', 2)],
        [(0, 'D6', 1.5), (1.5, 'C6', .5), (2, 'A5', 1), (3, 'F5', 1)],
        [(0, 'E5', 1), (1, 'G5', 1), (2, 'C6', 1.5), (3.5, 'A5', .5)],
        [(0, 'Bb5', 1), (1, 'D6', 1), (2, 'C6', .5), (2.5, 'Bb5', .5), (3, 'A5', 1)],
        [(0, 'G5', 3), (3, 'E5', 1)],
        [(0, 'F5', 1), (1, 'A5', 1), (2, 'C6', 1), (3, 'E6', 1)],
        [(0, 'F#5', 1), (1, 'A5', .5), (1.5, 'C6', .5), (2, 'D6', 2)],
        [(0, 'Bb5', 1), (1, 'A5', 1), (2, 'G5', 1), (3, 'E5', 1)],
        [(0, 'F5', 1.5), (1.5, 'E5', .5), (2, 'G5', 2)],
    ]

    mel, keys, low, drums = Track(length), Track(length), Track(length), Track(length)
    swing = 0.16
    place(mel, music_box, melody, bar, beat, swing=swing, gain=0.42, dur_scale=1.2)

    for b, c in enumerate(chords):
        t0 = b * bar
        for note in voicing[c]:
            keys.add(epiano(midi_hz(n(note)), bar * 0.9, 0.5), t0, 0.18)
            keys.add(epiano(midi_hz(n(note)), beat * 1.2, 0.35), t0 + (1.5 + swing) * beat, 0.12)
        r, fifth = roots[c]
        low.add(bass(midi_hz(n(r)), beat * 1.8), t0, 0.5)
        low.add(bass(midi_hz(n(fifth)), beat * 1.5), t0 + 2 * beat, 0.42)
        nxt = roots[chords[(b + 1) % nbars]][0]
        low.add(bass(midi_hz(n(nxt) + 1), beat * 0.6), t0 + 3.5 * beat, 0.25)  # note d'approche
        drums.add(kick(0.7), t0)
        drums.add(kick(0.4), t0 + (1.5 + swing) * beat)
        for k in range(4):
            if k in (1, 3):
                drums.add(rim(0.35), t0 + k * beat)
            drums.add(shaker(0.18), t0 + k * beat)
            drums.add(shaker(0.11), t0 + (k + 0.5 + swing) * beat)

    mix = mel.buf + keys.buf + low.buf + drums.buf * 0.8
    mix = loopify(mix, length)
    st = stereo_reverb(mix, 0.22)
    # léger élargissement : la mélodie un peu à droite, les accords un peu à gauche
    melL = loopify(mel.buf, length); keyL = loopify(keys.buf, length)
    st[:, 0] += 0.06 * keyL - 0.04 * melL
    st[:, 1] += 0.06 * melL - 0.04 * keyL
    return normalize(st, 0.7)


# =====================================================================
# MUSIQUE 2 : « Atelier » (préparation du gâteau) — pop douce et entraînante, do majeur, 108 bpm
# =====================================================================
def atelier():
    bpm = 108
    beat = 60 / bpm
    bar = 4 * beat
    nbars = 16
    length = nbars * bar

    chords = ['C', 'Am', 'F', 'G', 'C', 'Am', 'F', 'G', 'F', 'G', 'Em', 'Am', 'Dm', 'G', 'C', 'G']
    tri = {'C': ['C4', 'E4', 'G4'], 'Am': ['A3', 'C4', 'E4'], 'F': ['F3', 'A3', 'C4'], 'G': ['G3', 'B3', 'D4'],
           'Em': ['E3', 'G3', 'B3'], 'Dm': ['D3', 'F3', 'A3']}
    root = {'C': 'C2', 'Am': 'A1', 'F': 'F1', 'G': 'G1', 'Em': 'E2', 'Dm': 'D2'}

    melody = [
        [(0, 'E5', 1), (1, 'G5', 1), (2, 'C6', 2)],
        [(0, 'B5', 1), (1, 'A5', 1), (2, 'E5', 2)],
        [(0, 'F5', 1), (1, 'A5', 1), (2, 'C6', 1), (3, 'A5', 1)],
        [(0, 'B5', 2), (2, 'D6', 2)],
        [(0, 'E6', 1), (1, 'D6', .5), (1.5, 'C6', .5), (2, 'G5', 2)],
        [(0, 'A5', 1), (1, 'C6', 1), (2, 'E6', 2)],
        [(0, 'D6', 1), (1, 'C6', 1), (2, 'A5', 1), (3, 'F5', 1)],
        [(0, 'G5', 3), (3, 'B5', 1)],
        [(0, 'A5', 1.5), (1.5, 'C6', .5), (2, 'F6', 2)],
        [(0, 'D6', 2), (2, 'B5', 2)],
        [(0, 'G5', 1), (1, 'B5', 1), (2, 'E6', 2)],
        [(0, 'C6', 1), (1, 'A5', 1), (2, 'E5', 2)],
        [(0, 'F5', 1), (1, 'A5', 1), (2, 'D6', 2)],
        [(0, 'B5', 1), (1, 'D6', 1), (2, 'G6', 2)],
        [(0, 'E6', 2), (2, 'C6', 2)],
        [(0, 'B5', 1), (1, 'G5', 1), (2, 'F5', 1), (3, 'D5', 1)],
    ]

    mel, arp, low, pads, drums = (Track(length) for _ in range(5))
    place(mel, music_box, melody, bar, beat, gain=0.3, dur_scale=1.1)

    pattern = [0, 2, 1, 2, 0, 2, 1, 2]  # indices dans l'accord (arpège en croches)
    for b, c in enumerate(chords):
        t0 = b * bar
        notes = tri[c]
        for k, idx in enumerate(pattern):
            m = n(notes[idx]) + (12 if k in (2, 6) else 0)
            arp.add(pluck(midi_hz(m), beat * 0.6, 0.8 if k % 2 == 0 else 0.55), t0 + k * beat / 2, 0.2)
        for note in notes:
            pads.add(pad(midi_hz(n(note)), bar, 0.5), t0, 0.07)
        r = midi_hz(n(root[c]))
        low.add(bass(r, beat * 0.9), t0, 0.5)
        low.add(bass(r * 1.5, beat * 0.4), t0 + 1.5 * beat, 0.3)
        low.add(bass(r, beat * 0.9), t0 + 2 * beat, 0.45)
        low.add(bass(r * 2, beat * 0.4), t0 + 3.5 * beat, 0.3)
        for k in range(4):
            if k in (0, 2):
                drums.add(kick(0.75), t0 + k * beat)
            if k in (1, 3):
                drums.add(rim(0.4), t0 + k * beat)
            for s in range(4):
                drums.add(shaker(0.16 if s % 2 == 0 else 0.08, 0.04), t0 + (k + s / 4) * beat)

    mix = mel.buf + arp.buf + low.buf + pads.buf + drums.buf * 0.75
    mix = loopify(mix, length)
    st = stereo_reverb(mix, 0.18)
    arpL = loopify(arp.buf, length)
    st[:, 0] += 0.08 * arpL
    st[:, 1] -= 0.03 * arpL
    return normalize(st, 0.7)


# =====================================================================
# BRUITAGES
# =====================================================================
def sweep_sine(f0, f1, dur, decay):
    t = t_axis(dur)
    f = f0 * (f1 / f0) ** (t / dur)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * env_exp(len(t), 0.002, decay)


def sfx_click():
    s = sweep_sine(1400, 900, 0.07, 0.018)
    s[:int(0.02 * SR)] += shaker(0.25, 0.02)
    return s


def sfx_step():
    tr = Track(1.2)
    tr.add(music_box(midi_hz(n('C6')), 0.8), 0.0, 0.6)
    tr.add(music_box(midi_hz(n('G6')), 0.9), 0.11, 0.6)
    return tr.buf[:int(1.2 * SR)]


def sfx_cut():
    dur = 0.22
    t = t_axis(dur)
    noise = rng.standard_normal(len(t))
    # balayage du filtre : le « fsss » du couteau
    out = np.zeros_like(noise)
    seg = 256
    for i in range(0, len(t), seg):
        fc = 700 + 3800 * (i / len(t))
        out[i:i + seg] = bandpass(noise[max(0, i - 1024):i + seg], fc * 0.7, min(fc * 1.4, 20000))[-len(noise[i:i + seg]):]
    shape = np.sin(np.pi * t / dur) ** 1.5
    s = out * shape * 0.9
    tock = sweep_sine(220, 120, 0.12, 0.03)
    res = np.zeros(int(0.32 * SR))
    res[:len(s)] += s
    i = int(0.18 * SR)
    res[i:i + len(tock)] += tock * 0.7
    return res


def sfx_delete():
    s = sweep_sine(700, 160, 0.2, 0.07)
    s[:int(0.05 * SR)] += lowpass(rng.standard_normal(int(0.05 * SR)), 2000) * 0.3 * env_exp(int(0.05 * SR), 0.001, 0.02)
    return s


def sfx_shape():
    tr = Track(1.0)
    for k, note in enumerate(['C6', 'E6', 'G6', 'C7']):
        tr.add(music_box(midi_hz(n(note)), 0.6), k * 0.05, 0.4)
    noise = rng.standard_normal(int(0.4 * SR))
    sw = highpass(noise, 3000) * np.sin(np.linspace(0, np.pi, len(noise))) * 0.12
    tr.add(sw, 0.0)
    return tr.buf[:int(0.9 * SR)]


def sfx_frosting():
    dur = 0.45
    t = t_axis(dur)
    noise = lowpass(rng.standard_normal(len(t)), 900, 3)
    wobble = 0.6 + 0.4 * np.sin(2 * np.pi * 14 * t)
    s = noise * wobble * env_adsr(len(t), 0.02, 0.1, 0.7, 0.2) * 1.6
    s += sweep_sine(240, 110, dur, 0.15) * 0.5
    return s


def sfx_pop():
    s = sweep_sine(950, 480, 0.09, 0.03)
    s[:int(0.004 * SR)] += 0.4
    return s * 0.9


def sfx_unpop():
    return sweep_sine(500, 230, 0.12, 0.04) * 0.8


def sfx_select():
    return music_box(midi_hz(n('G6')), 0.35, 0.5)


def bell_tone(f, dur):
    t = t_axis(dur)
    s = sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t * d) for r, a, d in ((1, 1, 2.2), (2.76, 0.5, 4), (5.4, 0.25, 7), (8.9, 0.1, 10)))
    return s * env_exp(len(t), 0.001, 10)


def sfx_bell():
    tr = Track(2.0)
    tr.add(bell_tone(1568, 1.6), 0.0, 0.5)   # sol 6
    tr.add(bell_tone(1975, 1.6), 0.12, 0.45)  # si 6
    tr.add(bell_tone(1568, 1.4), 0.32, 0.25)
    return tr.buf[:int(2.0 * SR)]


def sfx_win():
    tr = Track(2.2)
    for k, note in enumerate(['C5', 'E5', 'G5', 'C6', 'E6']):
        tr.add(music_box(midi_hz(n(note)), 1.2), k * 0.09, 0.45)
    for note in ['C4', 'E4', 'G4', 'C5']:
        tr.add(epiano(midi_hz(n(note)), 1.6, 0.6), 0.45, 0.22)
    tr.add(music_box(midi_hz(n('G6')), 1.2), 0.55, 0.3)
    return tr.buf[:int(2.2 * SR)]


def sfx_lose():
    tr = Track(2.0)
    for k, note in enumerate(['G4', 'E4', 'C4', 'Bb3']):
        tr.add(epiano(midi_hz(n(note)), 0.9, 0.7), k * 0.28, 0.45)
    return tr.buf[:int(2.0 * SR)]


def sfx_sparkle():
    tr = Track(1.8)
    notes = ['C7', 'G6', 'E7', 'C7', 'G7', 'E7', 'C8', 'G7']
    for k, note in enumerate(notes):
        tr.add(music_box(midi_hz(n(note)), 0.5, 0.8), k * 0.11 + rng.uniform(0, 0.02), 0.25)
    noise = highpass(rng.standard_normal(int(1.2 * SR)), 7000) * np.exp(-np.linspace(0, 4, int(1.2 * SR))) * 0.08
    tr.add(noise, 0.0)
    return tr.buf[:int(1.8 * SR)]


def finish_sfx(x, peak=0.8, verb=0.12):
    x = normalize(x, 1.0)
    st = stereo_reverb(x, verb)
    return fade(normalize(st, peak), 0.002, 0.03)


if __name__ == '__main__':
    write_wav(f'{OUT}/music_salon_de_the.wav', fade(salon_de_the(), 0, 0))
    write_wav(f'{OUT}/music_atelier.wav', fade(atelier(), 0, 0))
    sfx = {
        'sfx_click': (sfx_click(), 0.45, 0.05),
        'sfx_step': (sfx_step(), 0.6, 0.2),
        'sfx_cut': (sfx_cut(), 0.6, 0.08),
        'sfx_delete': (sfx_delete(), 0.55, 0.1),
        'sfx_shape': (sfx_shape(), 0.55, 0.2),
        'sfx_frosting': (sfx_frosting(), 0.65, 0.1),
        'sfx_pop': (sfx_pop(), 0.55, 0.1),
        'sfx_unpop': (sfx_unpop(), 0.5, 0.1),
        'sfx_select': (sfx_select(), 0.45, 0.15),
        'sfx_bell': (sfx_bell(), 0.6, 0.15),
        'sfx_win': (sfx_win(), 0.7, 0.2),
        'sfx_lose': (sfx_lose(), 0.6, 0.2),
        'sfx_sparkle': (sfx_sparkle(), 0.55, 0.25),
    }
    for name, (x, peak, verb) in sfx.items():
        write_wav(f'{OUT}/{name}.wav', finish_sfx(x, peak, verb))
    print('ok')
