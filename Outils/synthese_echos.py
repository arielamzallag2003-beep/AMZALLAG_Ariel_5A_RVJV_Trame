# Synthèse des deux sons d'Écho du projet Trame (sons originaux, aucun échantillon externe).
#   echo_inacheve_mono_loop.wav : des notes qui enflent puis sont coupées net avant de se résoudre (« quelque chose qui n'a pas pu finir »).
#   echo_trace_mono_loop.wav    : un son tenu, riche en harmoniques, dont la hauteur stable rend l'effet Doppler évident.
# Usage : python synthese_echos.py <dossier de sortie>
import sys, wave
import numpy as np

SR = 48000
rng = np.random.default_rng(11)

def ecrire(chemin, x):
    x = x / np.abs(x).max() * 0.5                      # crête à -6 dBFS
    with wave.open(chemin, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())

def souffle(n, bas, haut):
    # bruit limité à une bande, pour donner des aigus (indices de direction pour l'oreille)
    X = np.fft.rfft(rng.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR)
    X[(f < bas) | (f > haut)] = 0
    y = np.fft.irfft(X, n); return y / np.abs(y).max()

def inacheve():
    duree = 10.0; n = int(duree * SR); x = np.zeros(n)
    notes = [220.0, 261.63, 196.0, 293.66, 246.94]      # la, do, sol, ré, si
    debut = [0.15, 2.15, 4.15, 6.05, 7.95]; montee = [1.65, 1.65, 1.55, 1.55, 1.65]
    for f0, t0, d in zip(notes, debut, montee):
        m = int(d * SR); t = np.arange(m) / SR
        env = (np.exp(3.2 * t / d) - 1) / (np.exp(3.2) - 1)   # enfle de plus en plus vite...
        coupe = int(0.025 * SR); env[-coupe:] *= np.linspace(1, 0, coupe)   # ...puis coupure nette
        vib = 1 + 0.004 * np.sin(2 * np.pi * 5.1 * t)
        phase = 2 * np.pi * np.cumsum(f0 * vib) / SR
        s = sum(np.sin(k * phase * (1 + 0.0007 * k) + rng.uniform(0, 6.28)) / k ** 1.15 for k in range(1, 14))
        s += 0.35 * souffle(m, 3000, 9000) * env            # le souffle suit la note
        i = int(t0 * SR); x[i:i + m] += s * env
    return x

def trace():
    duree = 6.0; n = int(duree * SR); t = np.arange(n) / SR
    f0 = 330.0                                           # multiples de 1/6 Hz : la boucle se referme sans clic
    x = np.zeros(n)
    for k, a in [(1, 1.0), (2, 0.55), (3, 0.4), (4, 0.22), (5, 0.18), (8, 0.12), (12, 0.08)]:
        x += a * np.sin(2 * np.pi * f0 * k * t)
    x += 0.5 * np.sin(2 * np.pi * (f0 + 0.5) * t)        # battement lent (période 2 s)
    x *= 0.85 + 0.15 * np.sin(2 * np.pi * t / 3.0)
    x += 0.10 * souffle(n, 4000, 10000) * (0.6 + 0.4 * np.sin(2 * np.pi * t / 1.5))
    return x

if __name__ == "__main__":
    sortie = sys.argv[1] if len(sys.argv) > 1 else "."
    ecrire(f"{sortie}/echo_inacheve_mono_loop.wav", inacheve())
    ecrire(f"{sortie}/echo_trace_mono_loop.wav", trace())
    print("sons écrits dans", sortie)
