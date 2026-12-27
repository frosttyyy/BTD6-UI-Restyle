# The medal frames on the map screen: the plain panel with its gold rim in the medal's metal.
from PIL import Image
import numpy as np

a = np.array(Image.open("Resources/Ui/UiPanelBig.png").convert("RGBA")).astype(float)
r, g, b = a[..., 0], a[..., 1], a[..., 2]
rim = (a[..., 3] > 0) & (r - b > 40)
light = np.clip((r - 90) / (240 - 90), 0, 1)  # how bright the gold was, 0..1
# rim pixels near its inner or outer edge
padded = np.pad(rim, 1)
inside = np.ones_like(rim)
for dy in range(-1, 2):
    for dx in range(-1, 2):
        inside &= np.roll(padded, (dy, dx), (0, 1))[1:-1, 1:-1]
line = rim & ~inside

def frame(name, dark, bright, edge=None):
    out = a.copy()
    out[rim, :3] = (np.array(dark) + light[..., None] * (np.array(bright) - np.array(dark)))[rim]
    if edge:
        out[line, :3] = edge
    Image.fromarray(out.astype(np.uint8)).save(f"Resources/Ui/{name}.png")

frame("UiMapBronze", (92, 46, 16), (238, 166, 106))
frame("UiMapSilver", (86, 94, 110), (244, 247, 252))
# black would vanish into the dark panel without a pale line either side
frame("UiMapBlack", (0, 0, 0), (34, 34, 40), edge=(128, 134, 150))
