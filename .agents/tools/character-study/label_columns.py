"""Adds a label strip above each column of a render sheet from render_sketch_sheet.cs.

Run from the project root: python .agents/tools/character-study/label_columns.py sheet.png sheet-labeled.png "A plain" "B bib" ...
The number of labels is the number of columns.
"""
import sys

from PIL import Image, ImageDraw, ImageFont

LABEL_HEIGHT = 44


def main():
    source, out_path, *labels = sys.argv[1:]
    image = Image.open(source).convert("RGB")
    width, height = image.size
    column_width = width // len(labels)
    sheet = Image.new("RGB", (width, height + LABEL_HEIGHT), (20, 20, 26))
    sheet.paste(image, (0, LABEL_HEIGHT))
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 26)
    for index, label in enumerate(labels):
        draw.text((index * column_width + 12, 6), label, fill=(250, 220, 140), font=font)
    sheet.save(out_path)


if __name__ == "__main__":
    main()
