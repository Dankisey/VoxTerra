"""Contact sheet of reference images with labels, four per row.

Run from the project root: python .claude/tools/character-study/reference_sheet.py out.png "Label=path/to/image" ...
Images may be PNG, JPEG, or WebP. Keep downloads in a scratch folder; write the sheet to Logs/Codex/<date>/.
"""
import sys

from PIL import Image, ImageDraw, ImageFont

CELL_HEIGHT = 520
MAX_CELL_WIDTH = 700
COLUMNS = 4
LABEL_HEIGHT = 36


def load_cell(path):
    image = Image.open(path).convert("RGBA")
    scale = CELL_HEIGHT / image.height
    image = image.resize((max(1, int(image.width * scale)), CELL_HEIGHT))
    if image.width > MAX_CELL_WIDTH:
        left = (image.width - MAX_CELL_WIDTH) // 2
        image = image.crop((left, 0, left + MAX_CELL_WIDTH, CELL_HEIGHT))
    background = Image.new("RGBA", image.size, (232, 232, 232, 255))
    background.alpha_composite(image)
    return background


def main():
    out_path = sys.argv[1]
    items = [argument.split("=", 1) for argument in sys.argv[2:]]
    cells = [(label, load_cell(path)) for label, path in items]
    font = ImageFont.truetype("arial.ttf", 22)
    cell_width = max(cell.width for _, cell in cells)
    rows = (len(cells) + COLUMNS - 1) // COLUMNS
    sheet = Image.new("RGB", (COLUMNS * (cell_width + 10), rows * (CELL_HEIGHT + LABEL_HEIGHT + 4)), (24, 24, 30))
    draw = ImageDraw.Draw(sheet)
    for index, (label, cell) in enumerate(cells):
        column_left = (index % COLUMNS) * (cell_width + 10)
        top = (index // COLUMNS) * (CELL_HEIGHT + LABEL_HEIGHT + 4)
        sheet.paste(cell, (column_left + (cell_width - cell.width) // 2, top + LABEL_HEIGHT))
        draw.text((column_left + 6, top + 6), label, fill=(250, 220, 140), font=font)
    sheet.save(out_path)


if __name__ == "__main__":
    main()
