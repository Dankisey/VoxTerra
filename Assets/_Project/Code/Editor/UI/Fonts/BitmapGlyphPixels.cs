using UnityEngine;

namespace _Project.Code.Editor.UI.Fonts
{
    // Left and Top are measured inside the BMFont cell from its top-left corner; rows are stored top to bottom.
    public sealed class BitmapGlyphPixels
    {
        private readonly byte[] _alphaRows;

        public BitmapGlyphPixels(int left, int top, int width, int height, byte[] alphaRows)
        {
            Left = left;
            Top = top;
            Width = width;
            Height = height;
            _alphaRows = alphaRows;
        }

        public int Left { get; }
        public int Top { get; }
        public int Width { get; }
        public int Height { get; }

        public void DrawInto(Texture2D atlas, RectInt place)
        {
            for (int row = 0; row < Height; row++)
            {
                int atlasY = place.y + Height - 1 - row;

                for (int column = 0; column < Width; column++)
                {
                    byte alpha = _alphaRows[row * Width + column];
                    atlas.SetPixel(place.x + column, atlasY, new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, alpha));
                }
            }
        }
    }
}
