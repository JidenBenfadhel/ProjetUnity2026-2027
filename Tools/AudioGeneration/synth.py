"""Petit synthétiseur pour les sons et musiques de Sculpt' Cake (tout est généré, rien n'est téléchargé)."""
import numpy as np
from scipy.signal import lfilter, butter
import wave

SR = 44100
rng = np.random.default_rng(7)


def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def midi_hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


NOTE = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


def n(name):
    """'C4', 'F#3', 'Bb4' -> numéro MIDI"""
    base = NOTE[name[0]]
    rest = name[1:]
    if rest and rest[0] in '#b':
        base += 1 if rest[0] == '#' else -1
        rest = rest[1:]
    return base + 12 * (int(rest) + 1)


# ---------------- enveloppes ----------------
def env_exp(length, attack=0.005, decay=1.0):
    t = np.arange(length) / SR
    e = np.exp(-t / max(decay, 1e-4))
    a = int(attack * SR)
    if a > 0:
        e[:a] *= np.linspace(0, 1, a)
    return e


def env_adsr(length, a=0.01, d=0.1, s=0.7, r=0.2):
    e = np.ones(length) * s
    A, D, R = int(a * SR), int(d * SR), int(r * SR)
    A = min(A, length); e[:A] = np.linspace(0, 1, A)
    D = min(D, max(length - A, 0)); e[A:A + D] = np.linspace(1, s, D)
    R = min(R, length)
    if R > 0:
        e[-R:] *= np.linspace(1, 0, R)
    return e


# ---------------- instruments ----------------
def music_box(freq, dur, vel=1.0):
    t = t_axis(dur)
    # FM douce : clochette / boîte à musique
    mod = np.sin(2 * np.pi * freq * 3.5 * t) * 1.2 * np.exp(-t * 6)
    s = np.sin(2 * np.pi * freq * t + mod)
    s += 0.25 * np.sin(2 * np.pi * freq * 2 * t) * np.exp(-t * 3)
    return s * env_exp(len(t), 0.002, 0.9) * vel


def epiano(freq, dur, vel=1.0):
    t = t_axis(dur)
    mod = np.sin(2 * np.pi * freq * t) * 1.6 * np.exp(-t * 2.5)
    s = np.sin(2 * np.pi * freq * t + mod)
    s += 0.15 * np.sin(2 * np.pi * freq * 4 * t) * np.exp(-t * 8)
    trem = 1 + 0.06 * np.sin(2 * np.pi * 4.5 * t)
    return s * trem * env_exp(len(t), 0.004, 1.4) * vel


def pluck(freq, dur, vel=1.0):
    t = t_axis(dur)
    s = np.sin(2 * np.pi * freq * t) + 0.4 * np.sin(2 * np.pi * freq * 2 * t) + 0.15 * np.sin(2 * np.pi * freq * 3 * t)
    return s * env_exp(len(t), 0.002, 0.22) * vel


def bass(freq, dur, vel=1.0):
    t = t_axis(dur)
    s = np.sin(2 * np.pi * freq * t) + 0.25 * np.sin(2 * np.pi * freq * 2 * t) + 0.08 * np.sin(2 * np.pi * freq * 3 * t)
    return s * env_adsr(len(t), 0.008, 0.15, 0.6, min(0.08, dur * 0.4)) * vel


def pad(freq, dur, vel=1.0):
    t = t_axis(dur)
    s = np.zeros_like(t)
    for det in (-0.12, 0.0, 0.11):
        f = freq * 2 ** (det / 12)
        s += np.sin(2 * np.pi * f * t) + 0.3 * np.sin(2 * np.pi * 2 * f * t)
    return s / 3 * env_adsr(len(t), 0.35, 0.3, 0.8, min(0.5, dur * 0.5)) * vel


def kick(vel=1.0):
    t = t_axis(0.25)
    f = 120 * np.exp(-t * 25) + 45
    ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph) * env_exp(len(t), 0.001, 0.09) * vel


def shaker(vel=1.0, dur=0.06):
    t = t_axis(dur)
    s = highpass(rng.standard_normal(len(t)), 6000)
    return s * env_exp(len(t), 0.003, dur / 3) * vel


def rim(vel=1.0):
    t = t_axis(0.08)
    s = np.sin(2 * np.pi * 1700 * t) * 0.6 + bandpass(rng.standard_normal(len(t)), 2500, 5000) * 0.5
    return s * env_exp(len(t), 0.0005, 0.018) * vel


# ---------------- filtres / effets ----------------
def lowpass(x, fc, order=2):
    b, a = butter(order, fc / (SR / 2), 'low')
    return lfilter(b, a, x)


def highpass(x, fc, order=2):
    b, a = butter(order, fc / (SR / 2), 'high')
    return lfilter(b, a, x)


def bandpass(x, lo, hi, order=2):
    b, a = butter(order, [lo / (SR / 2), hi / (SR / 2)], 'band')
    return lfilter(b, a, x)


def comb(x, delay_s, fb):
    d = int(delay_s * SR)
    b = np.zeros(d + 1); b[d] = 1
    a = np.zeros(d + 1); a[0] = 1; a[d] = -fb
    return lfilter(b, a, x)


def allpass(x, delay_s, g):
    d = int(delay_s * SR)
    b = np.zeros(d + 1); b[0] = -g; b[d] = 1
    a = np.zeros(d + 1); a[0] = 1; a[d] = -g
    return lfilter(b, a, x)


def reverb(x, mix=0.25, size=1.0):
    """Réverbération de Schroeder (4 filtres en peigne + 2 passe-tout)"""
    wet = sum(comb(x, d * size, 0.78) for d in (0.0297, 0.0371, 0.0411, 0.0437)) / 4
    wet = allpass(allpass(wet, 0.005, 0.7), 0.0017, 0.7)
    wet = lowpass(wet, 6000)
    return x * (1 - mix) + wet * mix


def stereo_reverb(x, mix=0.25):
    left = reverb(x, mix, 1.0)
    right = reverb(x, mix, 1.07)
    return np.stack([left, right], axis=1)


# ---------------- assemblage ----------------
class Track:
    def __init__(self, dur):
        self.buf = np.zeros(int(dur * SR) + SR * 4)  # marge pour les fins de notes

    def add(self, sig, start_s, gain=1.0):
        i = int(start_s * SR)
        end = min(i + len(sig), len(self.buf))
        self.buf[i:end] += sig[:end - i] * gain


def loopify(buf, loop_len_s):
    """Ce qui dépasse la fin de la boucle (fins de notes, réverbération) est ajouté au début : raccord sans coupure"""
    L = int(loop_len_s * SR)
    out = buf[:L].copy()
    tail = buf[L:]
    k = 0
    while k < len(tail):
        seg = tail[k:k + L]
        out[:len(seg)] += seg
        k += L
    return out


def normalize(x, peak=0.85):
    m = np.max(np.abs(x))
    return x if m == 0 else x / m * peak


def fade(x, fin=0.003, fout=0.01):
    x = x.copy()
    a, b = int(fin * SR), int(fout * SR)
    if a: x[:a] *= np.linspace(0, 1, a)[:, None] if x.ndim == 2 else np.linspace(0, 1, a)
    if b: x[-b:] *= np.linspace(1, 0, b)[:, None] if x.ndim == 2 else np.linspace(1, 0, b)
    return x


def write_wav(path, x):
    if x.ndim == 1:
        x = np.stack([x, x], axis=1)
    data = (np.clip(x, -1, 1) * 32767).astype('<i2')
    with wave.open(path, 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(data.tobytes())
