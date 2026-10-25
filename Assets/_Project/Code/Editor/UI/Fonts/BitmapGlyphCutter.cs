using UnityEngine;

namespace _Project.Code.Editor.UI.Fonts
{
    public sealed class BitmapGlyphCutter
    {
        private const byte EMPTY_ALPHA = 0;

        public BitmapGlyphPixels Cut(Texture2D source, in BitmapFontGlyph glyph)
        {
            int left = glyph.Width;
            int top = glyph.Height;
            int right = -1;
            int bottom = -1;

            for (int row = 0; row < glyph.Height; row++)
            {
                for (int column = 0; column < glyph.Width; column++)
                {
                    if (AlphaAt(source, glyph, column, row) == EMPTY_ALPHA)
                        continue;

                    left = Mathf.Min(left, column);
                    right = Mathf.Max(right, column);
                    top = Mathf.Min(top, row);
                    bottom = Mathf.Max(bottom, row);
                }
            }

            bool isEmpty = right < 0;

            if (isEmpty)
                return new BitmapGlyphPixels(0, 0, 0, 0, new byte[0]);

            int width = right - left + 1;
            int height = bottom - top + 1;
            byte[] alphaRows = new byte[width * height];

            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                    alphaRows[row * width + column] = AlphaAt(source, glyph, left + column, top + row);
            }

            return new BitmapGlyphPixels(left, top, width, height, alphaRows);
        }

        // BMFont cells count rows from the top edge; texture rows count from the bottom.
        private byte AlphaAt(Texture2D source, in BitmapFontGlyph glyph, int column, int rowFromTop)
        {
            int x = glyph.X + column;
            int y = source.height - 1 - (glyph.Y + rowFromTop);

            return ((Color32)source.GetPixel(x, y)).a;
        }
    }
}
