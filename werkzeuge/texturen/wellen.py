# A 1.51.0 Wasser A (Weisung P12-606 Punkt 3, Nico a): eigene Normal-Map fuer die Wellen des Wassers (eigenes Werk, keine
# fremde Quelle). Das Bild ist nahtlos kachelbar: die Hoehe ist eine Summe von Wellen mit ganzzahligen Frequenzen je Kachel
# plus gefiltertes Rauschen (Fourier, ganzzahlige Frequenzen), fester Samen, also bei jedem Lauf byte-gleich.
#
# Aufruf: python3 -I werkzeuge/texturen/wellen.py <ordner>   (schreibt eigen_Wellen_normal.jpg und eigen_Wellen_farbe.jpg)
# Im Repo liegt das Ergebnis unter inhalte_csharp/texturen/quelle/; der Packer (werkzeuge/texturen/Packer) packt es beim Bau.
import sys

import numpy as np
from PIL import Image

N = 2048
SAMEN = 606


def hoehe() -> np.ndarray:
    y, x = np.mgrid[0:N, 0:N].astype(np.float64) / N
    h = np.zeros((N, N))
    # lange, ruhige Wellen in mehreren Richtungen (Frequenz je Kachel ganzzahlig: nahtlos)
    for fx, fy, amp, phase in [(3, 1, 1.0, 0.3), (-2, 3, 0.8, 1.7), (5, -2, 0.55, 2.9), (1, 6, 0.45, 4.1),
                               (-7, 4, 0.30, 0.8), (9, 5, 0.22, 5.3), (-4, -11, 0.16, 2.2), (13, -6, 0.12, 3.6)]:
        h += amp * np.sin(2 * np.pi * (fx * x + fy * y) + phase)
    # feines Kraeuseln: Rauschen, im Frequenzraum auf ein Band begrenzt (ganzzahlige Frequenzen: nahtlos)
    rnd = np.random.default_rng(SAMEN)
    spektrum = np.fft.fft2(rnd.standard_normal((N, N)))
    f = np.fft.fftfreq(N) * N
    fr = np.sqrt(f[None, :] ** 2 + f[:, None] ** 2)
    band = np.exp(-((fr - 22.0) / 10.0) ** 2)
    kraeuseln = np.real(np.fft.ifft2(spektrum * band))
    kraeuseln /= np.abs(kraeuseln).max()
    return h / np.abs(h).max() + 0.35 * kraeuseln


def normalen(h: np.ndarray, staerke: float) -> np.ndarray:
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5
    n = np.dstack([-dx * staerke, -dy * staerke, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    # OpenGL-Normal-Map wie die anderen Quellen (Gruen = +y)
    return ((n * 0.5 + 0.5) * 255).round().clip(0, 255).astype(np.uint8)


def main() -> None:
    aus = sys.argv[1]
    Image.fromarray(normalen(hoehe(), 60.0), "RGB").save(f"{aus}/eigen_Wellen_normal.jpg", quality=95)
    # Farbe: neutral (die Farbe des Wassers kommt aus der Ecke, der Shader nimmt von dieser Schicht nur die Normal-Map)
    Image.new("RGB", (64, 64), (128, 128, 128)).save(f"{aus}/eigen_Wellen_farbe.jpg", quality=95)


if __name__ == "__main__":
    main()
