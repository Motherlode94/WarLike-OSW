"""Génère Assets/osw.ico et osw.png (icône de l'application).

Usage : python scripts/make_icon.py   (nécessite Pillow)
Le motif : quatre tuiles d'un lanceur, dont une dorée pour les favoris.
"""
from pathlib import Path

from PIL import Image, ImageDraw

BACKGROUND = "#17211B"
BORDER = "#83BBA6"
TILE = "#C5C5A9"
TILE_DIM = "#596A5C"
GOLD = "#E8C66A"


def draw(size: int) -> Image.Image:
    scale = 4  # suréchantillonnage pour des bords lisses
    s = size * scale
    image = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(image)
    d.rounded_rectangle(
        (0, 0, s - 1, s - 1), radius=s * 0.22, fill=BACKGROUND, outline=BORDER, width=max(scale, s // 32)
    )
    margin, gap = s * 0.22, s * 0.08
    tile = (s - 2 * margin - gap) / 2
    colours = [TILE, GOLD, TILE_DIM, TILE]
    for index, colour in enumerate(colours):
        x = margin + (index % 2) * (tile + gap)
        y = margin + (index // 2) * (tile + gap)
        d.rounded_rectangle((x, y, x + tile, y + tile), radius=tile * 0.22, fill=colour)
    return image.resize((size, size), Image.LANCZOS)


def main() -> None:
    assets = Path(__file__).resolve().parent.parent / "Assets"
    assets.mkdir(exist_ok=True)
    sizes = [16, 24, 32, 48, 64, 128, 256]
    draw(256).save(assets / "osw.ico", format="ICO", sizes=[(n, n) for n in sizes])
    draw(256).save(assets.parent / "osw.png", format="PNG", optimize=True)  # pour la page web
    print("écrit :", assets / "osw.ico", assets.parent / "osw.png")


if __name__ == "__main__":
    main()
