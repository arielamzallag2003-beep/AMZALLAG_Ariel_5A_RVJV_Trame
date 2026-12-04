# Textures des matières de la paroi (béton, brique, bois, verre, métal) : pour chacune, une image de couleur et une carte de normales,
# aux proportions de la paroi. Tout est calculé, sans photo.
#   python textures_matieres.py <dossier de sortie>      (par exemple Assets/Trame/Textures)
import json
import sys
import numpy as np
from PIL import Image

def hasard(n, graine):
    return np.random.default_rng(graine).uniform(0, 1, n)

def bruit(H, L, graine, pente=2.2):
    # bruit doux (grandes taches), entre 0 et 1
    rng = np.random.default_rng(graine)
    fy = np.fft.fftfreq(H)[:, None] * H; fx = np.fft.fftfreq(L)[None, :] * L
    f = np.sqrt(fx ** 2 + fy ** 2); f[0, 0] = 1
    s = np.fft.fft2(rng.standard_normal((H, L))) / f ** pente; s[0, 0] = 0
    b = np.real(np.fft.ifft2(s)); return (b - b.min()) / (b.max() - b.min())

def lisse(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def grille(L, H):
    lig, col = np.mgrid[0:H, 0:L]
    return (col + 0.5) / L, 1.0 - (lig + 0.5) / H               # X vers la droite, Y vers le haut (comme les textures d'Unity)

def joints(X, Y, nx, ny, epaisseur, decale=False):
    v = Y * ny; rang = np.floor(v)
    u = X * nx + (0.5 * (rang % 2) if decale else 0)
    du = np.abs(u - np.round(u)) / nx; dv = np.abs(v - np.round(v)) / ny
    return np.minimum(lisse(0, epaisseur, du * 5.0 / 3.5), lisse(0, epaisseur, dv))   # 0 dans le joint, 1 ailleurs

def matiere(nom, X, Y, graine):
    H, L = X.shape
    fin = bruit(H, L, graine + 100, 1.1); taches = bruit(H, L, graine + 101, 2.4)
    if nom == "concrete":
        relief = 0.85 * joints(X, Y, 4, 3, 0.004) + 0.15 * fin
        trous = ((np.abs((X * 8) % 2 - 1) - 0.5) ** 2 * 6.25 + (np.abs((Y * 6) % 2 - 1) - 0.5) ** 2 * 3.1) < 0.0009   # trous de banche
        relief = np.where(trous, 0.2, relief); teinte = 0.9 + 0.2 * taches
    elif nom == "brick":
        relief = 0.8 * joints(X, Y, 11, 28, 0.006, decale=True) + 0.2 * fin
        rang = np.floor(Y * 28); brique = np.floor(X * 11 + 0.5 * (rang % 2))
        teinte = 0.8 + 0.4 * hasard(4000, graine + 7)[((rang * 13 + brique) % 4000).astype(int)]
    elif nom == "wood":
        veine = bruit(H, L, graine + 102, 1.6); veine = np.repeat(veine[:1, :], H, axis=0) * 0.6 + veine * 0.4      # veines verticales
        relief = 0.75 * joints(X, Y, 12, 1, 0.003) + 0.25 * veine; teinte = 0.82 + 0.36 * veine
    elif nom == "glass":
        relief = 0.97 * joints(X, Y, 2, 2, 0.006) + 0.03 * fin; teinte = 0.97 + 0.06 * taches
    else:                                                        # métal : des plaques rivetées, brossées
        relief = 0.9 * joints(X, Y, 5, 3, 0.003) + 0.1 * np.repeat(fin[:, :1], L, axis=1)
        rivets = (((X * 5 + 0.5) % 1 - 0.5) ** 2 * (5 / 3.5 * 3.5 / 5) + ((Y * 12 + 0.5) % 1 - 0.5) ** 2 * 0.17) < 0.0007
        relief = np.where(rivets & (np.abs((X * 5) % 1 - 0.5) > 0.42), 1.25, relief); teinte = 0.92 + 0.16 * taches
    return relief, teinte

def normales(h, force):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * force
    dy = -(np.roll(h, -1, 0) - np.roll(h, 1, 0)) * force           # les lignes de l'image descendent, Y monte
    n = np.dstack([-dx, -dy, np.ones_like(h)]); return n / np.linalg.norm(n, axis=2, keepdims=True)

def pleine(nom, L, H, couleur, graine):
    X, Y = grille(L, H)
    relief, teinte = matiere(nom, X, Y, graine)
    rgb = np.array(couleur)[None, None, :] * (teinte * (0.55 + 0.45 * np.clip(relief, 0, 1)))[..., None]
    return np.dstack([np.clip(rgb, 0, 1), np.ones_like(relief)]), normales(0.55 + 0.45 * relief, 5.0)

def ecrire(dossier, nom, rgba, n):
    Image.fromarray((rgba * 255).astype(np.uint8), "RGBA").save(f"{dossier}/{nom}.png")
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8), "RGB").save(f"{dossier}/{nom}_n.png")

if __name__ == "__main__":
    d = sys.argv[1] if len(sys.argv) > 1 else "."
    L, H = 2048, 1440                                                           # proportions de la paroi (5 m x 3,5 m)
    for nom, couleur, graine in (("concrete", (0.60, 0.60, 0.62), 10), ("brick", (0.70, 0.33, 0.23), 20), ("wood", (0.58, 0.38, 0.20), 30),
                                 ("glass", (0.62, 0.86, 0.95), 40), ("metal", (0.50, 0.55, 0.64), 50)):
        ecrire(d, "matiere_" + nom, *pleine(nom, L, H, couleur, graine))
    print("textures écrites dans", d)
