# Program simgesini Tiktik'in piksellerinden çizer: py -3 simge.py -> kaynak/Tiktik.ico
from pathlib import Path
from PIL import Image

SATIRLAR = """
................
................
................
..oo........oo..
..oooooooooooo..
..oooooooooooo..
..ooSooooooSoo..
..ooSooooooSoo..
oooooooooooooooo
oooooooooooooooo
..oooooooooooo..
..oooooooooooo..
...o.o....o.o...
...o.o....o.o...
................
................""".split()
RENK = {"o": (0xA9, 0x9B, 0xE0, 255), "S": (0x26, 0x26, 0x24, 255), ".": (0, 0, 0, 0)}

resim = Image.new("RGBA", (16, 16))
resim.putdata([RENK[h] for satir in SATIRLAR for h in satir])
boylar = [16, 32, 48, 64, 128, 256]
kareler = [resim.resize((b, b), Image.NEAREST) for b in boylar]
hedef = Path(__file__).resolve().parent / "kaynak" / "Tiktik.ico"
kareler[-1].save(hedef, append_images=kareler[:-1], sizes=[(b, b) for b in boylar])
print(hedef, hedef.stat().st_size)
